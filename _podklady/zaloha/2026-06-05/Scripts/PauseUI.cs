using TMPro;
using UnityEngine;

public class PauseUI : MonoBehaviour
{
    [SerializeField] private GameObject hud;
    [SerializeField] private GameObject menuPause;
    [SerializeField] private GameObject menuInfo;

    [SerializeField] private TMP_Text txtMenuInfo;

    private bool initialized;


    private void Awake()
    {
        ResetUI();
    }


    public void ResetUI()
    {
        initialized = false;

        if (hud != null)
            hud.SetActive(false);

        if (menuPause != null)
            menuPause.SetActive(false);

        if (menuInfo != null)
            menuInfo.SetActive(false);

        if (txtMenuInfo != null)
            txtMenuInfo.text = "";
    }


    private void Update()
    {
        if (initialized)
            return;

        if (GameManager.Instance == null)
            return;

        GameManager.Instance.State.OnValueChanged += OnGameStateChanged;

        OnGameStateChanged(
            GameManager.Instance.State.Value,
            GameManager.Instance.State.Value);

        initialized = true;
    }


    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.State.OnValueChanged -= OnGameStateChanged;
        }
    }

    private void OnGameStateChanged(GameState oldState, GameState newState)
    {
        //Debug.Log($"PauseUI: {oldState} -> {newState}");

        switch (newState)
        {
            case GameState.Lobby:
                hud.SetActive(false);
                menuPause.SetActive(false);
                menuInfo.SetActive(false);
                break;

            case GameState.Playing:
                hud.SetActive(true);
                menuPause.SetActive(false);
                menuInfo.SetActive(false);
                break;

            case GameState.Paused:

                Debug.Log(
                     $"LOCAL={PlayerNetwork.LocalInstance?.PlayerName.Value} | " +
                     $"PAUSEDBY={GameManager.Instance.PausedBy.Value}");

                if (PlayerNetwork.LocalInstance != null &&
                    GameManager.Instance.PausedBy.Value ==
                    PlayerNetwork.LocalInstance.PlayerName.Value)
                {
                    hud.SetActive(true);
                    menuPause.SetActive(true);
                    menuInfo.SetActive(false);
                }
                else
                {
                    hud.SetActive(true);
                    menuPause.SetActive(false);
                    menuInfo.SetActive(true);

                    txtMenuInfo.text = $"{GameManager.Instance.PausedBy.Value} paused the game";
                }

                break;
        }
    }

}