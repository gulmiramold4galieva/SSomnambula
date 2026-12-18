using UnityEngine;

namespace SOM.Camera
{
    /// <summary>Камера 2.5D: следует за Марком по оси X с фиксированным смещением.</summary>
    public class CameraFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 1.5f, -8f);

        /// <summary>Позиционирование выполняется в LateUpdate, после движения игрока.</summary>
        private void LateUpdate()
        {
            if (target == null) return;
            Vector3 pos = target.position + offset;
            transform.position = new Vector3(pos.x, pos.y, offset.z);
        }
    }
}
