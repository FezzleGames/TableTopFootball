using UnityEngine;

public class PossessionUI : MonoBehaviour
{
    public BallController ballController;

    void OnGUI()
    {
        if (ballController == null)
            return;

        GUI.Label(
            new Rect(20, 20, 300, 50),
            "Possession: " + ballController.possessionTeam
        );
    }
}