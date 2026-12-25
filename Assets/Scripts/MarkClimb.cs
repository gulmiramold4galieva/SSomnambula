using System.Collections;
using UnityEngine;

// Залезание на мебель: подойти к краю и нажать Space.
// Ввод читает MarkMovement и вызывает TryStartClimb(); если залезть нельзя, Марк просто прыгает.
[RequireComponent(typeof(CharacterController))]
public class MarkClimb : MonoBehaviour
{
    [Header("Какие края можно схватить (высота от ступней Марка)")]
    [Tooltip("Ниже этой высоты — обычный прыжок, а не залезание.")]
    [SerializeField, Min(0f)] private float minClimbHeight = 4f;
    [Tooltip("Выше этой высоты Марк не дотягивается.")]
    [SerializeField, Min(0f)] private float maxClimbHeight = 24f;
    [Tooltip("Как далеко от тела Марка может быть край.")]
    [SerializeField, Min(0.1f)] private float reachDistance = 3f;

    [Tooltip("Бугры наверху (подушки, бумаги) до этой высоты не мешают встать.")]
    [SerializeField, Min(0f)] private float surfaceTolerance = 2.5f;

    [Header("Скорость залезания (секунды)")]
    [Tooltip("Если указана анимация, время залезания берётся из её длины, а поля ниже не используются.")]
    [SerializeField] private AnimationClip climbAnimation;
    [SerializeField, Min(0.01f)] private float climbUpTime = 0.6f;
    [SerializeField, Min(0.01f)] private float climbForwardTime = 0.3f;

    [Header("Синхронизация с анимацией")]
    [Tooltip("С какого места клипа начинать (0 — с начала, 0.25 — пропустить первую четверть, где персонаж висит).")]
    [SerializeField, Range(0f, 0.8f)] private float animationStart = 0.25f;
    [Tooltip("Подъём вверх по ходу залезания: по горизонтали — время (0…1), по вертикали — доля высоты (0…1).")]
    [SerializeField] private AnimationCurve liftCurve = new AnimationCurve(
        new Keyframe(0f, 0f), new Keyframe(0.15f, 0.05f), new Keyframe(0.55f, 0.9f),
        new Keyframe(0.7f, 1f), new Keyframe(1f, 1f));
    [Tooltip("Шаг вперёд на поверхность: по горизонтали — время (0…1), по вертикали — доля пути вперёд (0…1).")]
    [SerializeField] private AnimationCurve forwardCurve = new AnimationCurve(
        new Keyframe(0f, 0f), new Keyframe(0.55f, 0f), new Keyframe(1f, 1f));

    [Tooltip("На какие слои можно залезать. По умолчанию — на всё.")]
    [SerializeField] private LayerMask climbableLayers = ~0;

    [Header("Диагностика")]
    [Tooltip("Писать в Console, почему Марк залез или не залез, и рисовать лучи в окне Scene.")]
    [SerializeField] private bool debugLog = true;

    public bool IsClimbing { get; private set; }

    private const int ProbeSteps = 6;
    private static readonly int ClimbStateHash = Animator.StringToHash("Base Layer.climb");

    private CharacterController controller;
    private Animator animator;
    private bool hasClimbTrigger;
    private readonly Collider[] overlapBuffer = new Collider[16];

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();

        // Параметр Climb появится в Animator вместе с анимацией. До этого просто не вызываем его.
        if (animator != null)
            foreach (AnimatorControllerParameter p in animator.parameters)
                if (p.name == "Climb" && p.type == AnimatorControllerParameterType.Trigger)
                    hasClimbTrigger = true;
    }

    // Если компонент выключили посреди залезания — возвращаем Марку обычную физику.
    private void OnDisable() => CancelClimb();

    // Прервать залезание (например, Марка поймали): останавливаем подъём и возвращаем физику.
    public void CancelClimb()
    {
        if (!IsClimbing)
            return;
        StopAllCoroutines();
        controller.enabled = true;
        IsClimbing = false;
    }

    // Возвращает true, если Марк начал залезать.
    public bool TryStartClimb()
    {
        if (IsClimbing || !controller.enabled)
            return false;
        if (!FindLedge(out Vector3 targetFeet))
            return false;

        StartCoroutine(ClimbRoutine(targetFeet));
        return true;
    }

    // Точка под ногами Марка (низ капсулы).
    private Vector3 Feet =>
        transform.TransformPoint(controller.center) - Vector3.up * (controller.height / 2f);

    private bool FindLedge(out Vector3 targetFeet)
    {
        targetFeet = default;

        Vector3 forward = transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.01f)
            return false;
        forward.Normalize();

        Vector3 feet = Feet;
        float radius = controller.radius;
        float castTop = maxClimbHeight + radius;
        string skipped = null;

        // Пускаем лучи сверху вниз перед Марком, ближе → дальше, и ищем верх мебели.
        for (int i = 1; i <= ProbeSteps; i++)
        {
            float distance = radius + reachDistance * i / ProbeSteps;
            Vector3 origin = feet + forward * distance + Vector3.up * castTop;
            float rayLength = castTop - minClimbHeight;

            if (!Physics.Raycast(origin, Vector3.down, out RaycastHit hit,
                    rayLength, climbableLayers, QueryTriggerInteraction.Ignore))
            {
                DrawRay(origin, Vector3.down * rayLength, Color.red);
                continue; // здесь края нет или он слишком низкий
            }
            DrawRay(origin, hit.point - origin, Color.green);

            if (hit.normal.y < 0.7f)
            {
                skipped = $"«{hit.collider.name}» — поверхность слишком наклонная";
                continue; // это не верх, а наклонная или боковая поверхность
            }

            float ledgeHeight = hit.point.y - feet.y;

            // Над головой должно быть свободно (например, Марк не под столом).
            if (!IsPathUpClear(feet, ledgeHeight, out Collider ceiling))
            {
                Report($"край «{hit.collider.name}» на высоте {ledgeHeight:0.#}, " +
                       $"но над головой мешает «{ceiling.name}».");
                return false;
            }

            // Ищем, куда встать за краем, чтобы Марк целиком стоял на поверхности.
            if (!FindStandingSpot(feet, forward, distance, hit.point.y,
                    out Vector3 spot, out Collider blocker))
            {
                string reason = blocker != null
                    ? $"мешает «{blocker.name}»"
                    : "поверхность за краем слишком узкая или неровная";
                Report($"край «{hit.collider.name}» на высоте {ledgeHeight:0.#}, " +
                       $"но наверху нет места встать: {reason}.");
                return false;
            }

            Report($"залезаю на «{hit.collider.name}», высота {ledgeHeight:0.#}.");
            targetFeet = spot;
            return true;
        }

        if (skipped != null)
            Report($"подходящего края нет: {skipped}.");
        else
            Report($"впереди нет края на высоте {minClimbHeight:0.#}–{maxClimbHeight:0.#}. " +
                   $"Прямо перед Марком: {DescribeWhatIsInFront(feet, forward)}. Будет обычный прыжок.");
        return false;
    }

    private bool IsPathUpClear(Vector3 feet, float ledgeHeight, out Collider ceiling)
    {
        float r = controller.radius * 0.8f;
        Vector3 headSphere = feet + Vector3.up * (controller.height - controller.radius);
        // Шар стартует внутри капсулы Марка, поэтому его собственный коллайдер не мешает.
        bool blocked = Physics.SphereCast(headSphere, r, Vector3.up, out RaycastHit hit, ledgeHeight,
            climbableLayers, QueryTriggerInteraction.Ignore);
        ceiling = blocked ? hit.collider : null;
        return !blocked;
    }

    // Пробуем несколько точек за краем: ближе → дальше. Высоту берём по самой поверхности в этой точке.
    private bool FindStandingSpot(Vector3 feet, Vector3 forward, float edgeDistance, float ledgeY,
        out Vector3 spot, out Collider blocker)
    {
        spot = default;
        blocker = null;
        float radius = controller.radius;

        foreach (float k in new[] { 0.6f, 1.1f, 1.6f })
        {
            Vector3 p = feet + forward * (edgeDistance + radius * k);
            Vector3 origin = new Vector3(p.x, ledgeY + surfaceTolerance + 0.1f, p.z);
            if (!Physics.Raycast(origin, Vector3.down, out RaycastHit ground,
                    surfaceTolerance * 2f + 0.2f, climbableLayers, QueryTriggerInteraction.Ignore))
                continue; // здесь поверхность закончилась или резко поднялась

            spot = new Vector3(p.x, ground.point.y, p.z);
            if (HasRoomToStand(spot, out blocker))
                return true;
        }
        return false;
    }

    private bool HasRoomToStand(Vector3 feetPosition, out Collider blocker)
    {
        float r = controller.radius * 0.9f;
        // Низ проверки приподнят на surfaceTolerance, чтобы бугры поверхности не считались препятствием.
        Vector3 bottom = feetPosition + Vector3.up * (controller.radius + surfaceTolerance);
        Vector3 top = feetPosition + Vector3.up * (controller.height - controller.radius);

        int count = Physics.OverlapCapsuleNonAlloc(bottom, top, r, overlapBuffer,
            climbableLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            Collider c = overlapBuffer[i];
            if (c != controller && !c.transform.IsChildOf(transform))
            {
                blocker = c;
                return false;
            }
        }
        blocker = null;
        return true;
    }

    // Для диагностики: что стоит прямо перед Марком на уровне колен и груди.
    private string DescribeWhatIsInFront(Vector3 feet, Vector3 forward)
    {
        float look = controller.radius + reachDistance;
        foreach (float h in new[] { controller.height * 0.3f, controller.height * 0.7f })
        {
            Vector3 origin = feet + Vector3.up * h;
            if (Physics.Raycast(origin, forward, out RaycastHit hit, look,
                    climbableLayers, QueryTriggerInteraction.Ignore)
                && hit.collider != controller)
                return $"«{hit.collider.name}» на расстоянии {hit.distance:0.#}";
        }
        return "ничего (у мебели может не быть коллайдера, или она дальше)";
    }

    private void Report(string message)
    {
        if (debugLog)
            Debug.Log("[MarkClimb] " + message, this);
    }

    private void DrawRay(Vector3 origin, Vector3 direction, Color color)
    {
        if (debugLog)
            Debug.DrawRay(origin, direction, color, 3f);
    }

    private IEnumerator ClimbRoutine(Vector3 targetFeet)
    {
        IsClimbing = true;

        // Длительность: оставшаяся часть клипа (без пропущенного начала) или ручные значения.
        float duration = climbAnimation != null
            ? climbAnimation.length * (1f - animationStart)
            : climbUpTime + climbForwardTime;

        if (animator != null)
        {
            animator.SetFloat("Speed", 0f);
            animator.SetBool("IsRunning", false);
            if (climbAnimation != null && animator.HasState(0, ClimbStateHash))
                // Запускаем состояние climb сразу с нужного места клипа.
                animator.CrossFadeInFixedTime(ClimbStateHash, 0.1f, 0,
                    climbAnimation.length * animationStart);
            else if (hasClimbTrigger)
                animator.SetTrigger("Climb");
        }

        Vector3 feetOffset = Feet - transform.position;
        // На время залезания двигаем Марка напрямую, без физики CharacterController.
        controller.enabled = false;

        Vector3 start = transform.position;
        Vector3 end = targetFeet - feetOffset;
        float rise = end.y - start.y;
        Vector3 forwardMove = new Vector3(end.x - start.x, 0f, end.z - start.z);

        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float u = t / duration;
            transform.position = start
                                 + Vector3.up * (rise * liftCurve.Evaluate(u))
                                 + forwardMove * forwardCurve.Evaluate(u);
            yield return null;
        }
        transform.position = end;

        controller.enabled = true;
        IsClimbing = false;
    }

    // В редакторе (Scene, MarkRoot выделен): зелёная зона — высоты, на которые Марк может залезть.
    private void OnDrawGizmosSelected()
    {
        CharacterController cc = GetComponent<CharacterController>();
        if (cc == null)
            return;

        Vector3 feet = transform.TransformPoint(cc.center) - Vector3.up * (cc.height / 2f);
        Vector3 forward = transform.forward;
        forward.y = 0f;
        forward = forward.sqrMagnitude > 0.01f ? forward.normalized : Vector3.forward;

        Vector3 near = feet + forward * cc.radius;
        Vector3 far = feet + forward * (cc.radius + reachDistance);
        Gizmos.color = new Color(0f, 1f, 0f, 0.8f);
        foreach (float h in new[] { minClimbHeight, maxClimbHeight })
            Gizmos.DrawLine(near + Vector3.up * h, far + Vector3.up * h);
        Gizmos.DrawLine(far + Vector3.up * minClimbHeight, far + Vector3.up * maxClimbHeight);
    }
}
