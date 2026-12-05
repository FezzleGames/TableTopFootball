using TMPro;
using UnityEngine;

public class TacticsManager : MonoBehaviour
{
    public static TacticsManager Instance;

    [Header("UI")]
    public TextMeshProUGUI currentFormationText;

    public enum FormationType
    {
        F442,
        F433,
        F352,
        F532
    }

    [Header("Current Formation")]
    public FormationType currentFormation =
        FormationType.F442;

    // =========================
    // 4-4-2
    // =========================

    private Vector3[] blue442 =
    {
        new Vector3(-12f, 0.145f, -6f),
        new Vector3(-12f, 0.145f, -2f),
        new Vector3(-12f, 0.145f,  2f),
        new Vector3(-12f, 0.145f,  6f),

        new Vector3(-4f, 0.145f, -7f),
        new Vector3(-4f, 0.145f, -2f),
        new Vector3(-4f, 0.145f,  2f),
        new Vector3(-4f, 0.145f,  7f),

        new Vector3( 6f, 0.145f, -2f),
        new Vector3( 6f, 0.145f,  2f)
    };

    private Vector3[] red442 =
    {
        new Vector3(12f, 0.145f, -6f),
        new Vector3(12f, 0.145f, -2f),
        new Vector3(12f, 0.145f,  2f),
        new Vector3(12f, 0.145f,  6f),

        new Vector3(4f, 0.145f, -7f),
        new Vector3(4f, 0.145f, -2f),
        new Vector3(4f, 0.145f,  2f),
        new Vector3(4f, 0.145f,  7f),

        new Vector3(-6f, 0.145f, -2f),
        new Vector3(-6f, 0.145f,  2f)
    };

    // =========================
    // 4-3-3
    // =========================

    private Vector3[] blue433 =
    {
        new Vector3(-12f, 0.145f, -6f),
        new Vector3(-12f, 0.145f, -2f),
        new Vector3(-12f, 0.145f,  2f),
        new Vector3(-12f, 0.145f,  6f),

        new Vector3(-2f, 0.145f, -4f),
        new Vector3(-2f, 0.145f,  0f),
        new Vector3(-2f, 0.145f,  4f),

        new Vector3(8f, 0.145f, -6f),
        new Vector3(10f, 0.145f, 0f),
        new Vector3(8f, 0.145f, 6f)
    };

    private Vector3[] red433 =
    {
        new Vector3(12f, 0.145f, -6f),
        new Vector3(12f, 0.145f, -2f),
        new Vector3(12f, 0.145f,  2f),
        new Vector3(12f, 0.145f,  6f),

        new Vector3(2f, 0.145f, -4f),
        new Vector3(2f, 0.145f,  0f),
        new Vector3(2f, 0.145f,  4f),

        new Vector3(-8f, 0.145f, -6f),
        new Vector3(-10f, 0.145f, 0f),
        new Vector3(-8f, 0.145f, 6f)
    };

    // =========================
    // 3-5-2
    // =========================

    private Vector3[] blue352 =
    {
        new Vector3(-12f, 0.145f, -5f),
        new Vector3(-12f, 0.145f,  0f),
        new Vector3(-12f, 0.145f,  5f),

        new Vector3(-4f, 0.145f, -8f),
        new Vector3(-4f, 0.145f, -4f),
        new Vector3(-4f, 0.145f,  0f),
        new Vector3(-4f, 0.145f,  4f),
        new Vector3(-4f, 0.145f,  8f),

        new Vector3( 6f, 0.145f, -2f),
        new Vector3( 6f, 0.145f,  2f)
    };

    private Vector3[] red352 =
    {
        new Vector3(12f, 0.145f, -5f),
        new Vector3(12f, 0.145f,  0f),
        new Vector3(12f, 0.145f,  5f),

        new Vector3(4f, 0.145f, -8f),
        new Vector3(4f, 0.145f, -4f),
        new Vector3(4f, 0.145f,  0f),
        new Vector3(4f, 0.145f,  4f),
        new Vector3(4f, 0.145f,  8f),

        new Vector3(-6f, 0.145f, -2f),
        new Vector3(-6f, 0.145f,  2f)
    };

    // =========================
    // 5-3-2
    // =========================

    private Vector3[] blue532 =
    {
        new Vector3(-12f, 0.145f, -8f),
        new Vector3(-12f, 0.145f, -4f),
        new Vector3(-12f, 0.145f,  0f),
        new Vector3(-12f, 0.145f,  4f),
        new Vector3(-12f, 0.145f,  8f),

        new Vector3(-2f, 0.145f, -4f),
        new Vector3(-2f, 0.145f,  0f),
        new Vector3(-2f, 0.145f,  4f),

        new Vector3( 6f, 0.145f, -2f),
        new Vector3( 6f, 0.145f,  2f)
    };

    private Vector3[] red532 =
    {
        new Vector3(12f, 0.145f, -8f),
        new Vector3(12f, 0.145f, -4f),
        new Vector3(12f, 0.145f,  0f),
        new Vector3(12f, 0.145f,  4f),
        new Vector3(12f, 0.145f,  8f),

        new Vector3(2f, 0.145f, -4f),
        new Vector3(2f, 0.145f,  0f),
        new Vector3(2f, 0.145f,  4f),

        new Vector3(-6f, 0.145f, -2f),
        new Vector3(-6f, 0.145f,  2f)
    };

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        UpdateFormationDisplay();
    }

    public void ChangeTo442()
    {
        currentFormation =
            FormationType.F442;

        UpdateFormationDisplay();
    }

    public void ChangeTo433()
    {
        currentFormation =
            FormationType.F433;

        UpdateFormationDisplay();
    }

    public void ChangeTo352()
    {
        currentFormation =
            FormationType.F352;

        UpdateFormationDisplay();
    }

    public void ChangeTo532()
    {
        currentFormation =
            FormationType.F532;

        UpdateFormationDisplay();
    }

    void UpdateFormationDisplay()
    {
        if (currentFormationText == null)
            return;

        currentFormationText.text =
            "Current: " +
            GetFormationName();
    }

    string GetFormationName()
    {
        switch (currentFormation)
        {
            case FormationType.F442:
                return "4-4-2";

            case FormationType.F433:
                return "4-3-3";

            case FormationType.F352:
                return "3-5-2";

            case FormationType.F532:
                return "5-3-2";
        }

        return "4-4-2";
    }

    public void ApplyCurrentFormation()
    {
        switch (currentFormation)
        {
            case FormationType.F442:
                ApplyFormation(
                    blue442,
                    red442,
                    "4-4-2");
                break;

            case FormationType.F433:
                ApplyFormation(
                    blue433,
                    red433,
                    "4-3-3");
                break;

            case FormationType.F352:
                ApplyFormation(
                    blue352,
                    red352,
                    "3-5-2");
                break;

            case FormationType.F532:
                ApplyFormation(
                    blue532,
                    red532,
                    "5-3-2");
                break;
        }
    }

    void ApplyFormation(
        Vector3[] bluePositions,
        Vector3[] redPositions,
        string formationName)
    {
        GameObject blueTeam =
            GameObject.Find("Blue Team");

        GameObject redTeam =
            GameObject.Find("Red Team");

        if (blueTeam == null ||
            redTeam == null)
        {
            Debug.LogWarning(
                "Could not find team objects");

            return;
        }

        for (int i = 1; i <= 10; i++)
        {
            Transform bluePlayer =
                blueTeam.transform.Find(
                    "Blue Player_" + i);

            if (bluePlayer != null)
            {
                PlacePlayer(
                    bluePlayer,
                    bluePositions[i - 1]);
            }

            Transform redPlayer =
                redTeam.transform.Find(
                    "Red Player_" + i);

            if (redPlayer != null)
            {
                PlacePlayer(
                    redPlayer,
                    redPositions[i - 1]);
            }
        }

        Debug.Log(
            formationName +
            " FORMATION APPLIED");
    }

    // Moves a player to their kick-off spot and stops them
    // sliding, so they don't keep moving after the reset
    void PlacePlayer(
        Transform player,
        Vector3 position)
    {
        player.position = position;

        Rigidbody playerRb =
            player.GetComponent<Rigidbody>();

        if (playerRb != null)
        {
            playerRb.linearVelocity = Vector3.zero;
            playerRb.angularVelocity = Vector3.zero;
        }
    }
}