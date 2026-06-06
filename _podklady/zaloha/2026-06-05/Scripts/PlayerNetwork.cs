using TMPro;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerNetwork : NetworkBehaviour
{
    public static PlayerNetwork LocalInstance;

    [SerializeField] private TMP_Text nameLabel;
    [SerializeField] private GameObject pauseMenu;

    // promenne hrace
    public NetworkVariable<FixedString32Bytes> PlayerName = new(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<bool> PlayerReady = new(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<int> SpawnIndex = new(-1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    public override void OnNetworkSpawn()
    {
        PlayerName.OnValueChanged += OnPlayerNameChanged;

        // Nastaví aktuální hodnotu při spawnu
        if (nameLabel != null)
        {
            nameLabel.text = PlayerName.Value.ToString();
        }

        if (IsOwner)
        {
            LocalInstance = this;

            string name = PlayerPrefs.GetString("PlayerName", "Player");
            SendPlayerNameServerRpc(name);
        }

        if (IsServer)
        {
            SpawnIndex.Value = LobbySpawnManager.Instance.GetSpawnIndex(OwnerClientId);
        }

    }

    public override void OnNetworkDespawn()
    {
        PlayerName.OnValueChanged -= OnPlayerNameChanged;
    }

    private void OnPlayerNameChanged(FixedString32Bytes oldValue, FixedString32Bytes newValue)
    {
        if (nameLabel != null)
        {
            nameLabel.text = newValue.ToString();
        }

        if (IsOwner && GameUI.Instance != null)
        {
            GameUI.Instance.SetPlayerName(newValue.ToString());
        }
    }


    private void Update()
    {
        if (!IsOwner)
            return;

        // F = Ready pouze v lobby
        if (Keyboard.current.fKey.wasPressedThisFrame)
        {
            if (GameManager.Instance != null &&
                GameManager.Instance.IsLobby)
            {
                SetReadyServerRpc(!PlayerReady.Value);
            }
        }

        // Bez GameManageru dál nepokračujeme
        if (GameManager.Instance == null)
            return;

        // ESC = Pause pouze ve hře / pauze, nikdy v lobby
        if (Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (GameManager.Instance.IsPlaying || GameManager.Instance.IsPaused)
            {
                SetPauseServerRpc(!GameManager.Instance.IsPaused);
            }
        }

        // Pohyb jen během hry
        if (!GameManager.Instance.IsPlaying)
            return;

        Vector3 moveDir = Vector3.zero;

        if (Keyboard.current.wKey.isPressed)
            moveDir.z += 1f;

        if (Keyboard.current.sKey.isPressed)
            moveDir.z -= 1f;

        if (Keyboard.current.aKey.isPressed)
            moveDir.x -= 1f;

        if (Keyboard.current.dKey.isPressed)
            moveDir.x += 1f;

        if (moveDir == Vector3.zero)
            return;

        float moveSpeed = 3f;

        MoveServerRpc(moveSpeed * Time.deltaTime * moveDir.normalized);

    } // Update


    public void ResumeGame()
    {
        SetPauseServerRpc(false);
    }


    [ServerRpc]
    private void SetReadyServerRpc(bool ready)
    {
        PlayerReady.Value = ready;

        if (LobbySpawnManager.Instance.AreAllPlayersReady())
        {
            LobbySpawnManager.Instance.StartGameCountdown();
        }
        else
        {
            LobbySpawnManager.Instance.StopGameCountdown();
        }
        
    }


    [ServerRpc]
    private void MoveServerRpc(Vector3 moveAmount)
    {
        transform.position += moveAmount;
    }


    [ServerRpc]
    private void SendPlayerNameServerRpc(string name)
    {
        PlayerName.Value = name;
    }


    [ServerRpc]
    private void SetPauseServerRpc(bool paused)
    {
        if (paused)
        {
            GameManager.Instance.PausedBy.Value = PlayerName.Value;
            GameManager.Instance.State.Value = GameState.Paused;
        }
        else
        {
            // odpauznout může jen ten,
            // kdo hru pauznul

            if (GameManager.Instance.PausedBy.Value != PlayerName.Value)
                return;

            GameManager.Instance.PausedBy.Value = "";
            GameManager.Instance.State.Value = GameState.Playing;
        }
    }

}