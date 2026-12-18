using UnityEngine;

namespace SOM.Interaction
{
    /// <summary>
    /// Дверь лифта в конце офиса. Открывается, когда собран якорь офиса.
    /// Подписка на событие GameManager.OnAnchorCollected — без прямой ссылки
    /// на класс Anchor: пример того, как другая подсистема реагирует на прогресс.
    /// </summary>
    public class ElevatorDoor : Interactable
    {
        [SerializeField] private int anchorsRequired = 1;
        [SerializeField] private Animator doorAnimator;
        [SerializeField] private string openTrigger = "Open";
        [SerializeField] private bool opened;

        private void OnEnable()
        {
            GameManager.Instance.OnAnchorCollected += OnAnchorCollected;
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnAnchorCollected -= OnAnchorCollected;
        }

        /// <summary>Обработчик события: при достаточном числе якорей открывает дверь.</summary>
        /// <param name="collected">Текущее число собранных якорей.</param>
        private void OnAnchorCollected(int collected)
        {
            if (opened || collected < anchorsRequired) return;

            opened = true;
            if (doorAnimator != null) doorAnimator.SetTrigger(openTrigger);
        }

        /// <summary>Вход в лифт — переход на следующую сцену.</summary>
        public override void Interact()
        {
            if (IsUsed || !opened) return;
            IsUsed = true;
            GameManager.Instance.LoadScene("School");
        }
    }
}
