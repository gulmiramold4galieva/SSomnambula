using System;
using System.Collections;
using UnityEngine;

// Смерть и возрождение Марка: пойман → чёрный экран → появление на последнем чекпоинте.
// Монстр вызывает Kill(). Пока ни одного чекпоинта не было — Марк появляется там, где начал игру.
[RequireComponent(typeof(CharacterController))]
public class MarkDeath : MonoBehaviour
{
    [Header("Чёрный экран (секунды)")]
    [SerializeField, Min(0f)] private float fadeOutTime = 0.6f;
    [SerializeField, Min(0f)] private float blackHoldTime = 1f;
    [SerializeField, Min(0f)] private float fadeInTime = 0.8f;

    // Монстры подписываются на Respawned, чтобы вернуться на свои маршруты.
    public static event Action Died;
    public static event Action Respawned;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Died = null;
        Respawned = null;
    }

    public bool IsDead { get; private set; }

    private CharacterController controller;
    private MarkMovement movement;
    private MarkClimb climb;
    private Checkpoint currentCheckpoint;
    private Vector3 spawnPosition;
    private Quaternion spawnRotation;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        movement = GetComponent<MarkMovement>();
        climb = GetComponent<MarkClimb>();
        spawnPosition = transform.position;
        spawnRotation = transform.rotation;
    }

    public void SetCheckpoint(Checkpoint checkpoint)
    {
        if (checkpoint == null || checkpoint == currentCheckpoint)
            return;
        currentCheckpoint = checkpoint;
        spawnPosition = checkpoint.SpawnPosition;
        spawnRotation = checkpoint.SpawnRotation;
        Debug.Log($"[MarkDeath] Чекпоинт: «{checkpoint.name}».", checkpoint);
    }

    public void Kill()
    {
        if (IsDead)
            return;
        StartCoroutine(DeathRoutine());
    }

    // Для проверки в Play Mode: правый клик по заголовку компонента в Inspector.
    [ContextMenu("Проверка: убить Марка")]
    private void DebugKill() => Kill();

    private IEnumerator DeathRoutine()
    {
        IsDead = true;
        if (climb != null)
            climb.CancelClimb();
        if (movement != null)
            movement.SetControlEnabled(false);
        Died?.Invoke();

        ScreenFader fader = ScreenFader.Instance;
        yield return fader.FadeOut(Color.black, fadeOutTime);
        yield return new WaitForSecondsRealtime(blackHoldTime * 0.5f);

        // Переносим Марка, пока экран чёрный.
        controller.enabled = false;
        transform.SetPositionAndRotation(spawnPosition, spawnRotation);
        controller.enabled = true;
        if (movement != null)
            movement.ResetMotion();

        // Камера сразу к Марку (метод камеры Гульмиры, её код не меняем).
        var cam = FindAnyObjectByType<CameraFollow2_5D>();
        if (cam != null && cam.target != null)
            cam.SnapToTarget();

        Respawned?.Invoke();

        yield return new WaitForSecondsRealtime(blackHoldTime * 0.5f);
        yield return fader.FadeIn(fadeInTime);

        if (movement != null)
            movement.SetControlEnabled(true);
        IsDead = false;
    }
}
