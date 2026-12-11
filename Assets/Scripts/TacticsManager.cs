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

    // The chosen formation: yours against the computer, both
    // sides' in a two-player match
    [Header("Current Formation")]
    public FormationType currentFormation =
        FormationType.F442;

    // The computer picks its own formation (see ComputerTactics).
    // The menus set these up for each match.
    [Header("Computer's Own Formation")]
    [Tooltip("The computer's side lines up in Computer Formation; Current Formation is then only the other side's")]
    public bool computerPicksOwn = false;

    public TeamTagging.Team computerTeam =
        TeamTagging.Team.Red;

    public FormationType computerFormation =
        FormationType.F442;

    [Tooltip("How boldly the computer lines up before a ball is kicked: 0 is five at the back, 3 is three up front")]
    public float computerLean = 1.5f;

    // The formations from the most defensive to the most attacking
    public static readonly FormationType[] ByBoldness =
    {
        FormationType.F532,
        FormationType.F442,
        FormationType.F352,
        FormationType.F433
    };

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
        return NameOf(currentFormation);
    }

    public static string NameOf(FormationType formation)
    {
        switch (formation)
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

    // Each side lines up in its own formation: the chosen one,
    // or the computer's pick for the computer's side
    public void ApplyCurrentFormation()
    {
        FormationType blue =
            FormationOf(TeamTagging.Team.Blue);

        FormationType red =
            FormationOf(TeamTagging.Team.Red);

        ApplyFormation(
            PositionsFor(blue, true),
            PositionsFor(red, false),
            "BLUE " + NameOf(blue) +
            ", RED " + NameOf(red));
    }

    public FormationType FormationOf(TeamTagging.Team side)
    {
        return computerPicksOwn && side == computerTeam
            ? computerFormation
            : currentFormation;
    }

    Vector3[] PositionsFor(
        FormationType formation,
        bool blue)
    {
        switch (formation)
        {
            case FormationType.F433:
                return blue ? blue433 : red433;

            case FormationType.F352:
                return blue ? blue352 : red352;

            case FormationType.F532:
                return blue ? blue532 : red532;
        }

        return blue ? blue442 : red442;
    }

    // ---------------- The computer's own formation ----------------

    // Sets up the computer's side for a match and picks its formation
    // for the first kick-off. picksOwn false: it uses the chosen
    // formation too, as both sides do in a two-player match. Nobody
    // moves until the teams next line up.
    public void SetComputer(
        bool picksOwn,
        TeamTagging.Team team,
        float lean)
    {
        computerPicksOwn = picksOwn;
        computerTeam = team;
        computerLean = lean;

        PickComputerFormation(0, 0f);
    }

    // The computer thinks again at a kick-off, from the score (the
    // goals it's ahead, negative when behind) and how much of the
    // match has gone (0 to 1). Returns true if it changes formation.
    public bool PickComputerFormation(
        int goalsAhead,
        float played)
    {
        FormationType pick =
            ByBoldness[ComputerTactics.Boldness(
                computerLean,
                goalsAhead,
                played)];

        bool changed = pick != computerFormation;

        computerFormation = pick;

        return computerPicksOwn && changed;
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
            " FORMATIONS APPLIED");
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