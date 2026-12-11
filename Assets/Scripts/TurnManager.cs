using UnityEngine;

// Runs the order of play, table-football style:
//  1. The team with the ball (the attackers) flicks one player.
//  2. Once everything has stopped moving:
//     - missed the ball, a three-touch foul, or the ball last
//       touched an opponent  ->  the other team gets the ball
//     - otherwise the defenders get one defensive flick (which
//       must not touch the ball), then the attackers go again.
// Throw-ins, corners, goal kicks and kick-offs hand the ball to
// whichever team takes them. Before a corner each team may first flick
// three players into position (one each before a throw-in): the
// attackers go first, then the defenders, then the restart is taken.
// A foul gives a free kick from where it happened, taken by one player
// dragged into place like a corner taker.
public class TurnManager : MonoBehaviour
{
    public static TurnManager Instance;

    public enum Phase
    {
        Paused,   // before kick-off, half time, full time
        Attack,   // attackers pick a flick
        Defend,   // defenders may make one defensive flick
        Moving,   // a flick is playing out
        Setup     // before a corner or throw-in: a team flicks a player into position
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
    private bool flickWasSetup;

    // Before a corner or throw-in: the team making set-up moves
    private TeamTagging.Team setupTeam;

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
        phase == Phase.Defend ? Other(attackingTeam) :
        phase == Phase.Setup ? setupTeam :
        attackingTeam;

    // Set-up moves before a corner or throw-in are going on
    // (including one playing out)
    public bool SettingUp =>
        phase == Phase.Setup ||
        (phase == Phase.Moving && flickWasSetup);

    // The team making set-up moves, while SettingUp
    public TeamTagging.Team SetupTeam => setupTeam;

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
        // Space bar skips the defensive flick, or the rest
        // of a team's set-up moves
        if ((phase == Phase.Defend || phase == Phase.Setup) &&
            !IsComputer(TeamToAct) &&
            !MenuOpen &&
            Input.GetKeyDown(KeyCode.Space))
        {
            SkipTurn();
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

    // People can't flick or drag anything while a menu is up
    static bool MenuOpen =>
        MenuManager.Instance != null &&
        MenuManager.Instance.IsMenuOpen;

    public bool IsComputer(TeamTagging.Team team)
    {
        MatchManager match = MatchManager.Instance;

        return match != null &&
               match.playAgainstComputer &&
               match.computerTeam == team;
    }

    // Can this team flick this player right now?
    //   isRestartTaker - the flick would take the restart (taker in place)
    //   isTaker        - this is the player picked to take the restart
    public bool CanFlick(
        TeamTagging.Team team,
        bool isKeeper,
        bool isRestartTaker,
        bool isTaker = false)
    {
        if (phase != Phase.Attack &&
            phase != Phase.Defend &&
            phase != Phase.Setup)
        {
            return false;
        }

        if (team != TeamToAct)
            return false;

        // Set-up moves: any outfield player except the taker, who
        // waits to take the kick
        if (phase == Phase.Setup)
            return !isKeeper && !isTaker;

        // Throw-in, corner or goal kick: only the taker
        if (restartPending)
            return isRestartTaker;

        // Keepers slide along their line instead
        return !isKeeper;
    }

    public bool CanHumanFlick(
        TeamTagging.Team team,
        bool isKeeper,
        bool isRestartTaker,
        bool isTaker = false)
    {
        return !IsComputer(team) &&
               !MenuOpen &&
               CanFlick(team, isKeeper, isRestartTaker, isTaker);
    }

    // Dragging the throw-in / corner taker or goal kick keeper into place
    public bool CanHumanPosition(TeamTagging.Team team)
    {
        return !IsComputer(team) &&
               !MenuOpen &&
               phase == Phase.Attack &&
               restartPending &&
               team == attackingTeam;
    }

    // Sliding your keeper along his line - allowed any time in play,
    // so you can react to the other team's shot
    public bool CanHumanSlideKeeper(TeamTagging.Team team)
    {
        return !IsComputer(team) &&
               !MenuOpen &&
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
        flickWasSetup = phase == Phase.Setup;
        lastFlickTime = Time.time;

        // A set-up move isn't the restart itself - that's still to come
        if (!flickWasSetup)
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

        // Set-up moves first (corners and throw-ins), then the restart
        NextSetupStep();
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

    // Space bar or the Skip / Done button
    public void SkipTurn()
    {
        if (phase == Phase.Defend)
            SkipDefensiveFlick();
        else if (phase == Phase.Setup)
            SkipSetupMoves();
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

    // The team setting up doesn't want any more set-up moves
    public void SkipSetupMoves()
    {
        if (phase != Phase.Setup)
            return;

        if (RestartManager.Instance != null)
        {
            RestartManager.Instance.EndMoves(
                setupTeam == attackingTeam);
        }

        NextSetupStep();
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

        // A set-up move that bumps the ball: it's held on its spot,
        // so no harm done
        if (flickWasSetup)
            return;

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

        RetroAudio.FoulWhistle();

        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowRestartBanner(
                "FOUL! FREE KICK TO " + Clubs.NameOf(freeKickTo));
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
        // A set-up move before a corner or throw-in: nothing to judge,
        // just count it and move on
        if (flickWasSetup)
        {
            flickWasSetup = false;

            EndFlick();

            if (ball != null)
                ball.ResetTouchStreak();

            if (RestartManager.Instance != null)
            {
                RestartManager.Instance.UseMove(
                    flickedTeam == attackingTeam);
            }

            NextSetupStep();
            return;
        }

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

            // One player takes it, dragged into place like a corner.
            // (If nobody can, any player may play it instead.)
            if (SetUpFreeKickTaker())
            {
                restartPending = true;
                NextSetupStep();
                return;
            }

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

    // Before a corner or throw-in the attackers make their set-up
    // moves, then the defenders. With none left, the restart is taken.
    void NextSetupStep()
    {
        RestartManager restarts = RestartManager.Instance;

        if (restartPending &&
            restarts != null &&
            restarts.restartActive)
        {
            if (restarts.MovesLeft(true) > 0)
            {
                setupTeam = attackingTeam;
                BeginPhase(Phase.Setup);
                return;
            }

            if (restarts.MovesLeft(false) > 0)
            {
                setupTeam = Other(attackingTeam);
                BeginPhase(Phase.Setup);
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
        flickWasSetup = false;

        // A throw-in's flick is over, so it's no longer straight
        // from the throw-in
        if (ball != null)
            ball.ThrowInOver();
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

        // Just inside the lines, so the ball can't count as out of play
        BallBoundaries lines = BallBoundaries.Instance;

        if (lines != null)
        {
            spot.x = Mathf.Clamp(
                spot.x,
                lines.blueGoalLineX + 0.3f,
                lines.redGoalLineX - 0.3f);

            spot.z = Mathf.Clamp(
                spot.z,
                lines.topTouchlineZ + 0.3f,
                lines.bottomTouchlineZ - 0.3f);
        }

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

    // The fouled team's nearest outfield player takes the free kick. They
    // start just behind the ball and can be dragged into place, like a
    // corner taker; the ball is held on its spot until the kick.
    bool SetUpFreeKickTaker()
    {
        if (ball == null)
            return false;

        GameObject taker = ClosestPlayerFinder.SelectRestartTaker(
            ball.transform.position,
            attackingTeam.ToString(),
            BehindTheBall(attackingTeam));

        if (taker == null)
            return false;

        if (BallBoundaries.Instance != null)
            BallBoundaries.Instance.HoldBall();

        if (RestartManager.Instance != null)
            RestartManager.Instance.StartFreeKick(attackingTeam.ToString());

        return true;
    }

    // Where a free kick taker starts: on their own goal's side of the
    // ball, facing the way they attack
    static Vector3 BehindTheBall(TeamTagging.Team team)
    {
        BallBoundaries lines = BallBoundaries.Instance;

        float ownGoalX =
            lines == null
            ? (team == TeamTagging.Team.Blue ? -1f : 1f)
            : (team == TeamTagging.Team.Blue ? lines.blueGoalLineX : lines.redGoalLineX);

        float middleX =
            lines == null
            ? 0f
            : (lines.blueGoalLineX + lines.redGoalLineX) * 0.5f;

        return new Vector3(Mathf.Sign(ownGoalX - middleX) * 0.6f, 0f, 0f);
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

            // e.g. "BLUE MOVE 2 OF 3"
            if (SettingUp)
                return NameOf(setupTeam) + " " + SetupMoveText();

            TeamTagging.Team team =
                phase == Phase.Moving
                ? attackingTeam
                : TeamToAct;

            string name = NameOf(team);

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

    // The club's three-letter code, e.g. "NLF" (the panel is small)
    public string NameOf(TeamTagging.Team team)
    {
        return Clubs.CodeOf(team);
    }

    // Which set-up move this is, e.g. "MOVE 2 OF 3"
    string SetupMoveText()
    {
        RestartManager restarts = RestartManager.Instance;

        if (restarts == null || restarts.MovesEach <= 0)
            return "SET-UP";

        int total = restarts.MovesEach;

        int number = Mathf.Clamp(
            total - restarts.MovesLeft(setupTeam == attackingTeam) + 1,
            1,
            total);

        return "MOVE " + number + " OF " + total;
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

            case RestartManager.RestartType.FreeKick:
                return "FREE KICK";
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
                return Clubs.CodeOf(TeamTagging.Team.Red) + " WIN!";

            if (match.blueScore > match.redScore)
                return Clubs.CodeOf(TeamTagging.Team.Blue) + " WIN!";

            return "IT'S A DRAW";
        }

        return "";
    }
}
