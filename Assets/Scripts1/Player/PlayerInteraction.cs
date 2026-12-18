using UnityEngine;

namespace SOM.Player
{
    /// <summary>
    /// Ищет ближайший интерактивный объект (Interactable) в радиусе,
    /// подсвечивает его и выполняет взаимодействие по нажатию E.
    /// Единственный код, которому разрешено вызывать Interactable.Interact().
    /// </summary>
    public class PlayerInteraction : MonoBehaviour
    {
        [SerializeField] private float interactionRadius = 1.5f;
        [SerializeField] private LayerMask interactableMask;

        private Interactable current;

        private void Update()
        {
            current = FindInteractable();

            if (current != null) current.Highlight(true);

            if (Input.GetKeyDown(KeyCode.E) && current != null && current.CanInteract())
                current.Interact();   // Interact() сам ставит IsUsed и убирает подсветку
        }

        private Interactable FindInteractable()
        {
            Collider[] hits = Physics.OverlapSphere(transform.position, interactionRadius, interactableMask);

            Interactable best = null;
            float bestDist = float.MaxValue;
            foreach (var hit in hits)
            {
                var it = hit.GetComponentInParent<Interactable>();
                if (it == null) continue;
                float d = Vector3.Distance(transform.position, hit.transform.position);
                if (d < bestDist) { best = it; bestDist = d; }
            }
            return best;
        }
    }
}
