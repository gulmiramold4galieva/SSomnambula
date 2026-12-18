using UnityEngine;

namespace SOM.Interaction
{
    /// <summary>
    /// Ксерокс: головоломка-отвлечение в офисе.
    /// Работает только если у игрока есть пачка бумаг (PaperStack).
    /// Запуск создаёт шум через NoiseHandler.Emit — Коллега уходит проверять,
    /// путь к якорю свободен. Кнопка остаётся активной (можно перезапускать).
    /// </summary>
    public class Photocopier : Interactable
    {
        [SerializeField] private float noiseDuration = 4f;
        [SerializeField] private AudioSource printSound;

        /// <summary>У ксерокса всегда есть CanInteract: бумаги расходуются, кнопка многоразовая.</summary>
        public override bool CanInteract() => GameManager.Instance.HasPaperStack;

        /// <summary>Запуск печати: тратит пачку бумаг и издаёт шум.</summary>
        public override void Interact()
        {
            GameManager.Instance.HasPaperStack = false;

            if (printSound != null) printSound.Play();
            NoiseHandler.Emit(transform.position);

            // Через noiseDuration шум прекращается — монстр вернётся к патрулю сам.
        }
    }
}
