using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneSpawnManager : MonoBehaviour
{
    public static SceneSpawnManager Instance;

    [SerializeField] private ScenesSpawnData scenesSpawnData;

    private readonly Dictionary<ulong, int> occupiedSceneSpawns = new();

    private void Awake()
    {
        Instance = this;
    }


    private void Start()
    {
        if (NetworkManager.Singleton == null ||
            NetworkManager.Singleton.SceneManager == null)
            return;

        if (!NetworkManager.Singleton.IsServer)
            return;

        NetworkManager.Singleton.SceneManager.OnSceneEvent += OnSceneEvent;
    }


    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }

        if (NetworkManager.Singleton != null &&
            NetworkManager.Singleton.SceneManager != null)
        {
            NetworkManager.Singleton.SceneManager.OnSceneEvent -= OnSceneEvent;
        }
    }


    private void OnSceneEvent(SceneEvent sceneEvent)
    {
        Debug.Log($"SCENE EVENT: {sceneEvent.SceneEventType} | {sceneEvent.SceneName}");

        if (NetworkManager.Singleton == null)
            return;

        if (!NetworkManager.Singleton.IsServer)
            return;

        if (sceneEvent.SceneEventType != SceneEventType.LoadEventCompleted)
            return;

        if (sceneEvent.SceneName == "sceneLobby")
            return;

        SpawnPlayers(sceneEvent.SceneName);
    }


    public void SpawnPlayersInCurrentScene()
    {
        if (NetworkManager.Singleton == null)
            return;

        if (!NetworkManager.Singleton.IsServer)
            return;

        string sceneName = SceneManager.GetActiveScene().name;

        SpawnPlayers(sceneName);
    }


    public void SpawnPlayers(string sceneName)
    {
        if (NetworkManager.Singleton == null)
            return;

        if (!NetworkManager.Singleton.IsServer)
            return;

        occupiedSceneSpawns.Clear();

        if (scenesSpawnData == null)
        {
            Debug.LogError("SceneSpawnManager: ScenesSpawnData není přiřazené v Inspectoru.");
            return;
        }

        SceneSpawnData sceneData = scenesSpawnData.GetScene(sceneName);

        if (sceneData == null)
        {
            Debug.LogWarning($"SceneSpawnManager: Pro scénu {sceneName} nejsou spawn data.");
            return;
        }

        if (sceneData.spawnPoints == null || sceneData.spawnPoints.Length == 0)
        {
            Debug.LogWarning($"SceneSpawnManager: Scéna {sceneName} nemá žádné spawnpointy.");
            return;
        }

        PlayerNetwork[] players = FindObjectsByType<PlayerNetwork>();

        if (players.Length > sceneData.spawnPoints.Length)
        {
            Debug.LogWarning("SceneSpawnManager: Je víc hráčů než spawnpointů.");
            return;
        }

        List<int> freeSpawns = new();

        for (int i = 0; i < sceneData.spawnPoints.Length; i++)
        {
            freeSpawns.Add(i);
        }

        foreach (PlayerNetwork player in players)
        {
            int randomListIndex = Random.Range(0, freeSpawns.Count);
            int spawnIndex = freeSpawns[randomListIndex];

            freeSpawns.RemoveAt(randomListIndex);

            occupiedSceneSpawns[player.OwnerClientId] = spawnIndex;

            Vector3 position = sceneData.spawnPoints[spawnIndex].position;
            Quaternion rotation = Quaternion.Euler(sceneData.spawnPoints[spawnIndex].rotationEuler);

            player.SetSceneSpawnPosition(position, rotation);

            Debug.Log($"SCENE SPAWN: Player {player.OwnerClientId} -> {sceneName} spawn {spawnIndex}");
        }
    }
}