using UnityEngine;

public class BallController : MonoBehaviour
{
    public string possessionTeam = "None";
    public string lastTouchTeam = "None";

    [Header("Three Touch Rule")]
    public int maxConsecutiveTouches = 3;

    // The player on a run of touches in a row, and how many.
    // Visible in the Inspector so you can watch it in play.
    public PlayerTurnTracker touchStreakPlayer;
    public int touchStreakCount = 0;

    private void OnCollisionEnter(Collision collision)
    {
        TeamTagging teamTag =
            collision.gameObject.GetComponent<TeamTagging>();

        if (teamTag != null)
        {
            possessionTeam =
                teamTag.team.ToString();

            lastTouchTeam =
                teamTag.team.ToString();

            Debug.Log(
                "POSSESSION = " +
                possessionTeam
            );
        }

        PlayerTurnTracker tracker =
            collision.gameObject.GetComponent<PlayerTurnTracker>();

        bool flickTouch = false;

        if (tracker != null)
        {
            // The player who was just flicked, reaching the
            // ball for the first time on this flick
            flickTouch =
                tracker.flickInProgress &&
                !tracker.hitBallThisTurn;

            tracker.BallHit();
        }

        if (flickTouch)
        {
            RegisterFlickTouch(tracker);

            // Lets the turn system spot a foul right here, so the
            // ball can be brought back to this spot for the free kick
            if (TurnManager.Instance != null)
            {
                TurnManager.Instance.OnFlickTouchedBall(
                    tracker,
                    transform.position);
            }
        }
        else if ((tracker != null || teamTag != null) &&
                 tracker != touchStreakPlayer)
        {
            // The ball hit a different player, so the
            // run of touches is broken
            ResetTouchStreak();
        }
    }

    void RegisterFlickTouch(
        PlayerTurnTracker player)
    {
        if (player == touchStreakPlayer)
        {
            touchStreakCount++;
        }
        else
        {
            touchStreakPlayer = player;
            touchStreakCount = 1;
        }

        Debug.Log(
            player.name +
            " TOUCH COUNT = " +
            touchStreakCount
        );

        if (touchStreakCount > maxConsecutiveTouches)
        {
            // One touch too many. The ball is handed over a
            // second later, once this flick has finished (see
            // PlayerFlick.CheckMissedBall) - doing it now would
            // just be undone by the next bump from this player.
            player.touchFoulThisTurn = true;

            Debug.Log(
                player.name +
                " TOUCHED IT TOO MANY TIMES IN A ROW"
            );

            ResetTouchStreak();
        }
    }

    public void ResetTouchStreak()
    {
        touchStreakPlayer = null;
        touchStreakCount = 0;
    }
}
