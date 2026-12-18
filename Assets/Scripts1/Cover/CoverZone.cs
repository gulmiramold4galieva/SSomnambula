using UnityEngine;

namespace SOM.Cover
{
    /// <summary>
    /// Триггер-зона укрытия: коробка, стол, пространство под партой.
    /// MonsterVision опрашивает IsPlayerHidden, чтобы не «видеть» игрока сквозь укрытие.
    /// Опция crouchOnly — для укрытий типа «под партой»: работают только в приседе.
    /// </summary>
    public class CoverZone : MonoBehaviour
    {
        [Tooltip("Укрытие работает только когда игрок приседает (парты)")]
        [SerializeField] private bool crouchOnly;

        private bool playerInside;

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player")) playerInside = true;
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.CompareTag("Player")) playerInside = false;
        }

        /// <summary>
        /// Скрыт ли игрок в этой зоне прямо сейчас.
        /// Для crouchOnly-зон возвращает true только при приседе.
        /// </summary>
        public bool IsPlayerHidden(PlayerController player)
        {
            if (!playerInside) return false;
            if (crouchOnly && !player.IsCrouching) return false;
            return true;
        }
    }
}
