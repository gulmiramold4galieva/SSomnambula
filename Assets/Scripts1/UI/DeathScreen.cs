using UnityEngine;

namespace SOM.UI
{
    /// <summary>Экран поражения: слушает OnPlayerCaught, показывает надпись.</summary>
    public class DeathScreen : MonoBehaviour
    {
        [SerializeField] private GameObject screen;

        private void OnEnable()
        {
            GameManager.Instance.OnPlayerCaught += Show;
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnPlayerCaught -= Show;
        }

        private void Show()
        {
            if (screen != null) screen.SetActive(true);
        }
    }
}
