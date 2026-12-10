using TMPro;
using UnityEngine;

// Marcador de ameixas da praia, en kg
public class PlayerStatsDisplay : MonoBehaviour
{
    public GameManager game;
    public TMP_Text statsText;

    void Update()
    {
        if (game == null || statsText == null)
        {
            return;
        }

        statsText.text = GameManager.FormatKg(game.CollectedKg);
    }
}
