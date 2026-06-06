using System.Collections;
using System.Net;
using TMPro;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.InputSystem.HID;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR;

public class NetworkManagerUI : MonoBehaviour
{

    public static NetworkManagerUI Instance;

    [SerializeField] private TMP_Text txtPlayer;
    [SerializeField] private TMP_Text txtLobbyInfo;
    [SerializeField] private Button btnHost;
    [SerializeField] private TMP_InputField inpIP;
    [SerializeField] private TMP_InputField inpName;
    [SerializeField] private TMP_Text txtNetInfo;
    [SerializeField] private Button btnJoin;
    [SerializeField] private Button btnDisconnect;
    [SerializeField] private RawImage imgBG;
    [SerializeField] private GameObject gameManagerPrefab;
    //[SerializeField] private PauseUI pauseUI;

    private bool isConnecting;
    private bool disconnectByUser;

    private bool returningToLobby;


    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        // HOST
        btnHost.onClick.AddListener(() =>
        {
            ResetGameUI();

            if (NetworkManager.Singleton.IsListening)
            {
                txtNetInfo.text = "Server already running!";
                return;
            }

            UnityTransport transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            transport.SetConnectionData("0.0.0.0", 7777);
            PlayerPrefs.SetString("PlayerName", inpName.text.Trim());

            bool ok = NetworkManager.Singleton.StartHost();

            if (ok)
            {
                GameObject gm = Instantiate(gameManagerPrefab);
                gm.GetComponent<NetworkObject>().Spawn();
            }
            Debug.Log($"StartHost={ok}");

        });

        /*
        // JOIN
        btnJoin.onClick.AddListener(() =>
        {
            ResetGameUI();

            isConnecting = true;
            disconnectByUser = false;

            txtNetInfo.text = "Connecting to: " + inpIP.text + ":7777";
            HideAllUI();

            UnityTransport transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            transport.SetConnectionData(inpIP.text.Trim(), 7777);
            PlayerPrefs.SetString("PlayerName", inpName.text.Trim());
            bool ok = NetworkManager.Singleton.StartClient();
            Debug.Log($"StartClient={ok}");
        });
        */

        // JOIN
        btnJoin.onClick.AddListener(() =>
        {
            if (NetworkManager.Singleton.IsListening)
            {
                txtNetInfo.text = "NetworkManager still running";
                return;
            }

            ResetGameUI();

            isConnecting = true;
            disconnectByUser = false;

            txtNetInfo.text = "Connecting to: " + inpIP.text + ":7777";
            HideAllUI();

            UnityTransport transport =
                NetworkManager.Singleton.GetComponent<UnityTransport>();

            transport.SetConnectionData(inpIP.text.Trim(), 7777);

            PlayerPrefs.SetString(
                "PlayerName",
                inpName.text.Trim());

            bool ok = NetworkManager.Singleton.StartClient();

            Debug.Log(
                $"StartClient={ok}  IsListening={NetworkManager.Singleton.IsListening}");
        });


        // DISCONNECT
        btnDisconnect.onClick.AddListener(() =>
        {
            DisconnectToLobby();
        });
    }


    private void Start()
    {
        string ipAddress = GetLocalIPAddress();
        txtNetInfo.text = $"Host server or join to other [ IP: {ipAddress} ]";
        txtPlayer.text = "Version: " + Application.version;
        btnDisconnect.gameObject.SetActive(false);

        NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;

        NetworkManager.Singleton.OnTransportFailure += OnTransportFailure;
    }


    private void OnDestroy()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
            NetworkManager.Singleton.OnTransportFailure -= OnTransportFailure;
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }


    public void DisconnectToLobby()
    {
        if (returningToLobby)
            return;

        disconnectByUser = true;
        isConnecting = false;

        StartCoroutine(DisconnectToLobbyCoroutine());
    }


    private IEnumerator DisconnectToLobbyCoroutine()
    {
        returningToLobby = true;

        bool wasHost = NetworkManager.Singleton.IsHost;

        if (wasHost && GameManager.Instance != null)
        {
            GameManager.Instance.ReturnToLobbyClientRpc();
            yield return new WaitForSecondsRealtime(0.2f);
        }
       
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
        {
            Debug.Log("Shutdown START");
            NetworkManager.Singleton.Shutdown();

            yield return null;
            yield return null;

            Debug.Log($"Shutdown END  IsListening={NetworkManager.Singleton.IsListening}");
        }

        SceneManager.LoadScene("sceneLobby");

        yield return null;

        ResetGameUI();

        returningToLobby = false;
        disconnectByUser = false;
        isConnecting = false;

        txtNetInfo.text = "Host server or join to other...";
        txtPlayer.text = "Version: " + Application.version;

        ShowDisconnectedUI();
    }


    public static string GetLocalIPAddress()
    {
        string hostName = Dns.GetHostName();
        IPAddress[] addresses = Dns.GetHostAddresses(hostName);

        foreach (IPAddress ip in addresses)
        {
            // Hledá se pouze IPv4 adresa
            if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
            {
                return ip.ToString();
            }
        }
        return "IP not found";
    }


    public void SetLobbyInfo(string text)
    {
        txtLobbyInfo.text = text;
    }


    private void OnClientConnected(ulong clientId)
    {

        if (clientId == NetworkManager.Singleton.LocalClientId)
        {
            txtNetInfo.text = "Connected";
            txtPlayer.text = PlayerPrefs.GetString("PlayerName", "Player");
            ShowConnectedUI();
        }
    }


    private void OnClientDisconnected(ulong clientId)
    {

        if (!NetworkManager.Singleton.IsServer && clientId == NetworkManager.ServerClientId)
        {
            StartCoroutine(ClientLostServerCoroutine());
            return;
        }

        // Na hostovi ignoruj odpojení cizích klientů
        if (NetworkManager.Singleton.IsHost && clientId != NetworkManager.Singleton.LocalClientId)
        {
            return;
        }

        string disconnectReason = NetworkManager.Singleton.DisconnectReason;

        if (disconnectByUser)
        {
            txtNetInfo.text = "Disconnected";
            
        }
        else if (disconnectReason == "Server is full")
        {
            txtNetInfo.text = disconnectReason;
        }
        else if (isConnecting)
        {
            txtNetInfo.text = "Server not found!";
        }
        else
        {
            txtNetInfo.text = "Connection lost";
        }

        isConnecting = false;
        disconnectByUser = false;
        txtPlayer.text = "Version " + Application.version;

        ShowDisconnectedUI();
    }


    private void OnTransportFailure()
    {

        if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
        {
            NetworkManager.Singleton.Shutdown();
        }

        SceneManager.LoadScene("sceneLobby");
    }


    private void ShowConnectedUI()
    {
        imgBG.gameObject.SetActive(false);
        btnHost.gameObject.SetActive(false);
        inpName.gameObject.SetActive(false);
        inpIP.gameObject.SetActive(false);
        btnJoin.gameObject.SetActive(false);
        btnDisconnect.gameObject.SetActive(true);
    }

    /*
    public void ShowDisconnectedUI()
    {
        imgBG.gameObject.SetActive(true);
        btnHost.gameObject.SetActive(true);
        inpName.gameObject.SetActive(true);
        inpIP.gameObject.SetActive(true);
        btnJoin.gameObject.SetActive(true);
        btnDisconnect.gameObject.SetActive(false);
    }
    */
    public void ShowDisconnectedUI()
    {
        imgBG.gameObject.SetActive(true);

        txtLobbyInfo.gameObject.SetActive(true);
        txtPlayer.gameObject.SetActive(true);
        txtNetInfo.gameObject.SetActive(true);

        btnHost.gameObject.SetActive(true);
        inpName.gameObject.SetActive(true);
        inpIP.gameObject.SetActive(true);
        btnJoin.gameObject.SetActive(true);
        btnDisconnect.gameObject.SetActive(false);
    }


    private void HideAllUI()
    {
        btnHost.gameObject.SetActive(false);
        inpName.gameObject.SetActive(false);
        inpIP.gameObject.SetActive(false);
        btnJoin.gameObject.SetActive(false);
        btnDisconnect.gameObject.SetActive(false);
    }

    
    public void HideLobbyUI()
    {
        imgBG.gameObject.SetActive(false);
        txtLobbyInfo.gameObject.SetActive(false);
        txtPlayer.gameObject.SetActive(false);
        txtNetInfo.gameObject.SetActive(false);

        btnHost.gameObject.SetActive(false);
        btnJoin.gameObject.SetActive(false);
        btnDisconnect.gameObject.SetActive(false);

        inpIP.gameObject.SetActive(false);
        inpName.gameObject.SetActive(false);
    }
    

    private void ResetGameUI()
    {
        PauseUI[] pauseUIs = FindObjectsByType<PauseUI>();

        foreach (PauseUI ui in pauseUIs)
        {
            ui.ResetUI();
        }
    }


    private IEnumerator ClientLostServerCoroutine()
    {
        returningToLobby = true;

        if (NetworkManager.Singleton != null &&
            NetworkManager.Singleton.IsListening)
        {
            NetworkManager.Singleton.Shutdown();
        }

        yield return null;
        yield return null;

        SceneManager.LoadScene("sceneLobby");

        yield return null;

        ResetGameUI();

        isConnecting = false;
        disconnectByUser = false;

        txtNetInfo.text = "Server disconnected";
        txtPlayer.text = "Version: " + Application.version;
        txtLobbyInfo.text = "";

        ShowDisconnectedUI();

        returningToLobby = false;
    }
}
