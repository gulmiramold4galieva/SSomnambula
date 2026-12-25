using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Прогресс, который переживает смену сцен: последний чекпоинт и собранные якоря.
// Смерть → сцена GameOver (Лера) → «Попробовать снова» → игра загружается заново,
// и Марк появляется на последнем чекпоинте, собранные якоря остаются собранными.
// Если игру запускают обычным способом (меню «Играть», «Играть снова») — прогресс сбрасывается.
public static class GameProgress
{
    public const string GameSceneName = "SampleScene";
    public const string GameOverSceneName = "GameOver";
    public const string EndSceneName = "End";

    private static readonly HashSet<AnchorType> collected = new HashSet<AnchorType>();

    public static bool HasCheckpoint { get; private set; }
    public static Vector3 CheckpointPosition { get; private set; }
    public static Quaternion CheckpointRotation { get; private set; }

    // Текущая загрузка игровой сцены — это «Попробовать снова» (а не новая игра).
    public static bool IsRetryLoad { get; private set; }
    private static bool retryPending;

    public static int CollectedAnchorCount => collected.Count;
    public static bool IsAnchorCollected(AnchorType type) => collected.Contains(type);
    public static void MarkAnchorCollected(AnchorType type) => collected.Add(type);

    public static void SaveCheckpoint(Vector3 position, Quaternion rotation)
    {
        HasCheckpoint = true;
        CheckpointPosition = position;
        CheckpointRotation = rotation;
    }

    // Кнопка «Попробовать снова» на экране GameOver.
    public static void Retry()
    {
        retryPending = true;
        SceneManager.LoadScene(GameSceneName);
    }

    private static void ResetProgress()
    {
        collected.Clear();
        HasCheckpoint = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        ResetProgress();
        retryPending = false;
        IsRetryLoad = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Subscribe()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // Срабатывает после Awake, но до Start объектов сцены — в Start уже известно, что это за загрузка.
    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != GameSceneName)
            return;
        IsRetryLoad = retryPending;
        retryPending = false;
        if (!IsRetryLoad)
            ResetProgress();
    }
}
