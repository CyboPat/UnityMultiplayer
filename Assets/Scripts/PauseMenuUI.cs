using UnityEngine;

public class PauseMenuUI : MonoBehaviour
{
    public void ResumeGame()
    {
        if (PlayerNetwork.LocalInstance == null)
            return;

        PlayerNetwork.LocalInstance.ResumeGame();
    }

    public void Disconnect()
    {

        if (NetworkManagerUI.Instance == null)
            return;

        NetworkManagerUI.Instance.DisconnectToLobby();
    }
}