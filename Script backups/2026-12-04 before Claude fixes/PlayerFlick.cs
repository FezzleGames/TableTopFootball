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

    private GoalkeeperController keeperController;
    private PlayerTurnTracker turnTracker;

    void Start()
    {
        rb = GetComponent<Rigidbody>();

        gameCamera =
            FindAnyObjectByType<Camera>();

        keeperController =
            GetComponent<GoalkeeperController>();

        turnTracker =
            GetComponent<PlayerTurnTracker>();
    }

    void OnMouseDown()
    {
        // Ignore keeper during positioning
        if (keeperController != null)
        {
            if (keeperController.goalKickMode &&
                !keeperController.IsReadyToKick())
            {
                return;
            }
        }

        // Ignore restart taker during positioning
        if (turnTracker != null)
        {
            if (turnTracker.restartPositioningMode &&
                !turnTracker.IsReadyToRestart())
            {
                return;
            }

            turnTracker.StartTurn();
        }

        dragStart = Input.mousePosition;
    }

    void OnMouseUp()
    {
        // Ignore release used to position restart taker
        if (turnTracker != null)
        {
            if (turnTracker.ConsumePositionedFlag())
            {
                Debug.Log(
                    "POSITIONING RELEASE IGNORED");

                return;
            }
        }

        // Ignore release used to position keeper
        if (keeperController != null)
        {
            if (keeperController.ConsumePositionedFlag())
            {
                return;
            }

            if (keeperController.goalKickMode &&
                !keeperController.IsReadyToKick())
            {
                return;
            }
        }

        // Restart taker not ready yet
        if (turnTracker != null)
        {
            if (turnTracker.restartPositioningMode &&
                !turnTracker.IsReadyToRestart())
            {
                return;
            }
        }

        if (gameCamera == null)
            return;

        dragEnd = Input.mousePosition;

        Vector3 dragVector =
            dragStart - dragEnd;

        float power = Mathf.Clamp(
            dragVector.magnitude *
            flickMultiplier,
            0f,
            maxPower
        );

        Debug.Log(
            "Power = " + power
        );

        Vector3 screenDirection =
            new Vector3(
                dragVector.x,
                0f,
                dragVector.y
            ).normalized;

        Vector3 worldDirection =
            gameCamera.transform
                .TransformDirection(
                    screenDirection
                );

        worldDirection.y = 0f;
        worldDirection.Normalize();

        rb.AddForce(
            worldDirection * power,
            ForceMode.Impulse
        );

        Invoke(
            nameof(CheckMissedBall),
            1.0f
        );

        // Goalkeeper restart completed
        if (keeperController != null &&
            keeperController.goalKickMode &&
            keeperController.IsReadyToKick())
        {
            Invoke(
                nameof(FinishGoalKick),
                0.5f
            );
        }

        // Throw-in / corner completed
        if (turnTracker != null &&
            turnTracker.restartPositioningMode &&
            turnTracker.IsReadyToRestart())
        {
            Debug.Log(
                "RESTART TAKEN"
            );

            turnTracker.CompleteRestart();

            if (RestartManager.Instance != null)
            {
                RestartManager.Instance
                    .FinishRestart();

                Debug.Log(
                    "RESTART COMPLETE"
                );
            }

            if (BallBoundaries.Instance != null)
            {
                BallBoundaries.Instance
                    .ResumePlay();

                Debug.Log(
                    "BALL BOUNDARIES RESET"
                );
            }
        }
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

    void CheckMissedBall()
    {
        if (turnTracker == null)
            return;

        BallController ball =
            FindAnyObjectByType<BallController>();

        if (ball == null)
            return;

        if (turnTracker.hitBallThisTurn)
        {
            turnTracker.RegisterTouch();

            if (turnTracker.touchCount > 3)
            {
                if (ball.possessionTeam == "Blue")
                {
                    ball.possessionTeam = "Red";
                }
                else if (ball.possessionTeam == "Red")
                {
                    ball.possessionTeam = "Blue";
                }

                Debug.Log(
                    "THREE TOUCH FOUL - POSSESSION TO " +
                    ball.possessionTeam
                );

                turnTracker.ResetTouches();
            }

            return;
        }

        if (ball.possessionTeam == "Blue")
        {
            ball.possessionTeam = "Red";
        }
        else if (ball.possessionTeam == "Red")
        {
            ball.possessionTeam = "Blue";
        }

        Debug.Log(
            "MISSED BALL - POSSESSION TO " +
            ball.possessionTeam
        );
    }
}