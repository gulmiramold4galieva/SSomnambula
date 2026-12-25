using UnityEngine;

// Чекпоинт: невидимая зона. Марк прошёл через неё — здесь он появится после смерти.
// Точка появления — позиция и поворот этого объекта (ставьте его на пол).
[RequireComponent(typeof(BoxCollider))]
public class Checkpoint : MonoBehaviour
{
    [Tooltip("Размер зоны: ширина (X), высота (Y), глубина (Z). Глубина большая, чтобы Марк не обошёл зону.")]
    [SerializeField] private Vector3 zoneSize = new Vector3(8f, 30f, 80f);

    public Vector3 SpawnPosition => transform.position;
    public Quaternion SpawnRotation => transform.rotation;

    private void Reset() => SetupZone();
    private void OnValidate() => SetupZone();
    private void Awake() => SetupZone();

    // Настраиваем коллайдер как триггер нужного размера (низ зоны — на уровне объекта).
    private void SetupZone()
    {
        var box = GetComponent<BoxCollider>();
        if (box == null)
            return;
        box.isTrigger = true;
        box.size = zoneSize;
        box.center = new Vector3(0f, zoneSize.y / 2f, 0f);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;
        var death = other.GetComponent<MarkDeath>();
        if (death != null)
            death.SetCheckpoint(this);
    }

    // В редакторе: зелёная зона и стрелка — куда будет смотреть Марк после появления.
    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.2f, 1f, 0.3f, 0.6f);
        Matrix4x4 old = Gizmos.matrix;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(new Vector3(0f, zoneSize.y / 2f, 0f), zoneSize);
        Gizmos.matrix = old;
        Gizmos.DrawLine(transform.position, transform.position + transform.forward * 6f);
        Gizmos.DrawSphere(transform.position, 0.8f);
    }
}
