using UnityEngine;

public class MatchManager : MonoBehaviour
{
    public static MatchManager Instance;

    [Header("Score")]
    public int redScore = 0;
    public int blueScore = 0;

    [Header("Match Settings")]
    public float matchLengthMinutes = 15f;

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

    private void Awake()
    {
        Instance = this;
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

        StartKickOff();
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

    public void StartKickOff()
    {
        Debug.Log("KICK OFF");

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

        UIManager.Instance?.
            ShowRestartBanner(
                "KICK OFF");
    }

    // A kick-off wipes out any restart that was half set
    // up, e.g. if half time came during a throw-in
    void CancelRestarts()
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

        UIManager.Instance?.
            ShowRestartBanner(
                "HALF TIME");

        UIManager.Instance?.
            ShowResumeButton();

        Debug.Log(
            "SHOW RESUME BUTTON CALLED");
    }

    void StartFullTime()
    {
        currentState =
            MatchState.FullTime;

        clockRunning = false;

        UIManager.Instance?.
            ShowRestartBanner(
                "FULL TIME");

        Debug.Log(
            "FULL TIME");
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

        UIManager.Instance?.
            ShowRestartBanner(
                "SECOND HALF");

        StartKickOff();

        Debug.Log(
            "SECOND HALF STARTED");
    }

    public void GoalForRed()
    {
        redScore++;

        UIManager.Instance?.
            UpdateScoreboard(
                redScore,
                blueScore);

        StartKickOff();
    }

    public void GoalForBlue()
    {
        blueScore++;

        UIManager.Instance?.
            UpdateScoreboard(
                redScore,
                blueScore);

        StartKickOff();
    }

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