using TMPro;
using UnityEngine;

public class LobbySpawnPoint : MonoBehaviour
{
    [SerializeField] private int spawnIndex;
    [SerializeField] private Renderer meshRenderer;
    [SerializeField] private TMP_Text txtPlayerName;

    private void Update()
    {
        PlayerNetwork occupant = GetOccupant();

        UpdateColor(occupant);
        UpdatePlayerName(occupant);
    }

    private PlayerNetwork GetOccupant()
    {
        PlayerNetwork[] players = FindObjectsByType<PlayerNetwork>(FindObjectsInactive.Exclude);

        foreach (PlayerNetwork player in players)
        {
            if (player.SpawnIndex.Value == spawnIndex)
                return player;
        }

        return null;
    }

    private void UpdatePlayerName(PlayerNetwork occupant)
    {
        if (txtPlayerName == null)
            return;

        if (occupant == null)
        {
            txtPlayerName.text = "";
            return;
        }

        txtPlayerName.text = occupant.PlayerName.Value.ToString();
    }

    private void UpdateColor(PlayerNetwork occupant)
    {
        if (occupant == null)
        {
            SetColor(Color.gray);
            return;
        }

        if (occupant.PlayerReady.Value)
        {
            SetColor(Color.green);
            return;
        }

        SetColor(Color.white);
    }

    private void SetColor(Color color)
    {
        if (meshRenderer == null)
            return;

        meshRenderer.material.SetColor("_BaseColor", color);
        meshRenderer.material.color = color;
    }
}
/*
using TMPro;
using UnityEngine;

public class LobbySpawnPoint : MonoBehaviour
{
    [SerializeField] private int spawnIndex;
    [SerializeField] private Renderer meshRenderer;
    [SerializeField] private TMP_Text txtPlayerName;

    private void Update()
    {
        UpdateColor();
    }

    private void UpdateColor()
    {
        PlayerNetwork[] players = FindObjectsByType<PlayerNetwork>();

        PlayerNetwork occupant = null;

        foreach (PlayerNetwork player in players)
        {
            if (player.SpawnIndex.Value == spawnIndex)
            {
                occupant = player;
                break;
            }
        }

        if (occupant == null)
        {
            SetColor(Color.gray);
            return;
        }

        if (occupant.PlayerReady.Value)
        {
            SetColor(Color.green);
            return;
        }

        SetColor(Color.white);
    }

    private void SetColor(Color color)
    {
        if (meshRenderer == null)
            return;

        meshRenderer.material.SetColor("_BaseColor", color);
        meshRenderer.material.color = color;
    }
}
*/