using System.Collections;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine.SceneManagement;

public class GameManager : NetworkBehaviour
{
    public static GameManager Instance;
    public bool IsPlaying => State.Value == GameState.Playing;
    public bool IsLobby => State.Value == GameState.Lobby;
    public bool IsPaused => State.Value == GameState.Paused;

    public NetworkVariable<FixedString32Bytes> PausedByName = new("", NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<ulong> PausedByClientId = new(ulong.MaxValue, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<GameState> State = new(GameState.Lobby, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);


    private void Awake()
    {
        Instance = this;
    }

    /*
    private void Start()
    {
        NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
    }
    */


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

        if (PausedByClientId.Value == clientId)
        {
            PausedByClientId.Value = ulong.MaxValue;
            PausedByName.Value = "";
            State.Value = GameState.Playing;
        }
    }

    /*
    public override void OnNetworkSpawn()
    {
        //Debug.Log($"GameManager spawned | Server={IsServer} Client={IsClient}");

        State.OnValueChanged += OnStateChanged;
    }
    */

    public override void OnNetworkSpawn()
    {
        State.OnValueChanged += OnStateChanged;

        if (IsServer &&
            NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
        }
    }


    public override void OnNetworkDespawn()
    {
        State.OnValueChanged -= OnStateChanged;

        if (IsServer &&
            NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
        }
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
        PlayerNetwork[] players = FindObjectsByType<PlayerNetwork>();

        foreach (PlayerNetwork player in players)
        {
            player.UpdateCameraState();
        }
    }

    /*
    [ClientRpc]
    public void ReturnToLobbyClientRpc()
    {
        if (IsServer)
            return;

        NetworkManager.Singleton.Shutdown();
        UnityEngine.SceneManagement.SceneManager.LoadScene("sceneLobby");
    }
    */

    [ClientRpc]
    public void ReturnToLobbyClientRpc()
    {
        if (IsServer)
            return;

        StartCoroutine(ReturnToLobbyCoroutine());
    }


    private IEnumerator ReturnToLobbyCoroutine()
    {
        if (NetworkManager.Singleton != null &&
            NetworkManager.Singleton.IsListening)
        {
            NetworkManager.Singleton.Shutdown();
        }

        yield return null;
        yield return null;

        SceneManager.LoadScene("sceneLobby");
    }

}
