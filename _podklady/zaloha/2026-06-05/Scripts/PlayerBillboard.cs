using UnityEngine;

public class PlayerBillboard : MonoBehaviour
{
    void Update()
    {
        if (Camera.main == null) return;

        Vector3 targetPos = Camera.main.transform.position;
        targetPos.y = transform.position.y; // pouze Y rotace

        transform.LookAt(targetPos);
        transform.Rotate(0f, 180f, 0f);
    }
}