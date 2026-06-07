using UnityEngine;

public class PlayerBillboard : MonoBehaviour
{
    private static Camera targetCamera;

    public static void SetTargetCamera(Camera camera)
    {
        targetCamera = camera;
    }

    private void LateUpdate()
    {
        if (targetCamera == null)
            return;

        transform.rotation = Quaternion.LookRotation(
            transform.position - targetCamera.transform.position,
            Vector3.up
        );
    }
}