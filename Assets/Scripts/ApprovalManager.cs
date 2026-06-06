using Unity.Netcode;
using UnityEngine;

public class ApprovalManager : MonoBehaviour
{
    //private const int MAX_PLAYERS = 4;


    private void Start()
    {
        NetworkManager.Singleton.ConnectionApprovalCallback = ApprovalCheck;
    }

    private void ApprovalCheck(
    NetworkManager.ConnectionApprovalRequest request,
    NetworkManager.ConnectionApprovalResponse response)
    {
        Debug.Log($"Approval request from {request.ClientNetworkId}");

        if (!LobbySpawnManager.Instance.TryAssignSpawn(
                request.ClientNetworkId,
                out int spawnIndex))
        {
            response.Approved = false;
            response.Reason = "Server is full";
            return;
        }

        response.Approved = true;
        response.CreatePlayerObject = true;

        response.Position = LobbySpawnManager.Instance.GetSpawnPosition(spawnIndex) + Vector3.up * 0.5f;

        response.Rotation = LobbySpawnManager.Instance.GetSpawnRotation(spawnIndex);
    }

}