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
        }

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