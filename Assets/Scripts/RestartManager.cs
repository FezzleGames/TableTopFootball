using UnityEngine;

// Keeps track of the restart being set up (throw-in, corner, goal kick or
// free kick) and the set-up moves each team has left. Before a corner both
// teams may flick three players into position; before a throw-in, one
// each. The attackers make their moves first, then the defenders, then the
// restart is taken. TurnManager runs the turns; this just keeps count.
public class RestartManager : MonoBehaviour
{
    public static RestartManager Instance;

    public enum RestartType
    {
        None,
        ThrowIn,
        Corner,
        GoalKick,
        FreeKick
    }

    [Header("Set-up Moves")]
    public int cornerMoves = 3;
    public int throwInMoves = 1;

    [Tooltip("Set-up moves each before a free kick (none: the taker just takes it)")]
    public int freeKickMoves = 0;

    [Header("Restart State")]
    public bool restartActive = false;

    public RestartType currentRestart =
        RestartType.None;

    [Header("Teams")]
    public string attackingTeam = "";
    public string defendingTeam = "";

    [Header("Remaining Moves")]
    public int attackingMovesRemaining = 0;
    public int defendingMovesRemaining = 0;

    // How many set-up moves each team started with
    public int MovesEach { get; private set; }

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void StartThrowIn(
        string attackingTeamName)
    {
        Begin(
            RestartType.ThrowIn,
            attackingTeamName,
            throwInMoves);
    }

    public void StartCorner(
        string attackingTeamName)
    {
        Begin(
            RestartType.Corner,
            attackingTeamName,
            cornerMoves);
    }

    // No set-up moves for a goal kick
    public void StartGoalKick(
        string teamName)
    {
        Begin(
            RestartType.GoalKick,
            teamName,
            0);
    }

    // After a foul, from where it happened
    public void StartFreeKick(
        string teamName)
    {
        Begin(
            RestartType.FreeKick,
            teamName,
            freeKickMoves);
    }

    void Begin(
        RestartType type,
        string attackingTeamName,
        int moves)
    {
        restartActive = true;
        currentRestart = type;

        attackingTeam = attackingTeamName;

        defendingTeam =
            attackingTeam == "Blue"
            ? "Red"
            : "Blue";

        MovesEach = Mathf.Max(0, moves);
        attackingMovesRemaining = MovesEach;
        defendingMovesRemaining = MovesEach;

        Debug.Log(
            type.ToString().ToUpper() +
            " SETUP STARTED - " +
            MovesEach +
            " MOVES EACH");
    }

    public int MovesLeft(bool attacking)
    {
        return attacking
            ? attackingMovesRemaining
            : defendingMovesRemaining;
    }

    // One set-up move has been made
    public void UseMove(bool attacking)
    {
        if (attacking)
        {
            attackingMovesRemaining =
                Mathf.Max(0, attackingMovesRemaining - 1);
        }
        else
        {
            defendingMovesRemaining =
                Mathf.Max(0, defendingMovesRemaining - 1);
        }

        Debug.Log(
            (attacking ? attackingTeam : defendingTeam).ToUpper() +
            " SET-UP MOVES LEFT = " +
            MovesLeft(attacking));
    }

    // A team doesn't want any more set-up moves
    public void EndMoves(bool attacking)
    {
        if (attacking)
            attackingMovesRemaining = 0;
        else
            defendingMovesRemaining = 0;

        Debug.Log(
            (attacking ? attackingTeam : defendingTeam).ToUpper() +
            " DONE SETTING UP");
    }

    public bool ReadyToTakeRestart()
    {
        return
            attackingMovesRemaining <= 0 &&
            defendingMovesRemaining <= 0;
    }

    public void FinishRestart()
    {
        restartActive = false;

        currentRestart =
            RestartType.None;

        attackingTeam = "";
        defendingTeam = "";

        attackingMovesRemaining = 0;
        defendingMovesRemaining = 0;
        MovesEach = 0;

        Debug.Log(
            "RESTART COMPLETE"
        );
    }
}
