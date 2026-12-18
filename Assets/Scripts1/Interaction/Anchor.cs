using UnityEngine;

namespace SOM.Interaction
{
    /// <summary>
    /// Якорь-воспоминание (фоторамка, чашка кофе, дневник).
    /// При взаимодействии: вспышка → текст воспоминания через AnchorText
    /// (ввод игрока блокируется) → регистрация в GameManager.RegisterAnchor()
    /// — строго ПОСЛЕ показа текста, чтобы лифт не открылся раньше времени.
    /// </summary>
    public class Anchor : Interactable
    {
        [Header("Якорь")]
        [SerializeField] private string memoryText = "Ты забыл о тех, кто тебя любит. Но еще не поздно";
        [SerializeField] private GameObject visualModel;

        /// <summary>
        /// Подбор якоря: показывает текст воспоминания и регистрирует прогресс.
        /// Повторный вызов невозможен: после первого показа IsUsed = true.
        /// </summary>
        public override void Interact()
        {
            if (IsUsed) return;
            IsUsed = true;

            if (visualModel != null) visualModel.SetActive(false);
            Highlight(false);

            // Порядок важен: сначала текст (блокирует ввод), потом регистрация.
            AnchorText.Instance.Show(memoryText, () =>
            {
                GameManager.Instance.RegisterAnchor();
            });
        }
    }
}
