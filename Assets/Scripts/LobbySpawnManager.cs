using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;


public class LobbySpawnManager : NetworkBehaviour
{
    public static LobbySpawnManager Instance;
    private readonly Dictionary<ulong, int> occupiedSpawns = new();

    [SerializeField] private Transform[] spawnPoints;
    public int SpawnCount => spawnPoints.Length;

    public NetworkVariable<int> Countdown = new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    private Coroutine countdownCoroutine;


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

    /*
    public override void OnDestroy()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
        }
    }
    */

    public override void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }

        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
        }

        base.OnDestroy();
    }


    private void OnCountdownChanged(int oldValue, int newValue)
    {
        if (NetworkManagerUI.Instance == null)
            return;

        NetworkManagerUI.Instance.SetLobbyInfo(
            newValue > 0
                ? newValue.ToString()
                : "PRESS \"F\" TO READY"
        );
    }

    /*
    public override void OnNetworkSpawn()
    {
        Countdown.OnValueChanged += OnCountdownChanged;

        OnCountdownChanged(0, Countdown.Value);
    }
    */

    public override void OnNetworkSpawn()
    {
        Countdown.OnValueChanged += OnCountdownChanged;

        if (IsServer && NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
        }

        if (IsServer)
        {
            Countdown.Value = 0;
            countdownCoroutine = null;
        }

        OnCountdownChanged(0, Countdown.Value);
    }

    /*
    public override void OnNetworkDespawn()
    {
        Countdown.OnValueChanged -= OnCountdownChanged;
    }
    */

    public override void OnNetworkDespawn()
    {
        Countdown.OnValueChanged -= OnCountdownChanged;

        if (IsServer && NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
        }

        if (IsServer)
        {
            if (countdownCoroutine != null)
            {
                StopCoroutine(countdownCoroutine);
                countdownCoroutine = null;
            }

            occupiedSpawns.Clear();
        }
    }


    public void StartGameCountdown()
    {
        if (!IsServer)
            return;

        if (countdownCoroutine != null)
            return;

        countdownCoroutine = StartCoroutine(GameCountdownCoroutine());
    }


    private IEnumerator GameCountdownCoroutine()
    {
        for (int i = 5; i > 0; i--)
        {
            Countdown.Value = i;
            yield return new WaitForSeconds(1f);
        }

        Countdown.Value = 0;

        HideLobbyUIClientRpc();

        GameManager.Instance.SetPlaying();

        Debug.Log("LOAD LEVEL01");
        NetworkManager.Singleton.SceneManager.LoadScene("sceneLevel01", LoadSceneMode.Single);
        countdownCoroutine = null;
    }


    public void StopGameCountdown()
    {
        if (countdownCoroutine == null)
            return;

        StopCoroutine(countdownCoroutine);

        countdownCoroutine = null;
        Countdown.Value = 0;
    }


    /*
    private void OnClientDisconnected(ulong clientId)
    {
        FreeSpawn(clientId);

        if (!AreAllPlayersReady())
        {
            //StopGameCountdown();
        }
    }
    */

    private void OnClientDisconnected(ulong clientId)
    {
        if (!IsServer)
            return;

        FreeSpawn(clientId);

        if (!AreAllPlayersReady())
        {
            StopGameCountdown();
        }
    }

    /*
    public bool TryAssignSpawn(ulong clientId, out int spawnIndex)
    {
        for (int i = 0; i < spawnPoints.Length; i++)
        {
            if (!occupiedSpawns.ContainsValue(i))
            {
                occupiedSpawns[clientId] = i;
                spawnIndex = i;

                // Debug.Log($"Client {clientId} -> Spawn {i}");

                return true;
            }
        }

        spawnIndex = -1;
        return false;
    }
    */

    public bool TryAssignSpawn(ulong clientId, out int spawnIndex)
    {
        if (occupiedSpawns.TryGetValue(clientId, out spawnIndex))
        {
            return true;
        }

        for (int i = 0; i < spawnPoints.Length; i++)
        {
            if (!occupiedSpawns.ContainsValue(i))
            {
                occupiedSpawns[clientId] = i;
                spawnIndex = i;
                return true;
            }
        }

        spawnIndex = -1;
        return false;
    }


    public void FreeSpawn(ulong clientId)
    {
        if (occupiedSpawns.TryGetValue(clientId, out int spawnIndex))
        {
            //Debug.Log($"Free Spawn {spawnIndex} from Client {clientId}");
            occupiedSpawns.Remove(clientId);
        }
    }


    public int GetSpawnIndex(ulong clientId)
    {
        return occupiedSpawns.TryGetValue(clientId, out int index)
            ? index
            : -1;
    }


    public Vector3 GetSpawnPosition(int index)
    {
        return spawnPoints[index].position;
    }


    public Quaternion GetSpawnRotation(int index)
    {
        return spawnPoints[index].rotation;
    }


    public bool AreAllPlayersReady()
    {
        PlayerNetwork[] players = FindObjectsByType<PlayerNetwork>();

        if (players.Length < 2)
            return false;

        foreach (PlayerNetwork player in players)
        {
            if (!player.PlayerReady.Value)
            {
                return false;
            }
        }

        return true;
    }


    [ClientRpc]
    private void HideLobbyUIClientRpc()
    {
        if (NetworkManagerUI.Instance != null)
        {
            NetworkManagerUI.Instance.HideLobbyUI();
        }
    }

}