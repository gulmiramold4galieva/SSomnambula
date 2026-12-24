using UnityEngine;

public class TeleportInScene : MonoBehaviour
{
    public Transform teleportPoint; // куда телепортировать

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            other.transform.position = teleportPoint.position;
        }
    }
}