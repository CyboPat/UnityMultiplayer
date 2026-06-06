using UnityEngine;

[CreateAssetMenu(
    fileName = "ScenesSpawnData",
    menuName = "Game/Scenes Spawn Data"
)]
public class ScenesSpawnData : ScriptableObject
{
    public SceneSpawnData[] scenes;

    public SceneSpawnData GetScene(string sceneName)
    {
        foreach (SceneSpawnData scene in scenes)
        {
            if (scene.sceneName == sceneName)
                return scene;
        }

        return null;
    }
}

[System.Serializable]
public class SceneSpawnData
{
    public string sceneName;
    public SpawnPointData[] spawnPoints;
}

[System.Serializable]
public class SpawnPointData
{
    public Vector3 position;
    public Vector3 rotationEuler;
}