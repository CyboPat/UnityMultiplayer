using UnityEngine;

public class PlayerBillboard : MonoBehaviour
{
    private Camera targetCamera;


    private void Update()
    {
        if (targetCamera == null)
        {
            FindTargetCamera();
        }

        if (targetCamera == null)
            return;

        Vector3 targetPos = targetCamera.transform.position;

        // pouze Y rotace, aby se popisek nepřeklápěl nahoru/dolů 
        targetPos.y = transform.position.y;

        transform.LookAt(targetPos);
        transform.Rotate(0f, 180f, 0f);
    }


    private void FindTargetCamera()
    {
        if (PlayerNetwork.LocalInstance == null)
            return;

        targetCamera =
            PlayerNetwork.LocalInstance.GetComponentInChildren<Camera>(true);
    }
}