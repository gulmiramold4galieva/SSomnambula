using UnityEngine;

// Укрытие: подойти → «[E] Спрятаться» → Марк приседает и замирает → монстр его не видит и не слышит.
// E ещё раз — выйти. Если монстр уже гонится и видит Марка в момент, когда тот прячется, — укрытие не спасает.
// Вешается прямо на предмет (стол, стул, шкаф). Расстояние меряется до видимой модели предмета.
public class HidingSpot : MonoBehaviour
{
    // Марк сейчас прячется (читают монстры).
    public static bool IsMarkHidden { get; private set; }
    private static HidingSpot current;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        IsMarkHidden = false;
        current = null;
    }

    [Tooltip("На каком расстоянии от предмета можно спрятаться.")]
    [SerializeField, Min(0.5f)] private float interactRadius = 8f;
    [Tooltip("Если укрытие — часть большой модели (например, стул внутри модели класса), " +
             "впишите начало имени предмета. Тогда скрипт можно повесить на пустой объект.")]
    [SerializeField] private string targetNamePrefix;

    private Transform player;
    private MarkMovement movement;
    private MarkDeath death;
    private Renderer[] renderers;

    private Renderer[] FindRenderers()
    {
        if (string.IsNullOrEmpty(targetNamePrefix))
            return GetComponentsInChildren<Renderer>();

        var found = new System.Collections.Generic.List<Renderer>();
        foreach (Renderer r in FindObjectsByType<Renderer>())
            if (r.name.StartsWith(targetNamePrefix))
                found.Add(r);
        if (found.Count == 0)
            Debug.LogWarning($"[HidingSpot] Не нашла предмет с именем «{targetNamePrefix}…».", this);
        return found.ToArray();
    }

    private void Start()
    {
        renderers = FindRenderers();
        GameObject go = GameObject.FindGameObjectWithTag("Player");
        if (go == null)
        {
            Debug.LogWarning("[HidingSpot] Не найден объект с тегом Player — укрытие не будет работать.", this);
            return;
        }
        player = go.transform;
        movement = go.GetComponent<MarkMovement>();
        death = go.GetComponent<MarkDeath>();
    }

    private void Update()
    {
        if (player == null || movement == null)
            return;

        // Марк прячется здесь: подсказка «выйти».
        if (current == this)
        {
            if (death != null && death.IsDead)
            {
                Leave(false);
                return;
            }
            AnchorUI.Instance.ShowPrompt(this, "[E]  Выйти из укрытия");
            if (Input.GetKeyDown(KeyCode.E))
                Leave(true);
            return;
        }

        bool canAct = !IsMarkHidden && movement.IsControlEnabled && (death == null || !death.IsDead);
        // Если рядом якорь и он уже показывает свою подсказку — уступаем ему.
        bool otherPrompt = AnchorUI.HasInstance && AnchorUI.Instance.IsPromptShownByOther(this);
        bool near = DistanceToPlayer() <= interactRadius;

        if (canAct && near && !otherPrompt)
        {
            AnchorUI.Instance.ShowPrompt(this, "[E]  Спрятаться");
            if (Input.GetKeyDown(KeyCode.E))
                Enter();
        }
        else if (AnchorUI.HasInstance)
        {
            AnchorUI.Instance.HidePrompt(this);
        }
    }

    private void Enter()
    {
        current = this;
        IsMarkHidden = true;
        movement.SetControlEnabled(false);
        movement.ForceCrouch();
        Debug.Log($"[HidingSpot] Марк спрятался: «{name}».", this);
    }

    private void Leave(bool restoreControl)
    {
        if (current == this)
        {
            current = null;
            IsMarkHidden = false;
        }
        if (restoreControl && movement != null)
            movement.SetControlEnabled(true); // встанет сам, когда над головой будет свободно
        if (AnchorUI.HasInstance)
            AnchorUI.Instance.HidePrompt(this);
    }

    private void OnDisable()
    {
        if (current == this)
            Leave(false);
        else if (AnchorUI.HasInstance)
            AnchorUI.Instance.HidePrompt(this);
    }

    private float DistanceToPlayer()
    {
        if (renderers == null || renderers.Length == 0)
            return Vector3.Distance(player.position, transform.position);

        Vector3 feet = player.position;
        Vector3 chest = feet + Vector3.up * 9f;
        float best = float.MaxValue;
        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            Bounds b = r.bounds;
            best = Mathf.Min(best, Vector3.Distance(feet, b.ClosestPoint(feet)));
            best = Mathf.Min(best, Vector3.Distance(chest, b.ClosestPoint(chest)));
        }
        return best;
    }

    // В редакторе: голубая рамка — где можно спрятаться.
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.8f);
        Renderer[] list = renderers != null && renderers.Length > 0 ? renderers : FindRenderers();
        foreach (Renderer r in list)
        {
            Bounds b = r.bounds;
            b.Expand(interactRadius * 2f);
            Gizmos.DrawWireCube(b.center, b.size);
        }
    }
}
