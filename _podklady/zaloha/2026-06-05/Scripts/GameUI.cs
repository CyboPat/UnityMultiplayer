using TMPro;
using UnityEngine;

public class GameUI : MonoBehaviour
{
    public static GameUI Instance;

    [SerializeField] private TMP_Text txtPlayer;

    private void Awake()
    {
        //Debug.Log($"GameUI Awake: {gameObject.name}");
        //Debug.Log($"Scene: {gameObject.scene.name}");

        if (Instance != null)
        {
            // Debug.Log($"Destroy duplicate CanvasGame in scene {gameObject.scene.name}");
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // Debug.Log($"Keep CanvasGame from scene {gameObject.scene.name}");

        DontDestroyOnLoad(gameObject);
    }

    public void SetPlayerName(string name)
    {
        txtPlayer.text = name;
    }

}