using UnityEngine;

public class ClosestPlayerFinder : MonoBehaviour
{
    public static GameObject FindClosestPlayer(
        Vector3 targetPosition,
        string teamName)
    {
        TeamTagging[] players =
            FindObjectsByType<TeamTagging>();

        GameObject closestPlayer = null;

        float closestDistance =
            Mathf.Infinity;

        foreach (TeamTagging player in players)
        {
            if (player.team.ToString() != teamName)
                continue;

            // Only outfield players that can be dragged into
            // position. Skips the keepers and any stray
            // TeamTagging objects - picking one of those used
            // to leave the game stuck.
            if (player.GetComponent<PlayerTurnTracker>() == null)
                continue;

            if (player.GetComponent<GoalkeeperController>() != null)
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
        return SelectRestartTaker(
            restartPosition,
            teamName,
            new Vector3(0.6f, 0f, 0f));
    }

    // offset: where the taker stands, compared with the ball
    public static GameObject SelectRestartTaker(
        Vector3 restartPosition,
        string teamName,
        Vector3 offset)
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

        // Move player next to the ball (keeping the
        // player's own height) and stop them sliding
        Vector3 takerPosition =
            new Vector3(
                restartPosition.x + offset.x,
                player.transform.position.y,
                restartPosition.z + offset.z);

        player.transform.position =
            takerPosition;

        Rigidbody playerRb =
            player.GetComponent<Rigidbody>();

        if (playerRb != null)
        {
            playerRb.linearVelocity = Vector3.zero;
            playerRb.angularVelocity = Vector3.zero;
        }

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