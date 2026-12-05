using UnityEngine;

public class PlayerFlick : MonoBehaviour
{
    private Rigidbody rb;
    private Camera gameCamera;

    private Vector3 dragStart;
    private Vector3 dragEnd;

    [Header("Power Settings")]
    public float flickMultiplier = 0.25f;
    public float maxPower = 200f;

    // Drags shorter than this (in pixels) are treated as
    // "changed my mind" - nothing happens, no miss given
    public float minDragPixels = 5f;

    private GoalkeeperController keeperController;
    private PlayerTurnTracker turnTracker;
    private TeamTagging teamTag;

    // What this click is for. Worked out when the mouse goes
    // DOWN, so it no longer matters which order the scripts
    // are in on the player.
    private bool flickArmed = false;
    private bool takingRestart = false;
    private bool takingGoalKick = false;

    void Start()
    {
        rb = GetComponent<Rigidbody>();

        gameCamera =
            FindAnyObjectByType<Camera>();

        keeperController =
            GetComponent<GoalkeeperController>();

        turnTracker =
            GetComponent<PlayerTurnTracker>();

        teamTag =
            GetComponent<TeamTagging>();
    }

    void OnMouseDown()
    {
        flickArmed = false;
        takingRestart = false;
        takingGoalKick = false;

        if (keeperController != null)
        {
            // Open play: clicking the keeper slides him
            // along his line - he is never flicked
            if (!keeperController.goalKickMode)
                return;

            // Goal kick: the first click drags him into position
            if (!keeperController.IsReadyToKick())
                return;

            takingGoalKick = true;
        }

        if (turnTracker != null &&
            turnTracker.restartPositioningMode)
        {
            // Throw-in / corner: the first click drags
            // the taker into position
            if (!turnTracker.IsReadyToRestart())
                return;

            takingRestart = true;
        }

        flickArmed = true;

        dragStart = Input.mousePosition;
    }

    void OnMouseUp()
    {
        // This click was for moving a player, not flicking
        if (!flickArmed)
            return;

        flickArmed = false;

        if (gameCamera == null)
            return;

        dragEnd = Input.mousePosition;

        Vector3 dragVector =
            dragStart - dragEnd;

        if (dragVector.magnitude < minDragPixels)
        {
            Debug.Log(
                "FLICK CANCELLED - NO DRAG");

            return;
        }

        float power = Mathf.Clamp(
            dragVector.magnitude *
            flickMultiplier,
            0f,
            maxPower
        );

        Debug.Log(
            "Power = " + power
        );

        Vector3 worldDirection =
            GetFlickDirection(
                dragStart,
                dragEnd
            );

        // The ball is held on its spot while a restart is
        // set up - let it go before the flick reaches it
        if ((takingRestart || takingGoalKick) &&
            BallBoundaries.Instance != null)
        {
            BallBoundaries.Instance
                .UnfreezeBall();
        }

        if (turnTracker != null)
        {
            turnTracker.StartTurn();
        }

        rb.AddForce(
            worldDirection * power,
            ForceMode.Impulse
        );

        // Only the latest flick gets checked
        CancelInvoke(nameof(CheckMissedBall));

        Invoke(
            nameof(CheckMissedBall),
            1.0f
        );

        // Goalkeeper restart completed
        if (takingGoalKick)
        {
            Invoke(
                nameof(FinishGoalKick),
                0.5f
            );
        }

        // Throw-in / corner completed
        if (takingRestart)
        {
            Debug.Log(
                "RESTART TAKEN"
            );

            turnTracker.CompleteRestart();

            if (RestartManager.Instance != null)
            {
                RestartManager.Instance
                    .FinishRestart();
            }

            if (BallBoundaries.Instance != null)
            {
                BallBoundaries.Instance
                    .ResumePlay();
            }
        }
    }

    // Works out which way to send the player across the pitch.
    // Both ends of the drag are projected onto the pitch, so the
    // player goes where you aimed whatever angle the camera is at.
    // Drag back to shoot forward, like a catapult.
    Vector3 GetFlickDirection(
        Vector3 screenStart,
        Vector3 screenEnd)
    {
        Plane pitchPlane =
            new Plane(
                Vector3.up,
                transform.position);

        Ray startRay =
            gameCamera.ScreenPointToRay(screenStart);

        Ray endRay =
            gameCamera.ScreenPointToRay(screenEnd);

        Vector3 direction;

        if (pitchPlane.Raycast(startRay, out float startDistance) &&
            pitchPlane.Raycast(endRay, out float endDistance))
        {
            direction =
                startRay.GetPoint(startDistance) -
                endRay.GetPoint(endDistance);
        }
        else
        {
            // Pointer went above the horizon - fall back to
            // the camera's flattened forward and right
            Vector3 dragVector =
                screenStart - screenEnd;

            Vector3 flatForward =
                Vector3.ProjectOnPlane(
                    gameCamera.transform.forward,
                    Vector3.up).normalized;

            Vector3 flatRight =
                Vector3.ProjectOnPlane(
                    gameCamera.transform.right,
                    Vector3.up).normalized;

            direction =
                flatRight * dragVector.x +
                flatForward * dragVector.y;
        }

        direction.y = 0f;

        return direction.normalized;
    }

    void FinishGoalKick()
    {
        if (keeperController != null)
        {
            keeperController.GoalKickCompleted();
        }

        if (RestartManager.Instance != null)
        {
            RestartManager.Instance
                .FinishRestart();
        }

        if (BallBoundaries.Instance != null)
        {
            BallBoundaries.Instance
                .ResumePlay();
        }
    }

    // Runs 1 second after a flick. The ball counts touches as
    // they happen (see BallController); this hands the ball to
    // the other team if the flick missed it, or was one touch
    // too many.
    void CheckMissedBall()
    {
        if (turnTracker == null)
            return;

        turnTracker.EndTurn();

        BallController ball =
            FindAnyObjectByType<BallController>();

        if (ball == null || teamTag == null)
            return;

        // The OTHER team from the player who was flicked
        string otherTeam =
            teamTag.team == TeamTagging.Team.Red
            ? "Blue"
            : "Red";

        if (turnTracker.hitBallThisTurn)
        {
            if (turnTracker.touchFoulThisTurn)
            {
                ball.possessionTeam = otherTeam;

                Debug.Log(
                    "THREE TOUCH FOUL - POSSESSION TO " +
                    ball.possessionTeam
                );
            }

            return;
        }

        // Missed the ball completely
        ball.possessionTeam = otherTeam;

        // A miss also ends any run of touches
        ball.ResetTouchStreak();

        Debug.Log(
            "MISSED BALL - POSSESSION TO " +
            ball.possessionTeam
        );
    }
}
