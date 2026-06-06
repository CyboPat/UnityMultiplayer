using System.Collections;
using TMPro;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;


public class PlayerNetwork : NetworkBehaviour
{
    public static PlayerNetwork LocalInstance;

    [SerializeField] private TMP_Text nameLabel;
    private GameObject playerCamera;

    // promenne hrace
    public NetworkVariable<FixedString32Bytes> PlayerName = new(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<bool> PlayerReady = new(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkVariable<int> SpawnIndex = new(-1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    [SerializeField] private float startSpeed = 10f;
    [SerializeField] private float minSpeed = 4f;
    [SerializeField] private float maxSpeed = 28f;
    [SerializeField] private float acceleration = 10f;

    [SerializeField] private float yawSpeed = 45f;    // A / D směrovka
    [SerializeField] private float pitchSpeed = 35f; // šipka nahoru / dolů
    [SerializeField] private float rollSpeed = 75f;  // šipka vlevo / vpravo
    [SerializeField] private float bankTurnPower = 10f;
    [SerializeField] private float stallSpeed = 2f;
    [SerializeField] private float stallPitchDownSpeed = 8f;
    [SerializeField] private float stallFallSpeed = 0.5f;

    private float currentSpeed;


    private void Awake()
    {

        Camera cam = GetComponentInChildren<Camera>(true);

        if (cam != null)
        {
            playerCamera = cam.gameObject;

            playerCamera.SetActive(false);

            AudioListener audioListener = playerCamera.GetComponent<AudioListener>();

            if (audioListener != null)
            {
                audioListener.enabled = false;
            }
        }
        else
        {
            Debug.LogWarning("PlayerNetwork: kamera v potomcích hráče nebyla nalezena.");
        }
    }


    public override void OnNetworkSpawn()
    {

        PlayerName.OnValueChanged += OnPlayerNameChanged;
        SpawnIndex.OnValueChanged += OnSpawnIndexChanged;

        // Nastaví aktuální hodnotu při spawnu
        if (nameLabel != null)
        {
            nameLabel.text = PlayerName.Value.ToString();
        }

        if (IsOwner)
        {
            LocalInstance = this;

            // počáteční rychlost letadla
            currentSpeed = startSpeed;

            string name = PlayerPrefs.GetString("PlayerName", "Player").Trim();
            SendPlayerNameServerRpc(name);

            if (GameUI.Instance != null)
            {
                if (NetworkManager.Singleton.IsHost)
                {
                    GameUI.Instance.SetClientType("HOST");
                }
                else
                {
                    GameUI.Instance.SetClientType("CLIENT");
                }
            }
        }

        if (IsServer)
        {
            StartCoroutine(AssignSpawnCoroutine());
        }

        UpdateCameraState();
        //DebugAudioListeners("AFTER UpdateCameraState");

    }


    private IEnumerator AssignSpawnCoroutine()
    {
        yield return null;

        if (LobbySpawnManager.Instance == null)
        {
            Debug.LogError("LobbySpawnManager.Instance is NULL");
            yield break;
        }

        if (LobbySpawnManager.Instance.TryAssignSpawn(OwnerClientId, out int spawnIndex))
        {
            SpawnIndex.Value = spawnIndex;

            /*
            transform.position = LobbySpawnManager.Instance.GetSpawnPosition(spawnIndex);
            transform.rotation = LobbySpawnManager.Instance.GetSpawnRotation(spawnIndex);
            */

            Vector3 pos = LobbySpawnManager.Instance.GetSpawnPosition(spawnIndex);
            Quaternion rot = LobbySpawnManager.Instance.GetSpawnRotation(spawnIndex);

            // zvednutí
            pos.y += 1.15f;

            // otočení o 180°
            rot *= Quaternion.Euler(0f, 180f, 0f);

            transform.SetPositionAndRotation(pos, rot);

           //Debug.Log($"ASSIGN SPAWN Client {OwnerClientId} -> {spawnIndex}");
        }
        else
        {
            Debug.LogError($"NO FREE SPAWN for Client {OwnerClientId}");
        }
    }


    public override void OnNetworkDespawn()
    {
        PlayerName.OnValueChanged -= OnPlayerNameChanged;

        if (LocalInstance == this)
        {
            LocalInstance = null;
        }
        SpawnIndex.OnValueChanged -= OnSpawnIndexChanged;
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

        float throttle = 0f;
        float yaw = 0f;
        float pitch = 0f;
        float roll = 0f;

        // W / S = rychlost
        if (Keyboard.current.wKey.isPressed)
            throttle += 1f;

        if (Keyboard.current.sKey.isPressed)
            throttle -= 1f;

        currentSpeed += throttle * acceleration * Time.deltaTime;
        currentSpeed = Mathf.Clamp(currentSpeed, minSpeed, maxSpeed);

        // A / D = směrovka
        if (Keyboard.current.aKey.isPressed)
            yaw -= 1f;

        if (Keyboard.current.dKey.isPressed)
            yaw += 1f;

        // šipky nahoru / dolů = výškovka
        if (Keyboard.current.upArrowKey.isPressed)
            pitch += 1f;

        if (Keyboard.current.downArrowKey.isPressed)
            pitch -= 1f;

        // šipky vlevo / vpravo = náklon
        if (Keyboard.current.leftArrowKey.isPressed)
            roll += 1f;

        if (Keyboard.current.rightArrowKey.isPressed)
            roll -= 1f;

        // Arkádové zatáčení podle náklonu
        float bankAmount = -transform.right.y;
        float bankYaw = bankAmount * bankTurnPower;

        // Stall = ztráta rychlosti
        float stallAmount = 0f;

        if (currentSpeed < stallSpeed)
        {
            stallAmount = 1f - (currentSpeed / stallSpeed);
        }

        Quaternion rotationAmount = Quaternion.Euler(
            (pitch * pitchSpeed + stallAmount * stallPitchDownSpeed) * Time.deltaTime,
            (yaw * yawSpeed + bankYaw) * Time.deltaTime,
            roll * rollSpeed * Time.deltaTime
        );

        Vector3 moveAmount =
            transform.forward * currentSpeed * Time.deltaTime;

        // Když je rychlost moc malá, letadlo začne padat dolů
        if (stallAmount > 0f)
        {
            moveAmount +=
                Vector3.down * stallFallSpeed * stallAmount * Time.deltaTime;
        }

        FlyServerRpc(moveAmount, rotationAmount);
    }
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
    private void SendPlayerNameServerRpc(string name)
    {
        PlayerName.Value = name;
    }


    [ServerRpc]
    private void SetPauseServerRpc(bool paused)
    {
        if (paused)
        {
            GameManager.Instance.PausedByClientId.Value = OwnerClientId;
            GameManager.Instance.PausedByName.Value = PlayerName.Value;
            GameManager.Instance.State.Value = GameState.Paused;
        }
        else
        {
            if (GameManager.Instance.PausedByClientId.Value != OwnerClientId)
                return;

            GameManager.Instance.PausedByClientId.Value = ulong.MaxValue;
            GameManager.Instance.PausedByName.Value = "";
            GameManager.Instance.State.Value = GameState.Playing;
        }
    }


    private void OnSpawnIndexChanged(int oldValue, int newValue)
    {
        if (newValue < 0)
            return;

        if (!IsOwner)
            return;

        if (GameManager.Instance == null || !GameManager.Instance.IsLobby)
            return;

        if (LobbySpawnManager.Instance == null)
            return;

        transform.position = LobbySpawnManager.Instance.GetSpawnPosition(newValue);
        transform.rotation = LobbySpawnManager.Instance.GetSpawnRotation(newValue);
    }


    public void SetSceneSpawnPosition(Vector3 position, Quaternion rotation)
    {
        if (!IsServer)
            return;

        transform.SetPositionAndRotation(position, rotation);
    }


    public void UpdateCameraState()
    {
        if (playerCamera == null)
            return;

        bool enableCamera =
            IsOwner &&
            GameManager.Instance != null &&
            !GameManager.Instance.IsLobby;

        playerCamera.SetActive(enableCamera);

        AudioListener audioListener = playerCamera.GetComponent<AudioListener>();

        if (audioListener != null)
        {
            audioListener.enabled = enableCamera;
        }
    }


    [ServerRpc]
    private void FlyServerRpc(Vector3 moveAmount, Quaternion rotationAmount)
    {
        transform.rotation *= rotationAmount;
        transform.position += moveAmount;
    }

    /*
    private void DebugAudioListeners(string label)
    {
        AudioListener[] listeners = FindObjectsByType<AudioListener>(FindObjectsInactive.Include);

        int activeEnabledCount = 0;

        foreach (AudioListener listener in listeners)
        {
            if (listener.enabled && listener.gameObject.activeInHierarchy)
                activeEnabledCount++;
        }

        Debug.Log($"ACTIVE AUDIO LISTENERS {label}: {activeEnabledCount}");

        foreach (AudioListener listener in listeners)
        {
            Debug.Log(
                $"Listener on: {listener.gameObject.name} | " +
                $"activeSelf={listener.gameObject.activeSelf} | " +
                $"activeInHierarchy={listener.gameObject.activeInHierarchy} | " +
                $"enabled={listener.enabled}");
        }
    }
    */
}