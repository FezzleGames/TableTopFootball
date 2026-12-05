using UnityEngine;

public class BallController : MonoBehaviour
{
    public string possessionTeam = "None";
    public string lastTouchTeam = "None";

    private void OnCollisionEnter(Collision collision)
    {
        PlayerTurnTracker tracker =
            collision.gameObject.GetComponent<PlayerTurnTracker>();

        if (tracker != null)
        {
            tracker.BallHit();
        }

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
    }
}