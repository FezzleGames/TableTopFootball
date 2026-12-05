using TMPro;
using UnityEngine;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance;

    [Header("UI References")]
    public TextMeshProUGUI scoreboardText;
    public TextMeshProUGUI possessionText;
    public TextMeshProUGUI restartText;
    public TextMeshProUGUI moveCounterText;
    public TextMeshProUGUI matchClockText;

    [Header("Panels")]
    public GameObject restartPanel;

    [Header("Buttons")]
    public GameObject resumeMatchButton;

    private void Awake()
    {
        Instance = this;

        Debug.Log(
            "UIManager attached to object: " +
            gameObject.name);

        Debug.Log(
            "Resume button at Awake: " +
            (resumeMatchButton == null
                ? "NULL"
                : resumeMatchButton.name));
    }

    private void Start()
    {
        Debug.Log(
            "Resume button at Start: " +
            (resumeMatchButton == null
                ? "NULL"
                : resumeMatchButton.name));

        UpdateScoreboard(0, 0);

        if (restartPanel != null)
        {
            restartPanel.SetActive(false);
        }

        if (resumeMatchButton != null)
        {
            resumeMatchButton.SetActive(false);

            Debug.Log(
                "Resume button hidden at startup");
        }
    }

    private void Update()
    {
        UpdateClock();
        UpdatePossession();
        UpdateMoveCounter();
    }

    private void UpdateClock()
    {
        if (MatchManager.Instance == null)
            return;

        if (matchClockText == null)
            return;

        matchClockText.text =
            MatchManager.Instance.GetMatchTime();
    }

    private void UpdatePossession()
    {
        BallController ball =
            FindAnyObjectByType<BallController>();

        if (ball == null)
            return;

        if (possessionText == null)
            return;

        if (ball.possessionTeam == "Blue")
        {
            possessionText.text =
                "BLUE ATTACKING";
        }
        else if (ball.possessionTeam == "Red")
        {
            possessionText.text =
                "RED ATTACKING";
        }
    }

    private void UpdateMoveCounter()
    {
        if (RestartManager.Instance == null)
            return;

        if (moveCounterText == null)
            return;

        RestartManager rm =
            RestartManager.Instance;

        if (!rm.restartActive)
        {
            moveCounterText.text = "";
            return;
        }

        moveCounterText.text =
            "SETUP\n\n" +
            rm.attackingTeam +
            ": " +
            rm.attackingMovesRemaining +
            "\n" +
            rm.defendingTeam +
            ": " +
            rm.defendingMovesRemaining;
    }

    public void ShowRestartBanner(string message)
    {
        if (restartPanel != null)
        {
            restartPanel.SetActive(true);
        }

        if (restartText != null)
        {
            restartText.text = message;
        }

        CancelInvoke();

        Invoke(
            nameof(HideRestartBanner),
            3f);
    }

    private void HideRestartBanner()
    {
        if (restartPanel != null)
        {
            restartPanel.SetActive(false);
        }
    }

    public void ShowResumeButton()
    {
        Debug.Log(
            "SHOW RESUME BUTTON CALLED");

        Debug.Log(
            "Button reference at ShowResumeButton = " +
            (resumeMatchButton == null
                ? "NULL"
                : resumeMatchButton.name));

        if (resumeMatchButton == null)
        {
            Debug.LogError(
                "Resume button is NULL");

            return;
        }

        resumeMatchButton.SetActive(true);

        Debug.Log(
            "Resume button activated");
    }

    public void HideResumeButton()
    {
        if (resumeMatchButton == null)
            return;

        resumeMatchButton.SetActive(false);

        Debug.Log(
            "Resume button hidden");
    }

    public void UpdateScoreboard(
        int redScore,
        int blueScore)
    {
        if (scoreboardText == null)
            return;

        scoreboardText.text =
            "RED " +
            redScore +
            " - " +
            blueScore +
            " BLUE";
    }
}