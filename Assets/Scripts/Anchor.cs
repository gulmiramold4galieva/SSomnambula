using System;
using UnityEngine;

public enum AnchorType
{
    PhotoFrame, // фоторамка — странная комната
    CoffeeCup,  // чашка кофе — офис
    Diary       // дневник — школа
}

// Якорь-воспоминание: подойти → «E — взять» → вспышка и текст → E ещё раз → якорь засчитан.
// Вешается на сам предмет (чашку, дневник) или на пустой объект рядом с ним (фоторамка).
public class Anchor : MonoBehaviour
{
    public const int TotalAnchors = 3;

    // Общий счётчик собранных якорей — понадобится для финала.
    public static int CollectedCount => GameProgress.CollectedAnchorCount; // хранится в GameProgress (переживает «Попробовать снова»)
    public static event Action<Anchor> Collected;

    [SerializeField] private AnchorType type;
    [Tooltip("Свой текст. Если пусто — берётся текст из сценария для выбранного типа.")]
    [SerializeField, TextArea(2, 4)] private string customMessage;
    [Tooltip("На каком расстоянии от ступней Марка можно взять предмет.")]
    [SerializeField, Min(0.5f)] private float interactRadius = 12f;
    [Tooltip("Что спрятать после подбора (например, модель чашки). Можно оставить пустым.")]
    [SerializeField] private GameObject hideOnCollect;

    public AnchorType Type => type;
    public bool IsCollected { get; private set; }

    private Transform player;
    private MarkMovement playerMovement;
    private bool reading; // текст на экране открыт

    // Сброс счётчика при каждом запуске Play (на случай, если перезагрузка скриптов выключена).
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Collected = null;
    }

    public string Message =>
        string.IsNullOrWhiteSpace(customMessage) ? DefaultMessage(type) : customMessage;

    private static string DefaultMessage(AnchorType t)
    {
        switch (t)
        {
            case AnchorType.PhotoFrame: return "«Ты забыл о тех, кто тебя любит. Но еще не поздно».";
            case AnchorType.CoffeeCup:  return "«Ты пытался взбодриться, чтобы успеть. Но тебе нужно не кофе, а отдых».";
            default:                    return "«Ты вырос. Ты больше не тот испуганный ребенок. Ты справишься».";
        }
    }

    private static string ItemName(AnchorType t)
    {
        switch (t)
        {
            case AnchorType.PhotoFrame: return "фоторамку";
            case AnchorType.CoffeeCup:  return "чашку";
            default:                    return "дневник";
        }
    }

    private void Start()
    {
        // «Попробовать снова»: якорь уже собран раньше — сразу прячем.
        if (GameProgress.IsAnchorCollected(type))
        {
            IsCollected = true;
            if (hideOnCollect != null)
                hideOnCollect.SetActive(false);
            return;
        }
        FindPlayer();
    }

    private void FindPlayer()
    {
        GameObject go = GameObject.FindGameObjectWithTag("Player");
        if (go == null)
        {
            Debug.LogWarning("[Anchor] Не найден объект с тегом Player — якорь не будет работать.", this);
            return;
        }
        player = go.transform;
        playerMovement = go.GetComponent<MarkMovement>();

        // Если задан предмет, который исчезнет, — расстояние меряем до его видимой модели.
        // Так якорь работает, даже если «точка» модели стоит далеко от неё (смещение внутри модели).
        if (hideOnCollect != null)
            hideRenderers = hideOnCollect.GetComponentsInChildren<Renderer>();
    }

    private Renderer[] hideRenderers;

    private float DistanceToPlayer()
    {
        if (hideRenderers == null || hideRenderers.Length == 0)
            return Vector3.Distance(player.position, transform.position);

        Vector3 feet = player.position;
        Vector3 chest = feet + Vector3.up * 9f; // Марк ростом ~18
        float best = float.MaxValue;
        foreach (Renderer r in hideRenderers)
        {
            if (r == null) continue;
            Bounds b = r.bounds;
            best = Mathf.Min(best, Vector3.Distance(feet, b.ClosestPoint(feet)));
            best = Mathf.Min(best, Vector3.Distance(chest, b.ClosestPoint(chest)));
        }
        return best;
    }

    private void Update()
    {
        if (IsCollected || player == null)
            return;

        if (reading)
        {
            if (Input.GetKeyDown(KeyCode.E))
                FinishReading();
            return;
        }

        bool canAct = playerMovement == null || playerMovement.IsControlEnabled;
        bool near = DistanceToPlayer() <= interactRadius;

        if (near && canAct)
        {
            AnchorUI.Instance.ShowPrompt(this, $"[E]  Взять {ItemName(type)}");
            if (Input.GetKeyDown(KeyCode.E))
                StartReading();
        }
        else if (AnchorUI.HasInstance)
        {
            AnchorUI.Instance.HidePrompt(this);
        }
    }

    private void StartReading()
    {
        reading = true;
        AnchorUI ui = AnchorUI.Instance;
        ui.HidePrompt(this);
        if (playerMovement != null)
            playerMovement.SetControlEnabled(false);
        ui.Flash();
        ui.ShowMessage(Message, "[E]  Продолжить");
    }

    private void FinishReading()
    {
        reading = false;
        AnchorUI.Instance.HideMessage();
        if (playerMovement != null)
            playerMovement.SetControlEnabled(true);

        IsCollected = true;
        GameProgress.MarkAnchorCollected(type);
        Debug.Log($"[Anchor] Якорь собран: {ItemName(type)} ({CollectedCount}/{TotalAnchors}).", this);
        Collected?.Invoke(this);

        if (hideOnCollect != null)
            hideOnCollect.SetActive(false); // если это сам объект якоря — скрипт просто выключится
    }

    private void OnDisable()
    {
        // Если якорь выключили, пока текст открыт, — возвращаем управление и убираем текст.
        if (reading)
        {
            reading = false;
            if (AnchorUI.HasInstance)
                AnchorUI.Instance.HideMessage();
            if (playerMovement != null)
                playerMovement.SetControlEnabled(true);
        }
        if (AnchorUI.HasInstance)
            AnchorUI.Instance.HidePrompt(this);
    }

    // В редакторе: жёлтая сфера — откуда можно взять предмет.
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, interactRadius);
    }
}
