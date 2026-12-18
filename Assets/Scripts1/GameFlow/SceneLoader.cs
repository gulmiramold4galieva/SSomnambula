using UnityEngine;

namespace SOM.GameFlow
{
    /// <summary>Загрузчик сцен для кнопок UI: меню, интро, рестарт из паузы.</summary>
    public class SceneLoader : MonoBehaviour
    {
        /// <summary>Загрузить сцену по имени (кнопка UI).</summary>
        /// <param name="sceneName">Имя сцены из Build Settings.</param>
        public void LoadByName(string sceneName)
        {
            GameManager.Instance.LoadScene(sceneName);
        }
    }
}
