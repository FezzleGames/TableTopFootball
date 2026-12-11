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

    private RigidbodyConstraints normalConstraints;

    private bool restartTriggered = false;

    // Set while giving the goal kick or corner for a throw-in that
    // went straight in, so the banner says why it isn't a goal
    private bool noGoalFromThrowIn = false;

    void Awake()
    {
        // Set up in Awake so other scripts can
        // use this from their own Start()
        Instance = this;

        rb = GetComponent<Rigidbody>();
        ballController = GetComponent<BallController>();

        normalConstraints = rb.constraints;

        // The posts are very thin - without this a hard
        // shot can pass straight through them
        rb.collisionDetectionMode =
            CollisionDetectionMode.ContinuousDynamic;
    }

    void FixedUpdate()
    {
        if (restartTriggered)
            return;

        // After a foul the ball is coming back for a free kick,
        // so going out of play doesn't count
        if (TurnManager.Instance != null &&
            TurnManager.Instance.FoulPending)
        {
            return;
        }

        // A goal has just gone in (the ball is over the goal line
        // on purpose) or its replay is playing
        if (MatchManager.Instance != null &&
            MatchManager.Instance.GoalInProgress)
        {
            return;
        }

        Vector3 pos = transform.position;

        bool overTouchline =
            pos.z < topTouchlineZ ||
            pos.z > bottomTouchlineZ;

        bool overBlueGoalLine =
            pos.x < blueGoalLineX;

        bool overRedGoalLine =
            pos.x > redGoalLineX;

        if (!overTouchline &&
            !overBlueGoalLine &&
            !overRedGoalLine)
        {
            return;
        }

        restartTriggered = true;

        StopBall();

        ballController.ResetTouchStreak();

        string lastTeam =
            ballController.lastTouchTeam;

        // Safety net: nobody we know touched it last, so no
        // restart can be given. Put the ball back just inside
        // the lines and play on, instead of freezing the game.
        if (lastTeam != "Red" &&
            lastTeam != "Blue")
        {
            transform.position =
                new Vector3(
                    Mathf.Clamp(pos.x, blueGoalLineX + 0.5f, redGoalLineX - 0.5f),
                    pos.y,
                    Mathf.Clamp(pos.z, topTouchlineZ + 0.5f, bottomTouchlineZ - 0.5f));

            Debug.LogWarning(
                "BALL OUT BUT NO LAST TOUCH - PLAY ON");

            ResumePlay();

            return;
        }

        string otherTeam =
            lastTeam == "Red"
            ? "Blue"
            : "Red";

        // TOUCHLINES - throw-in to the other team
        if (overTouchline)
        {
            pos.x = Mathf.Clamp(pos.x, blueGoalLineX, redGoalLineX);
            pos.z = Mathf.Clamp(pos.z, topTouchlineZ, bottomTouchlineZ);

            transform.position = pos;

            AwardThrowIn(otherTeam);

            return;
        }

        // GOAL LINES
        OutOverGoalLine(
            overBlueGoalLine,
            pos.z,
            lastTeam);
    }

    // Over a goal line: a corner if the side defending that goal
    // touched it last, otherwise a goal kick
    void OutOverGoalLine(
        bool blueLine,
        float z,
        string lastTeam)
    {
        // BLUE GOAL LINE
        if (blueLine)
        {
            if (lastTeam == "Blue")
            {
                AwardCorner(
                    "Red",
                    z >= 0
                    ? blueTopCorner
                    : blueBottomCorner);
            }
            else
            {
                AwardGoalKick(
                    "Blue",
                    blueGoalKickSpot);
            }

            return;
        }

        // RED GOAL LINE
        if (lastTeam == "Red")
        {
            AwardCorner(
                "Blue",
                z >= 0
                ? redTopCorner
                : redBottomCorner);
        }
        else
        {
            AwardGoalKick(
                "Red",
                redGoalKickSpot);
        }
    }

    // The ball went into a goal straight from a throw-in, which can't
    // score: another player has to touch it first. It's out of play over
    // that goal line instead - a goal kick, or a corner if it went into
    // the thrower's own goal (the thrower's side touched it last).
    public void NoGoalFromThrowIn(bool blueGoal)
    {
        if (restartTriggered)
            return;

        restartTriggered = true;

        StopBall();

        ballController.ResetTouchStreak();

        Debug.Log(
            "NO GOAL - STRAIGHT FROM A THROW-IN");

        RetroAudio.FoulWhistle();

        noGoalFromThrowIn = true;

        OutOverGoalLine(
            blueGoal,
            transform.position.z,
            ballController.lastTouchTeam);

        noGoalFromThrowIn = false;
    }

    // Says what the restart is - or, for a throw-in that went
    // straight in, why there's no goal
    void Banner(string message)
    {
        if (UIManager.Instance == null)
            return;

        UIManager.Instance.ShowRestartBanner(
            noGoalFromThrowIn
            ? "NO GOAL - STRAIGHT FROM A THROW-IN"
            : message);
    }

    void AwardThrowIn(string team)
    {
        if (!SetUpRestartTaker(
            transform.position,
            team))
        {
            return;
        }

        if (RestartManager.Instance != null)
        {
            RestartManager.Instance
                .StartThrowIn(team);
        }

        TellTurnManager(team);

        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowRestartBanner(
                "THROW-IN TO " + Clubs.NameOf(team));
        }

        Debug.Log(
            "THROW-IN TO " + team.ToUpper());
    }

    void AwardCorner(
        string team,
        Vector3 cornerSpot)
    {
        transform.position = cornerSpot;

        if (!SetUpRestartTaker(
            cornerSpot,
            team))
        {
            return;
        }

        if (RestartManager.Instance != null)
        {
            RestartManager.Instance
                .StartCorner(team);
        }

        TellTurnManager(team);

        Banner(
            "CORNER TO " + Clubs.NameOf(team));

        Debug.Log(
            "CORNER TO " + team.ToUpper());
    }

    void AwardGoalKick(
        string team,
        Vector3 goalKickSpot)
    {
        transform.position = goalKickSpot;

        GoalkeeperController keeper =
            FindKeeper(team);

        // Safety net: no keeper to take it, so play on
        if (keeper == null)
        {
            Debug.LogWarning(
                "NO " + team.ToUpper() +
                " KEEPER FOUND - PLAY ON");

            ResumePlay();

            return;
        }

        keeper.EnableGoalKickMode();

        FreezeBall();

        if (RestartManager.Instance != null)
        {
            RestartManager.Instance
                .StartGoalKick(team);
        }

        TellTurnManager(team);

        Banner(
            "GOAL KICK TO " + Clubs.NameOf(team));

        Debug.Log(
            "GOAL KICK TO " + team.ToUpper());
    }

    // Play stops and the restart team gets the ball
    void TellTurnManager(string team)
    {
        if (TurnManager.Instance == null)
            return;

        TurnManager.Instance.OnRestartAwarded(
            team == "Red"
            ? TeamTagging.Team.Red
            : TeamTagging.Team.Blue);
    }

    // Picks and places the player who takes a throw-in or
    // corner. If nobody can take it, plays on rather than
    // leaving the game stuck.
    bool SetUpRestartTaker(
        Vector3 restartSpot,
        string team)
    {
        GameObject taker =
            ClosestPlayerFinder.SelectRestartTaker(
                restartSpot,
                team);

        if (taker == null)
        {
            Debug.LogWarning(
                "NO " + team.ToUpper() +
                " RESTART TAKER FOUND - PLAY ON");

            ResumePlay();

            return false;
        }

        FreezeBall();

        return true;
    }

    // Finds a team's keeper by its scripts rather than its
    // name, so renaming the keepers can't break goal kicks
    GoalkeeperController FindKeeper(string team)
    {
        GoalkeeperController[] keepers =
            FindObjectsByType<GoalkeeperController>();

        foreach (GoalkeeperController keeper in keepers)
        {
            TeamTagging teamTag =
                keeper.GetComponent<TeamTagging>();

            if (teamTag != null &&
                teamTag.team.ToString() == team)
            {
                return keeper;
            }
        }

        return null;
    }

    void StopBall()
    {
        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
    }

    // Holds the ball still on its spot while a restart is
    // set up, so players being dragged into position
    // can't knock it away
    void FreezeBall()
    {
        StopBall();

        rb.constraints =
            RigidbodyConstraints.FreezeAll;
    }

    public void UnfreezeBall()
    {
        rb.constraints = normalConstraints;
    }

    // Holds the ball still on its spot for a free kick, until the
    // taker flicks it
    public void HoldBall()
    {
        FreezeBall();
    }

    public void ResumePlay()
    {
        restartTriggered = false;

        UnfreezeBall();

        Debug.Log(
            "BALL BOUNDARIES RESET");
    }
}
