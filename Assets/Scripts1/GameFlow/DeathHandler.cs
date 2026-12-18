using UnityEngine;

namespace SOM.GameFlow
{
    /// <summary>
    /// Чёрный экран при поимке. Слушает GameManager.OnPlayerCaught,
    /// показывает затемнение на время рестарта участка.
    /// </summary>
    public class DeathHandler : MonoBehaviour
    {
        [SerializeField] private CanvasGroup blackout;

        private void OnEnable()
        {
            GameManager.Instance.OnPlayerCaught += ShowBlackout;
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnPlayerCaught -= ShowBlackout;
        }

        private void ShowBlackout()
        {
            if (blackout != null) blackout.alpha = 1f;
        }
    }
}
