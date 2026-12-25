using UnityEngine;

// Фонарик Марка: F — включить / выключить. Луч светит туда, куда смотрит Марк.
// Свет создаётся при запуске (дочерний объект «Flashlight» у Марка); общее освещение сцены не меняется.
public class MarkFlashlight : MonoBehaviour
{
    [SerializeField] private KeyCode toggleKey = KeyCode.F;
    [SerializeField] private bool startOn = false;

    [Header("Луч")]
    [Tooltip("Яркость. Марк большой (рост 18), поэтому значения большие.")]
    [SerializeField] private float intensity = 800f;
    [SerializeField] private float range = 90f;
    [SerializeField, Range(10f, 120f)] private float spotAngle = 55f;
    [SerializeField] private Color color = new Color(1f, 0.95f, 0.82f);
    [Tooltip("Откуда светит: высота (грудь) и вынос вперёд.")]
    [SerializeField] private Vector3 localOffset = new Vector3(0f, 12f, 2f);
    [Tooltip("Наклон луча вниз, градусы.")]
    [SerializeField] private float tiltDown = 12f;
    [Tooltip("Тени от фонарика (свет не проходит сквозь стены).")]
    [SerializeField] private bool shadows = true;

    private Light flashlight;
    private MarkMovement movement;

    public bool IsOn => flashlight != null && flashlight.enabled;

    private void Awake()
    {
        movement = GetComponent<MarkMovement>();

        var go = new GameObject("Flashlight");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = localOffset;
        go.transform.localRotation = Quaternion.Euler(tiltDown, 0f, 0f);

        flashlight = go.AddComponent<Light>();
        flashlight.type = LightType.Spot;
        flashlight.intensity = intensity;
        flashlight.range = range;
        flashlight.spotAngle = spotAngle;
        flashlight.innerSpotAngle = spotAngle * 0.6f;
        flashlight.color = color;
        flashlight.shadows = shadows ? LightShadows.Soft : LightShadows.None;
        flashlight.enabled = startOn;
    }

    private void Update()
    {
        // Пока управление заблокировано (текст якоря, смерть, финал) — не переключаем.
        if (movement != null && !movement.IsControlEnabled)
            return;
        if (Input.GetKeyDown(toggleKey))
            flashlight.enabled = !flashlight.enabled;
    }

    // Чтобы подбирать яркость прямо в Play Mode.
    private void OnValidate()
    {
        if (flashlight == null) return;
        flashlight.intensity = intensity;
        flashlight.range = range;
        flashlight.spotAngle = spotAngle;
        flashlight.innerSpotAngle = spotAngle * 0.6f;
        flashlight.color = color;
        flashlight.shadows = shadows ? LightShadows.Soft : LightShadows.None;
        flashlight.transform.localPosition = localOffset;
        flashlight.transform.localRotation = Quaternion.Euler(tiltDown, 0f, 0f);
    }
}
