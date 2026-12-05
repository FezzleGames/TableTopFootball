using UnityEngine;

public class RestartManager : MonoBehaviour
{
    public static RestartManager Instance;

    public enum RestartType
    {
        None,
        ThrowIn,
        Corner,
        GoalKick
    }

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

    [Header("Current Turn")]
    public string currentTurn = "";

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
        restartActive = true;

        currentRestart =
            RestartType.ThrowIn;

        attackingTeam =
            attackingTeamName;

        defendingTeam =
            attackingTeam == "Blue"
            ? "Red"
            : "Blue";

        attackingMovesRemaining = 1;
        defendingMovesRemaining = 1;

        currentTurn =
            attackingTeam;

        Debug.Log(
            "THROW-IN SETUP STARTED"
        );

        Debug.Log(
            attackingTeam +
            " ATTACKING MOVE"
        );
    }

    public void StartCorner(
        string attackingTeamName)
    {
        restartActive = true;

        currentRestart =
            RestartType.Corner;

        attackingTeam =
            attackingTeamName;

        defendingTeam =
            attackingTeam == "Blue"
            ? "Red"
            : "Blue";

        attackingMovesRemaining = 3;
        defendingMovesRemaining = 3;

        currentTurn =
            attackingTeam;

        Debug.Log(
            "CORNER SETUP STARTED"
        );

        Debug.Log(
            attackingTeam +
            " ATTACKING MOVES: " +
            attackingMovesRemaining
        );
    }

    public void StartGoalKick(
        string teamName)
    {
        restartActive = true;

        currentRestart =
            RestartType.GoalKick;

        attackingTeam =
            teamName;

        defendingTeam =
            teamName == "Blue"
            ? "Red"
            : "Blue";

        attackingMovesRemaining = 0;
        defendingMovesRemaining = 0;

        currentTurn =
            teamName;
    }

    public bool CanMovePlayer(
        string teamName)
    {
        if (!restartActive)
            return false;

        return currentTurn ==
               teamName;
    }

    public void CompleteMove()
    {
        if (!restartActive)
            return;

        if (currentTurn ==
            attackingTeam)
        {
            attackingMovesRemaining--;

            Debug.Log(
                attackingTeam +
                " MOVES REMAINING = " +
                attackingMovesRemaining
            );

            if (attackingMovesRemaining <= 0)
            {
                currentTurn =
                    defendingTeam;

                Debug.Log(
                    defendingTeam +
                    " DEFENSIVE MOVE"
                );
            }
        }
        else
        {
            defendingMovesRemaining--;

            Debug.Log(
                defendingTeam +
                " MOVES REMAINING = " +
                defendingMovesRemaining
            );

            if (defendingMovesRemaining <= 0)
            {
                Debug.Log(
                    "RESTART READY TO TAKE"
                );
            }
        }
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

        currentTurn = "";

        Debug.Log(
            "RESTART COMPLETE"
        );
    }
}
