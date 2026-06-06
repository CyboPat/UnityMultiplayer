using Unity.Netcode;
using UnityEngine;

public class LobbySpawnPoint : MonoBehaviour
{
    [SerializeField] private int spawnIndex;
    [SerializeField] private Renderer meshRenderer;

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