using UnityEngine;
using TMPro;

namespace SOM.UI
{
    /// <summary>Подсказка «[E] — взаимодействовать» над ближайшим объектом.</summary>
    public class InteractionHint : MonoBehaviour
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private float showHeight = 0.6f;

        private Transform target;

        private void Update()
        {
            if (target == null) { label.gameObject.SetActive(false); return; }

            Vector3 pos = target.position + Vector3.up * showHeight;
            transform.position = UnityEngine.Camera.main.WorldToScreenPoint(pos);
        }

        /// <summary>Показать/скрыть подсказку над объектом.</summary>
        /// <param name="obj">Объект взаимодействия или null, чтобы скрыть.</param>
        public void ShowFor(Transform obj, string text = "[E] — Взаимодействовать")
        {
            target = obj;
            label.text = text;
            label.gameObject.SetActive(obj != null);
        }
    }
}
