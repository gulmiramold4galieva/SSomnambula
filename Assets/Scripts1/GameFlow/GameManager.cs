using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SOM.GameFlow
{
    /// <summary>
    /// Центральный класс игрового потока (Singleton).
    /// Хранит прогресс (счётчик якорей 0–3), обрабатывает поимку игрока,
    /// перезапускает участок и переключает сцены.
    /// Доступ из любого скрипта: GameManager.Instance.
    /// Счётчик якорей выживает при перезагрузке сцены благодаря DontDestroyOnLoad.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Прогресс")]
        [SerializeField] private int totalAnchors = 3;

        private int anchorsCollected;
        private bool isGameOver;

        /// <summary>Единственный экземпляр менеджера.</summary>
        public static GameManager Instance => Instance ??= null; // см. Awake

        /// <summary>Сколько якорей подобрано (0–3).</summary>
        public int AnchorsCollected => anchorsCollected;

        /// <summary>Всего якорей в игре.</summary>
        public int TotalAnchors => totalAnchors;

        /// <summary>Собраны ли все якоря — условие финала.</summary>
        public bool HasAllAnchors => anchorsCollected >= totalAnchors;

        /// <summary>Идёт ли обработка поимки/рестарта. Защита от двойного запуска.</summary>
        public bool IsGameOver => isGameOver;

        /// <summary>Есть ли у игрока пачка бумаг (головоломка с ксероксом).</summary>
        public bool HasPaperStack { get; set; }

        /// <summary>Событие при подборе якоря; параметр — новое значение счётчика.</summary>
        public event Action<int> OnAnchorCollected;

        /// <summary>Событие при поимке игрока (экран поражения, звук).</summary>
        public event Action OnPlayerCaught;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        /// <summary>
        /// Регистрирует подбор якоря и рассылает событие OnAnchorCollected.
        /// Вызывается классом Anchor ПОСЛЕ показа текста воспоминания.
        /// Вызовы сверх лимита игнорируются — защита от двойного подбора;
        /// вызывающий код не обязан проверять счётчик сам.
        /// </summary>
        public void RegisterAnchor()
        {
            if (anchorsCollected >= totalAnchors) return;

            anchorsCollected++;
            OnAnchorCollected?.Invoke(anchorsCollected);

            if (HasAllAnchors)
                LoadScene("Finale");   // финальная сцена с титрами
        }

        /// <summary>
        /// Обрабатывает поимку игрока. Вызывается MonsterVision.OnTriggerEnter.
        /// Повторный вызов до конца рестарта игнорируется через IsGameOver —
        /// иначе два монстра в кадре запустят два рестарта.
        /// </summary>
        public void NotifyPlayerCaught()
        {
            if (isGameOver) return;
            isGameOver = true;

            OnPlayerCaught?.Invoke();
            Time.timeScale = 0f;           // игра замирает под чёрным экраном

            Invoke(nameof(RestartSection), 1.5f);
        }

        /// <summary>
        /// Перезагружает текущую сцену (рестарт участка).
        /// Вызывается менеджером сам после задержки; вручную вызывать не нужно.
        /// Локальный прогресс сцены (позиция монстра, двери) сбрасывается;
        /// счётчик якорей сохраняется — осознанное решение, перепроход
        /// участка не отнимает уже собранные якоря.
        /// </summary>
        public void RestartSection()
        {
            Time.timeScale = 1f;
            isGameOver = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        /// <summary>Загружает сцену по имени из Build Settings.</summary>
        /// <param name="sceneName">Имя сцены: "Intro", "StrangeRoom", "Office", "School", "Finale".</param>
        public void LoadScene(string sceneName)
        {
            Time.timeScale = 1f;
            isGameOver = false;
            SceneManager.LoadScene(sceneName);
        }
    }
}
