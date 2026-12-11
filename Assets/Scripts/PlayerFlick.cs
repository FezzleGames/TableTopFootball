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

    private bool showingAim = false;

    // Used by the turn system and the computer player
    public Rigidbody Body => rb;
    public PlayerTurnTracker Tracker => turnTracker;
    public bool IsKeeper => keeperController != null;
    public bool HasTeam => teamTag != null;

    // Picked to take a throw-in or corner (placed or not yet)
    public bool IsRestartTaker =>
        turnTracker != null && turnTracker.restartPositioningMode;
    public TeamTagging.Team Team =>
        teamTag != null ? teamTag.team : TeamTagging.Team.Red;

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

        // Not this team's turn (or the computer's player)
        if (TurnManager.Instance != null &&
            (teamTag == null ||
             !TurnManager.Instance.CanHumanFlick(
                 teamTag.team,
                 IsKeeper,
                 takingRestart || takingGoalKick,
                 IsRestartTaker)))
        {
            return;
        }

        flickArmed = true;

        dragStart = Input.mousePosition;
    }

    // Shows the aim arrow while dragging
    void Update()
    {
        // A menu opened mid-aim (Esc to pause): forget this flick
        if (flickArmed &&
            MenuManager.Instance != null &&
            MenuManager.Instance.IsMenuOpen)
        {
            flickArmed = false;
        }

        if (!flickArmed ||
            !Input.GetMouseButton(0) ||
            gameCamera == null)
        {
            HideAim();
            return;
        }

        Vector3 current = Input.mousePosition;
        Vector3 dragVector = dragStart - current;

        if (dragVector.magnitude < minDragPixels)
        {
            HideAim();
            return;
        }

        float power = Mathf.Clamp(
            dragVector.magnitude * flickMultiplier,
            0f,
            maxPower);

        AimGuide.Show(
            transform.position,
            GetFlickDirection(dragStart, current),
            power / maxPower);

        showingAim = true;
    }

    void HideAim()
    {
        if (!showingAim)
            return;

        AimGuide.Hide();
        showingAim = false;
    }

    void OnMouseUp()
    {
        HideAim();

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

        DoFlick(
            GetFlickDirection(dragStart, dragEnd),
            power);
    }

    // Lets the computer player flick, using exactly the same
    // rules as a person. Returns false if the flick isn't allowed.
    public bool FlickFromCode(
        Vector3 direction,
        float power)
    {
        if (rb == null)
            return false;

        takingGoalKick =
            keeperController != null &&
            keeperController.goalKickMode &&
            keeperController.IsReadyToKick();

        takingRestart =
            turnTracker != null &&
            turnTracker.restartPositioningMode &&
            turnTracker.IsReadyToRestart();

        if (TurnManager.Instance != null &&
            (teamTag == null ||
             !TurnManager.Instance.CanFlick(
                 teamTag.team,
                 IsKeeper,
                 takingRestart || takingGoalKick,
                 IsRestartTaker)))
        {
            return false;
        }

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.0001f ||
            power <= 0f)
        {
            return false;
        }

        DoFlick(
            direction.normalized,
            Mathf.Min(power, maxPower));

        return true;
    }

    void DoFlick(
        Vector3 worldDirection,
        float power)
    {
        Debug.Log(
            gameObject.name +
            " FLICKED - Power = " + power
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

        if (TurnManager.Instance != null &&
            teamTag != null)
        {
            // The turn system waits for everything to stop,
            // then decides who plays next
            TurnManager.Instance.OnFlickReleased(
                turnTracker,
                teamTag.team);
        }
        else
        {
            // No turn system: old one-second check
            CancelInvoke(nameof(CheckMissedBall));

            Invoke(
                nameof(CheckMissedBall),
                1.0f
            );
        }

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

            // A goal can't be scored straight from a throw-in:
            // the ball keeps track until someone else touches it
            if (RestartManager.Instance != null &&
                RestartManager.Instance.currentRestart ==
                RestartManager.RestartType.ThrowIn)
            {
                BallController ball =
                    FindAnyObjectByType<BallController>();

                if (ball != null)
                {
                    ball.ThrowInTaken(gameObject);
                }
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

        takingRestart = false;
        takingGoalKick = false;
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

    // Only used if there is no TurnManager. Runs 1 second after a
    // flick and hands the ball over for a miss or a three-touch foul.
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
