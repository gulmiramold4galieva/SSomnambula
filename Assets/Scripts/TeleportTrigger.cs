using UnityEngine;

public class TeleportTrigger : MonoBehaviour
{
    public TeleportFade manager;
    public Transform target;

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            manager.TeleportTo(target);
        }
    }
}