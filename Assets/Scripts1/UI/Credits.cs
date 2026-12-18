using UnityEngine;
using UnityEngine.UI;

namespace SOM.UI
{
    /// <summary>Титры финальной сцены: прокрутка текста и кнопка «В меню».</summary>
    public class Credits : MonoBehaviour
    {
        [SerializeField] private RectTransform creditsText;
        [SerializeField] private float scrollSpeed = 30f;
        [SerializeField] private Button menuButton;

        private void Update()
        {
            if (creditsText != null)
                creditsText.anchoredPosition += Vector2.up * scrollSpeed * Time.deltaTime;
        }

        /// <summary>Кнопка «В меню» после титров.</summary>
        public void BackToMenu()
        {
            GameManager.Instance.LoadScene("MainMenu");
        }
    }
}
