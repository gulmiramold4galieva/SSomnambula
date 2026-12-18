using UnityEngine;

namespace SOM.Interaction
{
    /// <summary>Пачка бумаг: предмет-условие для запуска ксерокса.</summary>
    public class PaperStack : Interactable
    {
        /// <summary>Подбор бумаг: помечает флаг в GameManager и исчезает со сцены.</summary>
        public override void Interact()
        {
            if (IsUsed) return;
            IsUsed = true;
            GameManager.Instance.HasPaperStack = true;
            gameObject.SetActive(false);
        }
    }
}
