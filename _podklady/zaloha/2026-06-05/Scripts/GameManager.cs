using Unity.Collections;
using Unity.Netcode;

public class GameManager : NetworkBehaviour
{
    public static GameManager Instance;
    public bool IsPlaying => State.Value == GameState.Playing;
    public bool IsLobby => State.Value == GameState.Lobby;
    public bool IsPaused => State.Value == GameState.Paused;

    public NetworkVariable<FixedString32Bytes> PausedBy = new("", NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<GameState> State = new(GameState.Lobby, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);


    private void Awake()
    {
        Instance = this;
    }


    private void Start()
    {
        NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
    }


    public override void OnDestroy()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
        }

        base.OnDestroy();
    }


    private void OnClientDisconnected(ulong clientId)
    {
        if (!IsServer)
            return;

        //PlayerNetwork[] players = FindObjectsByType<PlayerNetwork>(FindObjectsSortMode.None);
        PlayerNetwork[] players = FindObjectsByType<PlayerNetwork>();

        foreach (PlayerNetwork player in players)
        {
            if (player.OwnerClientId != clientId)
                continue;

            if (PausedBy.Value == player.PlayerName.Value)
            {
                PausedBy.Value = "";
                State.Value = GameState.Playing;
            }

            break;
        }
    }


    public override void OnNetworkSpawn()
    {
        //Debug.Log($"GameManager spawned | Server={IsServer} Client={IsClient}");

        State.OnValueChanged += OnStateChanged;
    }


    public void SetLobby()
    {
        if (!IsServer)
            return;

        State.Value = GameState.Lobby;
    }


    public void SetPlaying()
    {
        if (!IsServer)
            return;

        State.Value = GameState.Playing;
    }


    private void OnStateChanged(GameState oldState, GameState newState)
    {
        //Debug.Log($"STATE CHANGED: {oldState} -> {newState}");
    }


    [ClientRpc]
    public void ReturnToLobbyClientRpc()
    {
        if (IsServer)
            return;

        NetworkManager.Singleton.Shutdown();
        UnityEngine.SceneManagement.SceneManager.LoadScene("sceneLobby");
    }

}
