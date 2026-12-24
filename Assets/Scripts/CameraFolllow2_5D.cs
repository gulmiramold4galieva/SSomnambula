using UnityEngine;

public class CameraFollow2_5D : MonoBehaviour
{
    public Transform target;          // Марк
    public Vector3 offset = new Vector3(6f, 4f, -8f); // смещение камеры
    public float smoothSpeed = 3f;    // плавность
    public float lookAhead = 0.5f;    // отставание/опережение

    private Vector3 velocity = Vector3.zero;

    void LateUpdate()
    {
        if (target == null) return;

        // Смещение с учётом направления движения
        Vector3 desiredPosition = target.position + offset;

        // Плавное движение (SmoothDamp)
        transform.position = Vector3.SmoothDamp(
            transform.position,
            desiredPosition,
            ref velocity,
            1f / smoothSpeed
        );

        // Камера всегда смотрит на Марка (чуть выше его)
        transform.LookAt(target.position + Vector3.up * 10f);
    }
    public void SnapToTarget()
    {
        // если у вас есть offset — используйте его
        transform.position = target.position + offset;
        transform.rotation = Quaternion.LookRotation(target.position - transform.position);
    }
}





