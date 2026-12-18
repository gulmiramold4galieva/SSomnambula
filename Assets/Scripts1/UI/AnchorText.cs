using System;
using UnityEngine;
using TMPro;

namespace SOM.UI
{
    /// <summary>
    /// Singleton-окно текста якоря: вспышка → текст воспоминания → ожидание закрытия.
    /// На время показа блокирует ввод игрока (SetInputEnabled(false)),
    /// после закрытия — возвращает его. Инстанс один на сцену: AnchorText.Instance.
    /// </summary>
    public class AnchorText : MonoBehaviour
    {
        public static AnchorText Instance { get; private set; }

        [SerializeField] private TMP_Text label;
        [SerializeField] private GameObject panel;

        private Action onClosed;

        private void Awake()
        {
            Instance = this;
            panel.SetActive(false);
        }

        /// <summary>
        /// Показать текст воспоминания. Блокирует ввод игрока до закрытия.
        /// </summary>
        /// <param name="text">Текст воспоминания якоря.</param>
        /// <param name="onClosed">Колбэк после закрытия окна (регистрация якоря).</param>
        public void Show(string text, Action onClosed)
        {
            label.text = text;
            this.onClosed = onClosed;
            panel.SetActive(true);

            FindObjectOfType<Player.PlayerController>().SetInputEnabled(false);
        }

        private void Update()
        {
            if (!panel.activeSelf) return;

            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape))
                Close();
        }

        private void Close()
        {
            panel.SetActive(false);
            FindObjectOfType<Player.PlayerController>().SetInputEnabled(true);
            onClosed?.Invoke();
            onClosed = null;
        }
    }
}
