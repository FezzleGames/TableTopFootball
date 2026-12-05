using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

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

    // Made in code from copies of the Resume button
    private GameObject skipButton;
    private GameObject playAgainButton;
    private GameObject skipReplayButton;

    private BallController ball;
    private bool fullTimeShown = false;

    private void Awake()
    {
        Instance = this;

        // Hidden here rather than in Start, so the first
        // kick-off banner isn't switched straight off again
        if (restartPanel != null)
        {
            restartPanel.SetActive(false);
        }

        if (resumeMatchButton != null)
        {
            resumeMatchButton.SetActive(false);
        }
    }

    private void Start()
    {
        ball = FindAnyObjectByType<BallController>();

        UpdateScoreboard(0, 0);

        CreateExtraButtons();
    }

    private void Update()
    {
        UpdateClock();
        UpdatePossession();
        UpdateMoveCounter();
        UpdateSkipButton();
        UpdateSkipReplayButton();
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
        if (possessionText == null)
            return;

        // Whose turn it is, e.g. "BLUE TO PLAY"
        if (TurnManager.Instance != null)
        {
            string status =
                TurnManager.Instance.StatusText;

            if (!string.IsNullOrEmpty(status))
            {
                possessionText.text = status;
            }

            return;
        }

        if (ball == null)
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

    // The Skip button only shows when a person is
    // choosing whether to make a defensive flick
    private void UpdateSkipButton()
    {
        if (skipButton == null)
            return;

        TurnManager turns = TurnManager.Instance;

        bool show =
            turns != null &&
            turns.phase == TurnManager.Phase.Defend &&
            !turns.IsComputer(turns.TeamToAct);

        if (skipButton.activeSelf != show)
        {
            skipButton.SetActive(show);
        }
    }

    // Shows while a goal replay is playing
    private void UpdateSkipReplayButton()
    {
        if (skipReplayButton == null)
            return;

        bool show =
            ReplayManager.Instance != null &&
            ReplayManager.Instance.IsPlaying;

        if (skipReplayButton.activeSelf != show)
        {
            skipReplayButton.SetActive(show);
        }
    }

    // Takes the banner straight off the screen (used so it
    // doesn't cover the replay)
    public void HideBanner()
    {
        if (fullTimeShown)
            return;

        CancelInvoke(nameof(HideRestartBanner));
        HideRestartBanner();
    }

    public void ShowRestartBanner(string message)
    {
        // The full-time result stays on screen
        if (fullTimeShown)
            return;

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

    public void ShowFullTime(
        int redScore,
        int blueScore)
    {
        // Shrink the text to fit the result line
        if (restartText != null)
        {
            restartText.fontSizeMax = restartText.fontSize;
            restartText.fontSizeMin = 24f;
            restartText.enableAutoSizing = true;
        }

        ShowRestartBanner(
            "FULL TIME   RED " +
            redScore +
            " - " +
            blueScore +
            " BLUE");

        // Keep it up rather than hiding after 3 seconds
        CancelInvoke(nameof(HideRestartBanner));

        fullTimeShown = true;

        HideResumeButton();

        if (playAgainButton != null)
        {
            playAgainButton.SetActive(true);
        }
    }

    public void ShowResumeButton()
    {
        if (resumeMatchButton == null)
        {
            Debug.LogError(
                "Resume button is not set on UIManager");

            return;
        }

        resumeMatchButton.SetActive(true);
    }

    public void HideResumeButton()
    {
        if (resumeMatchButton == null)
            return;

        resumeMatchButton.SetActive(false);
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

    // ---------------- Buttons made in code ----------------

    private void CreateExtraButtons()
    {
        if (resumeMatchButton == null)
            return;

        skipButton = CopyResumeButton(
            "SKIP (SPACE)",
            OnSkipClicked,
            new Vector2(0.5f, 0f),
            new Vector2(0f, 40f));

        playAgainButton = CopyResumeButton(
            "PLAY AGAIN",
            OnPlayAgainClicked,
            new Vector2(0.5f, 0.5f),
            new Vector2(0f, -110f));

        // Same spot as the Skip button - they never show together
        skipReplayButton = CopyResumeButton(
            "SKIP REPLAY",
            OnSkipReplayClicked,
            new Vector2(0.5f, 0f),
            new Vector2(0f, 40f));
    }

    private void OnSkipReplayClicked()
    {
        if (ReplayManager.Instance != null)
        {
            ReplayManager.Instance.Skip();
        }
    }

    // Copies the Resume button so the new buttons match its look,
    // then gives the copy its own label, action and position
    private GameObject CopyResumeButton(
        string label,
        UnityAction onClick,
        Vector2 anchor,
        Vector2 position)
    {
        GameObject copy = Instantiate(
            resumeMatchButton,
            resumeMatchButton.transform.parent);

        copy.name = label + " Button";

        Button button = copy.GetComponent<Button>();

        if (button != null)
        {
            // A fresh click event, so the copy doesn't
            // also try to resume the match
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(onClick);
        }

        TMP_Text text =
            copy.GetComponentInChildren<TMP_Text>(true);

        if (text != null)
        {
            text.text = label;
        }

        RectTransform rect =
            copy.GetComponent<RectTransform>();

        if (rect != null)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, anchor.y);
            rect.anchoredPosition = position;
        }

        copy.SetActive(false);

        return copy;
    }

    private void OnSkipClicked()
    {
        if (TurnManager.Instance != null)
        {
            TurnManager.Instance.SkipDefensiveFlick();
        }
    }

    private void OnPlayAgainClicked()
    {
        SceneManager.LoadScene(
            SceneManager.GetActiveScene().name);
    }
}
