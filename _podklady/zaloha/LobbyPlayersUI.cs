using System.Text;
using TMPro;
using UnityEngine;

public class LobbyPlayersUI : MonoBehaviour
{
    [SerializeField] private TMP_Text playersText;

    private void Update()
    {
        Refresh();
    }

    private void Refresh()
    {
        if (playersText == null)
            return;

        var players = Object.FindObjectsByType<PlayerNetwork>();
        //Debug.Log($"Players found: {players.Length}");

        StringBuilder sb = new();

        foreach (var player in players)
        {
            //Debug.Log($"Name: '{player.PlayerName.Value}'");
            string name = player.PlayerName.Value.ToString();

            if (!string.IsNullOrWhiteSpace(name))
            {
                string ready = player.PlayerReady.Value ? "READY" : "---";
                sb.AppendLine($"{ready} {player.PlayerName.Value}");
            }
        }

        //Debug.Log($"Final text:\n{sb}");
        playersText.text = sb.ToString();
    }
}