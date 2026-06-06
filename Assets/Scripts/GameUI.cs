using TMPro;
using UnityEngine;

public class GameUI : MonoBehaviour
{
    public static GameUI Instance;

    [SerializeField] private TMP_Text txtPlayer;
    [SerializeField] private TMP_Text txtTypeClient;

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
        if (txtPlayer == null)
        {
            Debug.LogWarning("GameUI: txtPlayer není přiřazený v Inspectoru.");
            return;
        }

        txtPlayer.text = name;
    }


    public void SetClientType(string text)
    {
        if (txtTypeClient == null)
        {
            Debug.LogWarning("GameUI: txtTypeClient není přiřazený v Inspectoru.");
            return;
        }

        txtTypeClient.text = text;
    }

}