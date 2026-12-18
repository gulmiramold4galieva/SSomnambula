using UnityEngine;

namespace SOM.Interaction
{
    /// <summary>
    /// Абстрактный базовый класс всех объектов взаимодействия по нажатию E.
    /// Наследники: Anchor, Photocopier, ElevatorDoor, PaperStack.
    /// PlayerInteraction работает с любым наследником одинаково, не зная его типа.
    /// </summary>
    public abstract class Interactable : MonoBehaviour
    {
        [Header("Взаимодействие")]
        [SerializeField] private float interactRadius = 1.5f;
        [SerializeField] private bool highlightable = true;

        /// <summary>Использован ли объект. Ставится в true при первом Interact().</summary>
        public bool IsUsed { get; protected set; }

        /// <summary>Радиус, в котором объект доступен для взаимодействия.</summary>
        public float InteractRadius => interactRadius;

        /// <summary>Включить/выключить подсветку объекта. Чисто визуально, можно вызывать каждый кадр.</summary>
        /// <param name="on">Включена ли подсветка.</param>
        public virtual void Highlight(bool on)
        {
            if (!highlightable) return;
            // Реализация подсветки: emissive-материал или Outline-компонент.
        }

        /// <summary>
        /// Можно ли взаимодействовать сейчас.
        /// Вызывается ТОЛЬКО PlayerInteraction перед Interact().
        /// Базовая логика: объект не должен быть уже использован.
        /// </summary>
        public virtual bool CanInteract() => !IsUsed;

        /// <summary>
        /// Выполняет взаимодействие. Вызывается только PlayerInteraction
        /// после успешной проверки CanInteract().
        /// </summary>
        public abstract void Interact();
    }
}
