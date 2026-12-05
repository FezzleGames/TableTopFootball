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

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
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

        // Reset ball to centre spot
        if (ball != null && centreSpot != null)
        {
            ball.position = centreSpot.position;

            Rigidbody rb =
                ball.GetComponent<Rigidbody>();

            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }

        // Reset player positions
        if (TacticsManager.Instance != null)
        {
            TacticsManager.Instance
                .ApplyCurrentFormation();
        }

        UIManager.Instance?.
            ShowRestartBanner(
                "KICK OFF");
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