using UnityEngine;

public class ClosestPlayerFinder : MonoBehaviour
{
    public static GameObject FindClosestPlayer(
        Vector3 targetPosition,
        string teamName)
    {
        TeamTagging[] players =
            FindObjectsByType<TeamTagging>(
                FindObjectsSortMode.None);

        GameObject closestPlayer = null;

        float closestDistance =
            Mathf.Infinity;

        foreach (TeamTagging player in players)
        {
            if (player.team.ToString() != teamName)
                continue;

            float distance =
                Vector3.Distance(
                    player.transform.position,
                    targetPosition);

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestPlayer = player.gameObject;
            }
        }

        return closestPlayer;
    }

    public static GameObject SelectRestartTaker(
        Vector3 restartPosition,
        string teamName)
    {
        GameObject player =
            FindClosestPlayer(
                restartPosition,
                teamName);

        if (player == null)
        {
            Debug.LogError(
                "No " +
                teamName +
                " player found!"
            );

            return null;
        }

        Debug.Log(
            "Restart taker = " +
            player.name
        );

        // Move player next to the ball
        Vector3 takerPosition =
            restartPosition +
            new Vector3(
                0.6f,
                0f,
                0f);

        player.transform.position =
            takerPosition;

        Debug.Log(
            player.name +
            " moved to restart position"
        );

        PlayerTurnTracker tracker =
            player.GetComponent<PlayerTurnTracker>();

        if (tracker != null)
        {
            tracker.EnableRestartPositioning();

            Debug.Log(
                player.name +
                " restart positioning enabled"
            );
        }
        else
        {
            Debug.LogError(
                player.name +
                " has no PlayerTurnTracker!"
            );
        }

        return player;
    }

    public static void MoveClosestPlayerToBall(
        Vector3 ballPosition,
        string teamName,
        float offsetX = 0.6f)
    {
        GameObject player =
            FindClosestPlayer(
                ballPosition,
                teamName);

        if (player == null)
            return;

        Vector3 newPosition =
            ballPosition +
            new Vector3(
                offsetX,
                0f,
                0f);

        player.transform.position =
            newPosition;

        Debug.Log(
            "Closest " +
            teamName +
            " player moved to restart position"
        );
    }
}