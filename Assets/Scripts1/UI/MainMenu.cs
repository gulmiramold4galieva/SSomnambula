using UnityEngine;

namespace SOM.UI
{
    /// <summary>Главное меню: «Играть» загружает сцену интро.</summary>
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] private string firstScene = "Intro";

        /// <summary>Кнопка «Играть».</summary>
        public void StartGame()
        {
            GameManager.Instance.LoadScene(firstScene);
        }

        /// <summary>Кнопка «Выход» (не работает в веб-сборке).</summary>
        public void QuitGame()
        {
            Application.Quit();
        }
    }
}
