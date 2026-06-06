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
        PlayerNetwork occupant = null;

        foreach (var player in Object.FindObjectsByType<PlayerNetwork>())
        {
            if (player.SpawnIndex.Value == spawnIndex)
            {
                occupant = player;
                break;
            }
        }

        if (occupant == null)
        {
            meshRenderer.material.color = Color.gray;
        }
        else if (occupant.PlayerReady.Value)
        {
            meshRenderer.material.color = Color.green;
        }
        else
        {
            meshRenderer.material.color = Color.white;
        }
    }
}