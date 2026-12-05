using UnityEngine;

public class GoalZone : MonoBehaviour
{
    public bool blueGoal = true;

    public Transform ballStartPosition;

    private void OnTriggerEnter(
        Collider other)
    {
        if (!other.CompareTag("Ball"))
            return;

        // A foul came first, so the goal doesn't count - the
        // ball is brought back for the free kick instead
        if (TurnManager.Instance != null &&
            TurnManager.Instance.FoulPending)
        {
            return;
        }

        // Already celebrating (or replaying) a goal
        if (MatchManager.Instance != null &&
            MatchManager.Instance.GoalInProgress)
        {
            return;
        }

        Debug.Log("GOAL!");

        if (MatchManager.Instance != null)
        {
            if (blueGoal)
            {
                // Ball entered Blue goal
                // Red scores
                if (MatchManager.Instance.GoalForRed())
                {
                    UIManager.Instance?.ShowRestartBanner(
                        "GOAL FOR RED");
                }
            }
            else
            {
                // Ball entered Red goal
                // Blue scores
                if (MatchManager.Instance.GoalForBlue())
                {
                    UIManager.Instance?.ShowRestartBanner(
                        "GOAL FOR BLUE");
                }
            }

            // MatchManager now runs the celebration, replay and
            // kick-off (which puts the ball back), so leave the
            // ball rolling into the goal
            return;
        }

        // No MatchManager: just put the ball back
        Rigidbody ballRb =
            other.GetComponent<Rigidbody>();

        if (ballRb != null)
        {
            ballRb.linearVelocity =
                Vector3.zero;

            ballRb.angularVelocity =
                Vector3.zero;
        }

        other.transform.position =
            ballStartPosition.position;
    }
}