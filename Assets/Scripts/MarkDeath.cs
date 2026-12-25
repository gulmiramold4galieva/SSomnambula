using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Смерть Марка: пойман → чёрный экран → экран «ВЫ УБИТЫ» (GameOver) → «Попробовать снова» → последний чекпоинт.
// Монстр вызывает Kill(). Пока ни одного чекпоинта не было — Марк появляется там, где начал игру.
[RequireComponent(typeof(CharacterController))]
public class MarkDeath : MonoBehaviour
{
    [Header("Чёрный экран (секунды)")]
    [SerializeField, Min(0f)] private float fadeOutTime = 0.6f;
    [SerializeField, Min(0f)] private float blackHoldTime = 1f;
    [SerializeField, Min(0f)] private float fadeInTime = 0.8f;

    [Tooltip("После смерти показывать экран «ВЫ УБИТЫ» (сцена GameOver). Выключить — Марк сразу появится на чекпоинте.")]
    [SerializeField] private bool useGameOverScreen = true;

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

    // «Попробовать снова»: игра загрузилась заново — ставим Марка на сохранённый чекпоинт.
    private void Start()
    {
        if (!GameProgress.IsRetryLoad || !GameProgress.HasCheckpoint)
            return;
        spawnPosition = GameProgress.CheckpointPosition;
        spawnRotation = GameProgress.CheckpointRotation;
        controller.enabled = false;
        transform.SetPositionAndRotation(spawnPosition, spawnRotation);
        controller.enabled = true;
        if (movement != null)
            movement.ResetMotion();
        StartCoroutine(SnapCameraNextFrame());
    }

    private IEnumerator SnapCameraNextFrame()
    {
        yield return null; // камера к этому моменту уже настроилась
        var cam = FindAnyObjectByType<CameraFollow2_5D>();
        if (cam != null && cam.target != null)
            cam.SnapToTarget();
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

        // Экран Леры «ВЫ УБИТЫ». «Попробовать снова» вернёт Марка на этот чекпоинт.
        if (useGameOverScreen && Application.CanStreamedLevelBeLoaded(GameProgress.GameOverSceneName))
        {
            GameProgress.SaveCheckpoint(spawnPosition, spawnRotation);
            SceneManager.LoadScene(GameProgress.GameOverSceneName);
            yield break;
        }

        // Запасной вариант (если сцены GameOver нет): появление на чекпоинте сразу.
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
