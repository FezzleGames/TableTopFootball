using UnityEngine;

public class MatchManager : MonoBehaviour
{
    public static MatchManager Instance;

    [Header("Score")]
    public int redScore = 0;
    public int blueScore = 0;

    [Header("Match Settings")]
    public float matchLengthMinutes = 15f;

    [Header("Opponent")]
    // Untick to play two people on one computer
    public bool playAgainstComputer = true;
    public TeamTagging.Team computerTeam = TeamTagging.Team.Red;

    [Tooltip("How well the computer's outfield players aim and choose moves")]
    [Range(0f, 1f)]
    public float computerSkill = 0.6f;

    [Tooltip("How quickly and accurately the computer's keeper reacts to shots")]
    [Range(0f, 1f)]
    public float computerKeeperSkill = 0.35f;

    [Header("Kick Off")]
    // Kicks off the first half - the other team starts the second
    public TeamTagging.Team firstHalfKickOff = TeamTagging.Team.Blue;

    [Header("Replays")]
    [Tooltip("Show a skippable replay after every goal")]
    public bool goalReplays = true;

    [Header("Menus")]
    [Tooltip("Skip the title and setup screens and go straight into a match with the last settings - handy when testing")]
    public bool quickStart = false;

    [Header("Ball")]
    public Transform ball;
    public Transform centreSpot;

    private float elapsedTime = 0f;

    public enum MatchState
    {
        FirstHalf,
        HalfTime,
        SecondHalf,
        FullTime
    }

    public MatchState currentState =
        MatchState.FirstHalf;

    private bool clockRunning = true;

    // Used if the Centre Spot slot is left empty
    private Vector3 ballStartPosition;

    // From the moment a goal goes in until the kick-off after it
    // (the celebration and replay). Play is stopped meanwhile.
    public bool GoalInProgress { get; private set; }

    private void Awake()
    {
        Instance = this;

        // The turn system and the computer player are added in
        // code, so nothing needs adding to the scene
        if (!TryGetComponent(out TurnManager _))
        {
            gameObject.AddComponent<TurnManager>();
        }

        if (!TryGetComponent(out ComputerPlayer _))
        {
            gameObject.AddComponent<ComputerPlayer>();
        }

        if (!TryGetComponent(out ReplayManager _))
        {
            gameObject.AddComponent<ReplayManager>();
        }

        // The title screen, setup, pause and half/full time menus
        if (!TryGetComponent(out MenuManager _))
        {
            gameObject.AddComponent<MenuManager>();
        }

        // The little footballers standing on the plates
        if (!TryGetComponent(out PlayerFigures _))
        {
            gameObject.AddComponent<PlayerFigures>();
        }

        // The felt pitch, its markings, the table and the goals
        if (!TryGetComponent(out PitchBuilder _))
        {
            gameObject.AddComponent<PitchBuilder>();
        }

        // The home club's ground round it
        if (!TryGetComponent(out StadiumBuilder _))
        {
            gameObject.AddComponent<StadiumBuilder>();
        }
    }

    private void Start()
    {
        // If the Ball slot is empty, find the ball ourselves
        if (ball == null)
        {
            BallController foundBall =
                FindAnyObjectByType<BallController>();

            if (foundBall != null)
            {
                ball = foundBall.transform;
            }
        }

        // Remember where the ball starts, in case
        // the Centre Spot slot is empty
        if (ball != null)
        {
            ballStartPosition = ball.position;
        }

        // The menus start the match, after the title and setup screens
        if (MenuManager.Instance != null)
        {
            clockRunning = false;
            MenuManager.Instance.OnMatchReady();
            return;
        }

        StartKickOff(firstHalfKickOff, null);
    }

    // Starts the match from the first whistle (the menus call this)
    public void BeginMatch()
    {
        elapsedTime = 0f;
        redScore = 0;
        blueScore = 0;

        UIManager.Instance?.
            UpdateScoreboard(
                redScore,
                blueScore);

        currentState = MatchState.FirstHalf;
        clockRunning = true;

        StartKickOff(firstHalfKickOff, null);
    }

    private void Update()
    {
        if (!clockRunning)
            return;

        elapsedTime += Time.deltaTime;

        float halfTime =
            (matchLengthMinutes * 60f) / 2f;

        float fullTime =
            matchLengthMinutes * 60f;

        if (currentState ==
            MatchState.FirstHalf &&
            elapsedTime >= halfTime)
        {
            StartHalfTime();
        }

        if (currentState ==
            MatchState.SecondHalf &&
            elapsedTime >= fullTime)
        {
            StartFullTime();
        }
    }

    // Kept for anything wired up in the Inspector
    public void StartKickOff()
    {
        StartKickOff(firstHalfKickOff, null);
    }

    public void StartKickOff(
        TeamTagging.Team kickingTeam,
        string banner)
    {
        Debug.Log(
            "KICK OFF - " +
            kickingTeam.ToString().ToUpper());

        // The computer may change its formation first
        string change = ComputerRethinks();

        LineUp();

        // The kicking team has the ball
        if (TurnManager.Instance != null)
        {
            TurnManager.Instance.OnKickOff(kickingTeam);
        }

        RetroAudio.KickOffWhistle();

        UIManager.Instance?.
            ShowRestartBanner(
                change ??
                banner ??
                "KICK OFF - " + Clubs.NameOf(kickingTeam));
    }

    // At each kick-off the computer looks at the score and the clock
    // and may change its formation (see ComputerTactics). Returns the
    // news for the banner, or null if it carries on as it was.
    string ComputerRethinks()
    {
        TacticsManager tactics = TacticsManager.Instance;

        if (tactics == null ||
            !playAgainstComputer ||
            !tactics.computerPicksOwn)
        {
            return null;
        }

        int ahead =
            tactics.computerTeam == TeamTagging.Team.Red
            ? redScore - blueScore
            : blueScore - redScore;

        if (!tactics.PickComputerFormation(ahead, PlayedFraction))
            return null;

        string formation =
            TacticsManager.NameOf(tactics.computerFormation);

        Debug.Log(
            "COMPUTER SWITCHES TO " + formation);

        return Clubs.NameOf(tactics.computerTeam) +
               " SWITCH TO " + formation;
    }

    // Ball on the centre spot, both teams in formation and the keepers
    // on their line. Also used behind the title screen.
    public void LineUp()
    {
        // Clear any throw-in, corner or goal kick
        // that was still being set up
        CancelRestarts();

        // Reset ball to centre spot
        if (ball != null)
        {
            ball.position =
                centreSpot != null
                ? centreSpot.position
                : ballStartPosition;

            Rigidbody rb =
                ball.GetComponent<Rigidbody>();

            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }

            BallController ballController =
                ball.GetComponent<BallController>();

            if (ballController != null)
            {
                ballController.ResetTouchStreak();
            }
        }

        // Reset player positions
        if (TacticsManager.Instance != null)
        {
            TacticsManager.Instance
                .ApplyCurrentFormation();
        }

        // Keepers aren't part of the formation, so put them
        // back on their line separately. This also cancels
        // any goal kick that was still being set up.
        GoalkeeperController[] keepers =
            FindObjectsByType<GoalkeeperController>();

        foreach (GoalkeeperController keeper in keepers)
        {
            keeper.ReturnToGoal();
        }

        // Figures knocked round during play face the
        // goal they attack again
        PlayerFigure.FaceAllForward();
    }

    // A kick-off wipes out any restart that was half set
    // up, e.g. if half time came during a throw-in
    public void CancelRestarts()
    {
        if (BallBoundaries.Instance != null)
        {
            BallBoundaries.Instance.ResumePlay();
        }

        if (RestartManager.Instance != null &&
            RestartManager.Instance.restartActive)
        {
            RestartManager.Instance.FinishRestart();
        }

        PlayerTurnTracker[] players =
            FindObjectsByType<PlayerTurnTracker>();

        foreach (PlayerTurnTracker player in players)
        {
            if (player.restartPositioningMode)
            {
                player.CompleteRestart();
            }
        }
    }

    void StartHalfTime()
    {
        Debug.Log(
            "HALF TIME REACHED");

        currentState =
            MatchState.HalfTime;

        clockRunning = false;

        // Nobody can flick during the break
        if (TurnManager.Instance != null)
        {
            TurnManager.Instance.PauseTurns();
        }

        RetroAudio.HalfTimeWhistle();

        if (MenuManager.Instance != null)
        {
            MenuManager.Instance.ShowHalfTime();
            return;
        }

        UIManager.Instance?.
            ShowRestartBanner(
                "HALF TIME");

        UIManager.Instance?.
            ShowResumeButton();
    }

    void StartFullTime()
    {
        currentState =
            MatchState.FullTime;

        clockRunning = false;

        if (TurnManager.Instance != null)
        {
            TurnManager.Instance.PauseTurns();
        }

        RetroAudio.FullTimeWhistle();

        if (MenuManager.Instance != null)
        {
            MenuManager.Instance.ShowFullTime();
        }
        else
        {
            UIManager.Instance?.
                ShowFullTime(
                    redScore,
                    blueScore);
        }

        Debug.Log(
            "FULL TIME - RED " + redScore +
            " BLUE " + blueScore);
    }

    public void StartSecondHalf()
    {
        if (currentState !=
            MatchState.HalfTime)
        {
            return;
        }

        currentState =
            MatchState.SecondHalf;

        clockRunning = true;

        UIManager.Instance?.
            HideResumeButton();

        // The team that didn't kick off the first half starts the second
        StartKickOff(
            TurnManager.Other(firstHalfKickOff),
            "SECOND HALF");

        Debug.Log(
            "SECOND HALF STARTED");
    }

    // Returns false if the goal doesn't count (half time / full time)
    public bool GoalForRed()
    {
        if (!InPlay() || GoalInProgress)
            return false;

        redScore++;

        UIManager.Instance?.
            UpdateScoreboard(
                redScore,
                blueScore);

        // The team that conceded kicks off
        AfterGoal(TeamTagging.Team.Blue);

        return true;
    }

    public bool GoalForBlue()
    {
        if (!InPlay() || GoalInProgress)
            return false;

        blueScore++;

        UIManager.Instance?.
            UpdateScoreboard(
                redScore,
                blueScore);

        AfterGoal(TeamTagging.Team.Red);

        return true;
    }

    // Stops play and the clock, shows the goal (and replay), then kicks off
    void AfterGoal(TeamTagging.Team kickOffTeam)
    {
        GoalInProgress = true;
        clockRunning = false;

        // The crowd goes wild
        RetroAudio.Goal();

        if (MenuManager.Instance != null)
        {
            MenuManager.Instance.ShowGoalSplash();
        }

        float flickTime = Time.time;

        if (TurnManager.Instance != null)
        {
            flickTime = TurnManager.Instance.lastFlickTime;
            TurnManager.Instance.PauseTurns();
        }

        if (ReplayManager.Instance != null)
        {
            ReplayManager.Instance.PlayGoalSequence(
                Time.time,
                flickTime,
                goalReplays,
                () => FinishGoal(kickOffTeam));
        }
        else
        {
            FinishGoal(kickOffTeam);
        }
    }

    void FinishGoal(TeamTagging.Team kickOffTeam)
    {
        GoalInProgress = false;

        if (InPlay())
            clockRunning = true;

        StartKickOff(kickOffTeam, null);
    }

    bool InPlay()
    {
        return currentState == MatchState.FirstHalf ||
               currentState == MatchState.SecondHalf;
    }

    // How much of the match has been played, 0 to 1
    public float PlayedFraction =>
        matchLengthMinutes > 0f
        ? Mathf.Clamp01(elapsedTime / (matchLengthMinutes * 60f))
        : 0f;

    public string GetMatchTime()
    {
        int minutes =
            Mathf.FloorToInt(
                elapsedTime / 60f);

        int seconds =
            Mathf.FloorToInt(
                elapsedTime % 60f);

        return minutes.ToString("00") +
               ":" +
               seconds.ToString("00");
    }
}
