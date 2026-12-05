using UnityEngine;

// Runs the order of play, table-football style:
//  1. The team with the ball (the attackers) flicks one player.
//  2. Once everything has stopped moving:
//     - missed the ball, a three-touch foul, or the ball last
//       touched an opponent  ->  the other team gets the ball
//     - otherwise the defenders get one defensive flick (which
//       must not touch the ball), then the attackers go again.
// Throw-ins, corners, goal kicks and kick-offs hand the ball to
// whichever team takes them.
public class TurnManager : MonoBehaviour
{
    public static TurnManager Instance;

    public enum Phase
    {
        Paused,   // before kick-off, half time, full time
        Attack,   // attackers pick a flick
        Defend,   // defenders may make one defensive flick
        Moving    // a flick is playing out
    }

    [Header("Rules")]
    public bool allowDefensiveFlick = true;

    [Header("Waiting For Things To Stop")]
    public float settleSpeed = 0.2f;
    public float maxMoveTime = 5f;

    [Header("Fouls")]
    // After a foul, play runs on this long at most before the
    // whistle: everything stops and the ball goes back to the spot
    public float foulWhistleDelay = 1.5f;

    [Header("State (read only)")]
    public Phase phase = Phase.Paused;
    public TeamTagging.Team attackingTeam = TeamTagging.Team.Blue;
    public bool restartPending = false;
    public int turnNumber = 0;

    // When the last flick was made (goal replays start just before it)
    public float lastFlickTime;

    // The flick currently playing out
    private PlayerTurnTracker flickedTracker;
    private TeamTagging.Team flickedTeam;
    private bool flickWasDefensive;

    private float moveTimer;
    private float stillTimer;

    // A foul during the flick that's playing out
    private bool foulPending;
    private Vector3 foulSpot;
    private TeamTagging.Team freeKickTeam;
    private float foulTimer;

    // The current attack is a free kick (for the on-screen text)
    private bool freeKick;

    private Rigidbody[] bodies;
    private BallController ball;

    // Goals and the ball going out don't count after a foul -
    // the ball is brought back for the free kick instead
    public bool FoulPending => foulPending;

    public TeamTagging.Team TeamToAct =>
        phase == Phase.Defend
        ? Other(attackingTeam)
        : attackingTeam;

    public static TeamTagging.Team Other(TeamTagging.Team team)
    {
        return team == TeamTagging.Team.Red
            ? TeamTagging.Team.Blue
            : TeamTagging.Team.Red;
    }

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        FindBodies();
    }

    void FindBodies()
    {
        ball = FindAnyObjectByType<BallController>();

        PlayerFlick[] players =
            FindObjectsByType<PlayerFlick>();

        bodies = new Rigidbody[players.Length + 1];

        for (int i = 0; i < players.Length; i++)
        {
            bodies[i] = players[i].GetComponent<Rigidbody>();
        }

        if (ball != null)
        {
            bodies[players.Length] =
                ball.GetComponent<Rigidbody>();
        }
    }

    void Update()
    {
        // Space bar skips the defensive flick
        if (phase == Phase.Defend &&
            !IsComputer(TeamToAct) &&
            Input.GetKeyDown(KeyCode.Space))
        {
            SkipDefensiveFlick();
        }

        if (phase != Phase.Moving)
            return;

        moveTimer += Time.deltaTime;

        if (foulPending)
            foulTimer += Time.deltaTime;

        if (EverythingStill())
            stillTimer += Time.deltaTime;
        else
            stillTimer = 0f;

        bool settled =
            moveTimer > 0.4f &&
            stillTimer > 0.25f;

        bool foulWhistle =
            foulPending &&
            foulTimer > foulWhistleDelay;

        if (settled || foulWhistle || moveTimer > maxMoveTime)
        {
            StopEverything();
            ResolveFlick();
        }
    }

    // ---------------- Who can do what ----------------

    public bool IsComputer(TeamTagging.Team team)
    {
        MatchManager match = MatchManager.Instance;

        return match != null &&
               match.playAgainstComputer &&
               match.computerTeam == team;
    }

    // Can this team flick this player right now?
    public bool CanFlick(
        TeamTagging.Team team,
        bool isKeeper,
        bool isRestartTaker)
    {
        if (phase != Phase.Attack &&
            phase != Phase.Defend)
        {
            return false;
        }

        if (team != TeamToAct)
            return false;

        // Throw-in, corner or goal kick: only the taker
        if (restartPending)
            return isRestartTaker;

        // Keepers slide along their line instead
        return !isKeeper;
    }

    public bool CanHumanFlick(
        TeamTagging.Team team,
        bool isKeeper,
        bool isRestartTaker)
    {
        return !IsComputer(team) &&
               CanFlick(team, isKeeper, isRestartTaker);
    }

    // Dragging the throw-in / corner taker or goal kick keeper into place
    public bool CanHumanPosition(TeamTagging.Team team)
    {
        return !IsComputer(team) &&
               phase == Phase.Attack &&
               restartPending &&
               team == attackingTeam;
    }

    // Sliding your keeper along his line - allowed any time in play,
    // so you can react to the other team's shot
    public bool CanHumanSlideKeeper(TeamTagging.Team team)
    {
        return !IsComputer(team) &&
               phase != Phase.Paused;
    }

    // ---------------- Events from other scripts ----------------

    public void OnFlickReleased(
        PlayerTurnTracker tracker,
        TeamTagging.Team team)
    {
        flickedTracker = tracker;
        flickedTeam = team;
        flickWasDefensive = phase == Phase.Defend;
        lastFlickTime = Time.time;

        restartPending = false;
        ClearFoul();

        phase = Phase.Moving;

        moveTimer = 0f;
        stillTimer = 0f;
    }

    // Ball went out: play stops and the restart team gets the ball
    public void OnRestartAwarded(TeamTagging.Team team)
    {
        attackingTeam = team;
        restartPending = true;
        ClearFoul();

        if (phase == Phase.Paused)
            return;

        EndFlick();
        StopEverything();
        BeginPhase(Phase.Attack);
    }

    public void OnKickOff(TeamTagging.Team team)
    {
        EndFlick();

        attackingTeam = team;
        restartPending = false;
        ClearFoul();

        BeginPhase(Phase.Attack);
    }

    public void PauseTurns()
    {
        EndFlick();
        ClearFoul();

        phase = Phase.Paused;
        turnNumber++;
    }

    public void SkipDefensiveFlick()
    {
        if (phase != Phase.Defend)
            return;

        Debug.Log(
            TeamToAct.ToString().ToUpper() +
            " SKIPPED THE DEFENSIVE FLICK");

        BeginPhase(Phase.Attack);
    }

    // Emergency hand-over, used if a team somehow can't take its turn
    public void HandBallTo(TeamTagging.Team team)
    {
        // Never restarts play during half time or after full time
        if (phase == Phase.Paused)
            return;

        EndFlick();

        attackingTeam = team;
        restartPending = false;
        ClearFoul();

        BeginPhase(Phase.Attack);
    }

    // Called by the ball the moment a flicked player first touches it
    public void OnFlickTouchedBall(
        PlayerTurnTracker tracker,
        Vector3 ballPosition)
    {
        if (phase != Phase.Moving ||
            foulPending ||
            tracker == null ||
            tracker != flickedTracker)
        {
            return;
        }

        if (flickWasDefensive)
        {
            // A defensive flick must not touch the ball:
            // free kick to the attackers
            CallFoul(
                attackingTeam,
                ballPosition,
                "DEFENSIVE FLICK TOUCHED THE BALL");
        }
        else if (tracker.touchFoulThisTurn)
        {
            CallFoul(
                Other(flickedTeam),
                ballPosition,
                "TOO MANY TOUCHES IN A ROW");
        }
    }

    void CallFoul(
        TeamTagging.Team freeKickTo,
        Vector3 spot,
        string reason)
    {
        foulPending = true;
        foulSpot = spot;
        freeKickTeam = freeKickTo;
        foulTimer = 0f;

        string team = freeKickTo.ToString().ToUpper();

        Debug.Log(
            "FOUL - " + reason +
            " - FREE KICK TO " + team);

        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowRestartBanner(
                "FOUL! FREE KICK TO " + team);
        }
    }

    void ClearFoul()
    {
        foulPending = false;
        freeKick = false;
    }

    // ---------------- Working out what happens next ----------------

    void ResolveFlick()
    {
        freeKick = false;

        // Foul: the ball goes back to where it happened and
        // the fouled team takes a free kick from there
        if (foulPending)
        {
            foulPending = false;

            EndFlick();

            PlaceBallForFreeKick(foulSpot);

            attackingTeam = freeKickTeam;
            freeKick = true;

            BeginPhase(Phase.Attack);
            return;
        }

        bool touched =
            flickedTracker != null &&
            flickedTracker.hitBallThisTurn;

        bool foul =
            flickedTracker != null &&
            flickedTracker.touchFoulThisTurn;

        EndFlick();

        TeamTagging.Team other = Other(flickedTeam);

        // Defensive flick: attackers carry on whatever happened
        if (flickWasDefensive)
        {
            if (touched)
            {
                Debug.Log(
                    "DEFENSIVE FLICK TOUCHED THE BALL - FOUL, " +
                    attackingTeam.ToString().ToUpper() +
                    " KEEP IT");
            }

            BeginPhase(Phase.Attack);
            return;
        }

        if (!touched)
        {
            Debug.Log(
                "MISSED BALL - POSSESSION TO " +
                other.ToString().ToUpper());

            if (ball != null)
                ball.ResetTouchStreak();

            attackingTeam = other;
        }
        else if (foul)
        {
            Debug.Log(
                "THREE TOUCH FOUL - POSSESSION TO " +
                other.ToString().ToUpper());

            attackingTeam = other;
        }
        else if (ball != null &&
                 ball.lastTouchTeam == other.ToString())
        {
            Debug.Log(
                "BALL LOST - POSSESSION TO " +
                other.ToString().ToUpper());

            attackingTeam = other;
        }
        else
        {
            // Kept the ball
            attackingTeam = flickedTeam;

            if (allowDefensiveFlick)
            {
                BeginPhase(Phase.Defend);
                return;
            }
        }

        BeginPhase(Phase.Attack);
    }

    void BeginPhase(Phase newPhase)
    {
        phase = newPhase;
        turnNumber++;

        if (ball != null)
        {
            ball.possessionTeam =
                attackingTeam.ToString();
        }

        Debug.Log(
            "TURN " + turnNumber + ": " + StatusText);
    }

    void EndFlick()
    {
        if (flickedTracker != null)
        {
            flickedTracker.EndTurn();
        }

        flickedTracker = null;
    }

    bool EverythingStill()
    {
        if (bodies == null)
            FindBodies();

        float limit = settleSpeed * settleSpeed;

        foreach (Rigidbody body in bodies)
        {
            if (body == null || body.isKinematic)
                continue;

            if (body.linearVelocity.sqrMagnitude > limit)
                return false;
        }

        return true;
    }

    // Puts the ball back on the foul spot, still, and moves any
    // player standing on that spot just far enough out of the way
    void PlaceBallForFreeKick(Vector3 spot)
    {
        if (ball == null)
            return;

        if (bodies == null)
            FindBodies();

        Rigidbody ballBody = ball.GetComponent<Rigidbody>();

        ball.transform.position = spot;

        if (ballBody != null)
        {
            ballBody.linearVelocity = Vector3.zero;
            ballBody.angularVelocity = Vector3.zero;
        }

        ball.ResetTouchStreak();

        Collider ballCollider = ball.GetComponent<Collider>();

        float ballRadius =
            ballCollider != null
            ? ballCollider.bounds.extents.x
            : 0.2f;

        foreach (Rigidbody body in bodies)
        {
            if (body == null || body == ballBody)
                continue;

            Collider playerCollider = body.GetComponent<Collider>();

            float playerRadius =
                playerCollider != null
                ? playerCollider.bounds.extents.x
                : 0.3f;

            Vector3 playerPos = body.transform.position;
            Vector3 away = playerPos - spot;
            away.y = 0f;

            float clearance = playerRadius + ballRadius + 0.05f;

            if (away.magnitude >= clearance)
                continue;

            Vector3 direction =
                away.sqrMagnitude > 0.0001f
                ? away.normalized
                : Vector3.right;

            Vector3 moved = spot + direction * clearance;
            moved.y = playerPos.y;

            body.transform.position = moved;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }

        Debug.Log(
            "BALL BACK ON THE FOUL SPOT - FREE KICK TO " +
            freeKickTeam.ToString().ToUpper());
    }

    // Stops any slow drifting so the next turn starts from rest
    void StopEverything()
    {
        if (bodies == null)
            FindBodies();

        foreach (Rigidbody body in bodies)
        {
            if (body == null || body.isKinematic)
                continue;

            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
    }

    // ---------------- Text for the on-screen panel ----------------

    // Kept short - the panel is small
    public string StatusText
    {
        get
        {
            if (phase == Phase.Paused)
                return PausedText();

            TeamTagging.Team team =
                phase == Phase.Moving
                ? attackingTeam
                : TeamToAct;

            string name =
                IsComputer(team)
                ? "CPU"
                : team.ToString().ToUpper();

            switch (phase)
            {
                case Phase.Attack:
                    if (restartPending)
                        return name + " " + RestartName();

                    return freeKick
                        ? name + " FREE KICK"
                        : name + " TO PLAY";

                case Phase.Defend:
                    return name + " DEFENDS";

                default:
                    return name + " ATTACKING";
            }
        }
    }

    string RestartName()
    {
        RestartManager restarts = RestartManager.Instance;

        if (restarts == null)
            return "RESTART";

        switch (restarts.currentRestart)
        {
            case RestartManager.RestartType.ThrowIn:
                return "THROW-IN";

            case RestartManager.RestartType.Corner:
                return "CORNER";

            case RestartManager.RestartType.GoalKick:
                return "GOAL KICK";
        }

        return "RESTART";
    }

    string PausedText()
    {
        MatchManager match = MatchManager.Instance;

        if (match == null)
            return "";

        if (ReplayManager.Instance != null &&
            ReplayManager.Instance.IsPlaying)
        {
            return "REPLAY";
        }

        if (match.GoalInProgress)
            return "GOAL!";

        if (match.currentState == MatchManager.MatchState.HalfTime)
            return "HALF TIME";

        if (match.currentState == MatchManager.MatchState.FullTime)
        {
            if (match.redScore > match.blueScore)
                return "RED WIN!";

            if (match.blueScore > match.redScore)
                return "BLUE WIN!";

            return "IT'S A DRAW";
        }

        return "";
    }
}
