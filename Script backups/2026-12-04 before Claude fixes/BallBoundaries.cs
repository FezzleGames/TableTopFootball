using UnityEngine;

public class BallBoundaries : MonoBehaviour
{
    public static BallBoundaries Instance;

    [Header("Goal Lines")]
    public float blueGoalLineX = -22.60f;
    public float redGoalLineX = 22.60f;

    [Header("Touchlines")]
    public float topTouchlineZ = -17.4f;
    public float bottomTouchlineZ = 17.4f;

    [Header("Goal Kick Spots")]
    public Vector3 blueGoalKickSpot =
        new Vector3(-17.844f, 0.145f, -0.133f);

    public Vector3 redGoalKickSpot =
        new Vector3(17.88f, 0.145f, -0.133f);

    [Header("Corner Spots")]
    public Vector3 redTopCorner =
        new Vector3(21.65f, 0.145f, 16.21f);

    public Vector3 redBottomCorner =
        new Vector3(21.65f, 0.145f, -16.29f);

    public Vector3 blueTopCorner =
        new Vector3(-21.53f, 0.145f, 16.19f);

    public Vector3 blueBottomCorner =
        new Vector3(-21.53f, 0.145f, -16.32f);

    private Rigidbody rb;
    private BallController ballController;

    private bool restartTriggered = false;

    void Start()
    {
        Instance = this;

        rb = GetComponent<Rigidbody>();
        ballController = GetComponent<BallController>();
    }

    void FixedUpdate()
    {
        if (restartTriggered)
            return;

        Vector3 pos = transform.position;

        // TOP TOUCHLINE
        if (pos.z < topTouchlineZ)
        {
            restartTriggered = true;

            pos.z = topTouchlineZ;
            transform.position = pos;

            StopBall();

            if (ballController.lastTouchTeam == "Red")
            {
                ClosestPlayerFinder.SelectRestartTaker(
                    transform.position,
                    "Blue");

                RestartManager.Instance?.StartThrowIn(
                    "Blue");

                UIManager.Instance?.ShowRestartBanner(
                    "THROW-IN TO BLUE");

                Debug.Log(
                    "THROW-IN TO BLUE");
            }
            else if (ballController.lastTouchTeam == "Blue")
            {
                ClosestPlayerFinder.SelectRestartTaker(
                    transform.position,
                    "Red");

                RestartManager.Instance?.StartThrowIn(
                    "Red");

                UIManager.Instance?.ShowRestartBanner(
                    "THROW-IN TO RED");

                Debug.Log(
                    "THROW-IN TO RED");
            }

            return;
        }

        // BOTTOM TOUCHLINE
        if (pos.z > bottomTouchlineZ)
        {
            restartTriggered = true;

            pos.z = bottomTouchlineZ;
            transform.position = pos;

            StopBall();

            if (ballController.lastTouchTeam == "Red")
            {
                ClosestPlayerFinder.SelectRestartTaker(
                    transform.position,
                    "Blue");

                RestartManager.Instance?.StartThrowIn(
                    "Blue");

                UIManager.Instance?.ShowRestartBanner(
                    "THROW-IN TO BLUE");

                Debug.Log(
                    "THROW-IN TO BLUE");
            }
            else if (ballController.lastTouchTeam == "Blue")
            {
                ClosestPlayerFinder.SelectRestartTaker(
                    transform.position,
                    "Red");

                RestartManager.Instance?.StartThrowIn(
                    "Red");

                UIManager.Instance?.ShowRestartBanner(
                    "THROW-IN TO RED");

                Debug.Log(
                    "THROW-IN TO RED");
            }

            return;
        }

        // BLUE GOAL LINE
        if (pos.x < blueGoalLineX)
        {
            restartTriggered = true;

            StopBall();

            if (ballController.lastTouchTeam == "Blue")
            {
                Vector3 cornerPosition =
                    pos.z >= 0
                    ? blueTopCorner
                    : blueBottomCorner;

                transform.position =
                    cornerPosition;

                ClosestPlayerFinder.SelectRestartTaker(
                    cornerPosition,
                    "Red");

                RestartManager.Instance?.StartCorner(
                    "Red");

                UIManager.Instance?.ShowRestartBanner(
                    "CORNER TO RED");

                Debug.Log(
                    "CORNER TO RED");
            }
            else if (ballController.lastTouchTeam == "Red")
            {
                transform.position =
                    blueGoalKickSpot;

                GameObject blueKeeper =
                    GameObject.Find(
                        "Blue Goalkeeper");

                if (blueKeeper != null)
                {
                    GoalkeeperController keeper =
                        blueKeeper.GetComponent
                        <GoalkeeperController>();

                    if (keeper != null)
                    {
                        keeper.EnableGoalKickMode();
                    }
                }

                RestartManager.Instance?.StartGoalKick(
                    "Blue");

                UIManager.Instance?.ShowRestartBanner(
                    "GOAL KICK TO BLUE");

                Debug.Log(
                    "GOAL KICK TO BLUE");
            }

            return;
        }

        // RED GOAL LINE
        if (pos.x > redGoalLineX)
        {
            restartTriggered = true;

            StopBall();

            if (ballController.lastTouchTeam == "Red")
            {
                Vector3 cornerPosition =
                    pos.z >= 0
                    ? redTopCorner
                    : redBottomCorner;

                transform.position =
                    cornerPosition;

                ClosestPlayerFinder.SelectRestartTaker(
                    cornerPosition,
                    "Blue");

                RestartManager.Instance?.StartCorner(
                    "Blue");

                UIManager.Instance?.ShowRestartBanner(
                    "CORNER TO BLUE");

                Debug.Log(
                    "CORNER TO BLUE");
            }
            else if (ballController.lastTouchTeam == "Blue")
            {
                transform.position =
                    redGoalKickSpot;

                GameObject redKeeper =
                    GameObject.Find(
                        "Red GoalKeeper");

                if (redKeeper != null)
                {
                    GoalkeeperController keeper =
                        redKeeper.GetComponent
                        <GoalkeeperController>();

                    if (keeper != null)
                    {
                        keeper.EnableGoalKickMode();
                    }
                }

                RestartManager.Instance?.StartGoalKick(
                    "Red");

                UIManager.Instance?.ShowRestartBanner(
                    "GOAL KICK TO RED");

                Debug.Log(
                    "GOAL KICK TO RED");
            }

            return;
        }
    }

    void StopBall()
    {
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
    }

    public void ResumePlay()
    {
        restartTriggered = false;

        Debug.Log(
            "BALL BOUNDARIES RESET");
    }
}