using UnityEngine;
using UnityEngine.AI;

// Поведение монстра.
// Патруль по точкам → заметил Марка (зрение или слух) → подозрение → погоня →
// потерял → поиск → снова патруль. Если догнал — смерть Марка (MarkDeath.Kill).
// Скорость передаётся в аниматор (параметр Speed): 0 — стоит, ~1 — идёт, >1.5 — бежит.
[RequireComponent(typeof(NavMeshAgent))]
public class MonsterBehaviour : MonoBehaviour
{
    public enum State { Patrol, Suspicious, Chase, Search, Caught }

    [Header("Маршрут")]
    [Tooltip("Точки маршрута по порядку. После последней монстр идёт к первой.")]
    public Transform[] patrolPoints;

    [Tooltip("Сколько секунд монстр стоит на каждой точке.")]
    public float waitAtPoint = 2f;

    [Header("Скорость")]
    [Tooltip("Скорость ходьбы при патруле и поиске.")]
    public float patrolSpeed = 6f;

    [Tooltip("Скорость бега в погоне. Бег Марка — 15, так что убежать можно.")]
    public float chaseSpeed = 12f;

    [Tooltip("На каком расстоянии точка считается достигнутой.")]
    public float arriveDistance = 2f;

    [Header("Зрение")]
    [Tooltip("Как далеко монстр видит.")]
    public float viewDistance = 60f;

    [Tooltip("Ширина взгляда в градусах (конус перед монстром).")]
    [Range(10f, 360f)] public float viewAngle = 90f;

    [Tooltip("Высота глаз монстра от пола.")]
    public float eyeHeight = 15f;

    [Header("Слух")]
    [Tooltip("С какого расстояния слышно бегущего Марка.")]
    public float hearRunDistance = 50f;

    [Tooltip("С какого расстояния слышно идущего Марка. В приседе Марка не слышно.")]
    public float hearWalkDistance = 20f;

    [Header("Реакция и поиск")]
    [Tooltip("Сколько секунд монстр замирает, заметив Марка, прежде чем бежать.")]
    public float reactionTime = 0.6f;

    [Tooltip("Через сколько секунд без Марка в поле зрения монстр прекращает погоню.")]
    public float loseSightTime = 3f;

    [Tooltip("Сколько секунд монстр стоит и осматривается на месте поиска.")]
    public float searchTime = 3f;

    [Header("Поимка")]
    [Tooltip("Расстояние (по горизонтали), на котором монстр ловит Марка.")]
    public float catchDistance = 7f;

    [Tooltip("Если Марк выше или ниже монстра больше чем на это значение — поймать нельзя.")]
    public float catchHeight = 8f;

    [Header("Анимация")]
    [Tooltip("Аниматор монстра. Если пусто — найдётся сам.")]
    public Animator animator;

    [Tooltip("Скорость проигрывания анимации ходьбы. Меньше — шаги медленнее. Подбирай, пока ноги не перестанут скользить.")]
    [Range(0.1f, 3f)] public float walkAnimSpeed = 1f;

    [Tooltip("Скорость проигрывания анимации бега (в погоне).")]
    [Range(0.1f, 3f)] public float runAnimSpeed = 1f;

    [Header("Отладка")]
    [Tooltip("Текущее состояние (только для просмотра).")]
    [SerializeField] State state = State.Patrol;

    [Tooltip("Писать смену состояний в консоль.")]
    public bool debugLog = true;

    // Укрытия: монстр видел, как Марк прятался во время погони, — укрытие не спасает.
    bool sawMarkLastFrame;
    bool wasMarkHidden;
    bool spottedHiding;
    bool MarkHiddenFromMe => HidingSpot.IsMarkHidden && !spottedHiding;

    void UpdateHidingCheck()
    {
        bool hidden = HidingSpot.IsMarkHidden;
        if (hidden && !wasMarkHidden && state == State.Chase && sawMarkLastFrame)
        {
            spottedHiding = true;
            if (debugLog) Debug.Log("[MonsterBehaviour] " + name + ": видел, как Марк спрятался.", this);
        }
        if (!hidden) spottedHiding = false;
        wasMarkHidden = hidden;
    }

    NavMeshAgent agent;
    int currentPoint;
    float timer;          // общий таймер состояния
    float lostTimer;      // сколько не видим Марка в погоне
    bool searchArrived;
    Vector3 lastKnownPos; // где последний раз видели/слышали Марка

    Vector3 startPos;
    Quaternion startRot;

    Transform mark;
    MarkMovement markMovement;
    MarkDeath markDeath;

    static readonly int SpeedHash = Animator.StringToHash("Speed");

    public State CurrentState => state;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (animator == null) animator = GetComponentInChildren<Animator>();

        // У некоторых моделей (учитель) «коробка видимости» стоит не там, где тело,
        // и Unity перестаёт рисовать и анимировать монстра. Отключаем эту экономию.
        if (animator != null) animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        foreach (SkinnedMeshRenderer smr in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            smr.updateWhenOffscreen = true;

        startPos = transform.position;
        startRot = transform.rotation;
    }

    void OnEnable()  { MarkDeath.Respawned += OnMarkRespawned; }
    void OnDisable() { MarkDeath.Respawned -= OnMarkRespawned; }

    void Start()
    {
        markMovement = FindAnyObjectByType<MarkMovement>();
        if (markMovement != null)
        {
            mark = markMovement.transform;
            markDeath = markMovement.GetComponent<MarkDeath>();
        }
        else
        {
            Debug.LogWarning("[MonsterBehaviour] Марк (MarkMovement) не найден в сцене.", this);
        }

        if (!agent.isOnNavMesh)
        {
            Debug.LogWarning("[MonsterBehaviour] " + name + " не стоит на NavMesh. Нажми Bake на NavMesh_Office.", this);
            return;
        }

        SetState(State.Patrol);
        GoToCurrentPoint();
    }

    void Update()
    {
        UpdateAnimator();

        if (!agent.isOnNavMesh) return;

        UpdateHidingCheck();

        switch (state)
        {
            case State.Patrol:     UpdatePatrol();     break;
            case State.Suspicious: UpdateSuspicious(); break;
            case State.Chase:      UpdateChase();      break;
            case State.Search:     UpdateSearch();     break;
            case State.Caught:     break;
        }
    }

    // ---------- Состояния ----------

    void UpdatePatrol()
    {
        if (CanSeeMark())
        {
            lastKnownPos = mark.position;
            StartSuspicious();
            return;
        }

        if (CanHearMark())
        {
            StartSearch(mark.position);
            return;
        }

        if (patrolPoints == null || patrolPoints.Length == 0) return;
        if (!Arrived()) return;

        // Стоим на точке, потом идём к следующей.
        timer += Time.deltaTime;
        if (timer < waitAtPoint) return;

        timer = 0f;
        currentPoint = (currentPoint + 1) % patrolPoints.Length;
        GoToCurrentPoint();
    }

    void StartSuspicious()
    {
        SetState(State.Suspicious);
        agent.isStopped = true;
        agent.ResetPath();
    }

    void UpdateSuspicious()
    {
        // Поворачиваемся к Марку и ждём реакцию.
        FaceTowards(lastKnownPos);

        if (CanSeeMark())
        {
            lastKnownPos = mark.position;
            timer += Time.deltaTime;
            if (timer >= reactionTime) StartChase();
        }
        else
        {
            // Марк успел спрятаться — идём проверить, где он был.
            StartSearch(lastKnownPos);
        }
    }

    void StartChase()
    {
        SetState(State.Chase);
        lostTimer = 0f;
        agent.isStopped = false;
        agent.speed = chaseSpeed;
    }

    void UpdateChase()
    {
        if (MarkUnavailable())
        {
            ReturnToPatrol();
            return;
        }

        if (CanSeeMark())
        {
            lastKnownPos = mark.position;
            lostTimer = 0f;
        }
        else
        {
            lostTimer += Time.deltaTime;
            if (lostTimer >= loseSightTime)
            {
                StartSearch(lastKnownPos);
                return;
            }
        }

        agent.SetDestination(lastKnownPos);

        if (IsCloseEnoughToCatch()) CatchMark();
    }

    void StartSearch(Vector3 point)
    {
        SetState(State.Search);
        lastKnownPos = point;
        searchArrived = false;
        agent.isStopped = false;
        agent.speed = patrolSpeed;
        agent.SetDestination(point);
    }

    void UpdateSearch()
    {
        if (CanSeeMark())
        {
            // Уже настороже — сразу в погоню.
            lastKnownPos = mark.position;
            StartChase();
            return;
        }

        if (CanHearMark())
        {
            lastKnownPos = mark.position;
            agent.SetDestination(lastKnownPos);
            searchArrived = false;
            timer = 0f;
        }

        if (!searchArrived)
        {
            if (Arrived()) { searchArrived = true; timer = 0f; }
            return;
        }

        // Осматриваемся: медленно крутимся на месте.
        transform.Rotate(0f, 60f * Time.deltaTime, 0f);

        timer += Time.deltaTime;
        if (timer >= searchTime) ReturnToPatrol();
    }

    void ReturnToPatrol()
    {
        SetState(State.Patrol);
        agent.isStopped = false;
        GoToCurrentPoint();
    }

    void CatchMark()
    {
        SetState(State.Caught);
        agent.isStopped = true;
        agent.ResetPath();
        FaceTowards(mark.position);

        if (markDeath != null) markDeath.Kill();
        else Debug.LogWarning("[MonsterBehaviour] На Марке нет MarkDeath — поймать нельзя.", this);
    }

    void OnMarkRespawned()
    {
        // Марк вернулся на чекпоинт — монстр возвращается в начало маршрута.
        if (agent == null || !agent.isOnNavMesh) return;

        agent.Warp(startPos);
        transform.rotation = startRot;
        currentPoint = 0;
        ReturnToPatrol();
    }

    // ---------- Чувства ----------

    bool MarkUnavailable()
    {
        return mark == null || (markDeath != null && markDeath.IsDead);
    }

    Vector3 EyePosition => transform.position + Vector3.up * eyeHeight;

    Vector3 MarkTargetPoint()
    {
        // Смотрим в грудь Марка (в приседе — ниже).
        float h = (markMovement != null && markMovement.IsCrouching) ? 6f : 12f;
        return mark.position + Vector3.up * h;
    }

    bool CanSeeMark()
    {
        // Запоминаем, видел ли монстр Марка (нужно, чтобы понять, заметил ли он, как тот прячется).
        bool seen = !MarkHiddenFromMe && CanSeeMarkRaw();
        sawMarkLastFrame = seen;
        return seen;
    }

    bool CanSeeMarkRaw()
    {
        if (MarkUnavailable()) return false;

        Vector3 eye = EyePosition;
        Vector3 target = MarkTargetPoint();
        Vector3 toMark = target - eye;
        float dist = toMark.magnitude;
        if (dist > viewDistance) return false;

        Vector3 flat = new Vector3(toMark.x, 0f, toMark.z);
        if (flat.sqrMagnitude > 0.01f && Vector3.Angle(transform.forward, flat) > viewAngle * 0.5f)
            return false;

        // Луч от глаз до Марка: если по пути мебель или стена — не видно.
        if (Physics.Raycast(eye, toMark / dist, out RaycastHit hit, dist, ~0, QueryTriggerInteraction.Ignore))
        {
            if (!hit.transform.IsChildOf(mark) && !hit.transform.IsChildOf(transform))
                return false;
        }
        return true;
    }

    bool CanHearMark()
    {
        if (MarkUnavailable() || markMovement == null) return false;
        if (MarkHiddenFromMe) return false;
        if (!markMovement.IsMoving || markMovement.IsCrouching) return false;

        float radius = markMovement.IsRunning ? hearRunDistance : hearWalkDistance;
        return Vector3.Distance(transform.position, mark.position) <= radius;
    }

    bool IsCloseEnoughToCatch()
    {
        if (MarkUnavailable()) return false;
        if (MarkHiddenFromMe) return false; // спрятался незаметно — не поймать

        Vector3 d = mark.position - transform.position;
        if (Mathf.Abs(d.y) > catchHeight) return false;
        d.y = 0f;
        return d.magnitude <= catchDistance;
    }

    // ---------- Вспомогательное ----------

    void SetState(State newState)
    {
        if (debugLog && newState != state)
            Debug.Log("[MonsterBehaviour] " + name + ": " + state + " → " + newState, this);
        state = newState;
        timer = 0f;
        if (newState != State.Chase) spottedHiding = false;
    }

    bool Arrived()
    {
        if (agent.pathPending) return false;
        return agent.remainingDistance <= Mathf.Max(arriveDistance, agent.stoppingDistance);
    }

    void GoToCurrentPoint()
    {
        agent.speed = patrolSpeed;
        if (patrolPoints == null || patrolPoints.Length == 0) return;

        Transform target = patrolPoints[currentPoint];
        if (target == null) return;

        agent.SetDestination(target.position);
    }

    void FaceTowards(Vector3 point)
    {
        Vector3 dir = point - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) return;

        Quaternion look = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, look, 360f * Time.deltaTime);
    }

    void UpdateAnimator()
    {
        if (animator == null) return;

        // 1 = ходьба патруля. Погоня (12 / 6 = 2) даёт бег.
        float speed = patrolSpeed > 0.01f ? agent.velocity.magnitude / patrolSpeed : 0f;
        animator.SetFloat(SpeedHash, speed, 0.1f, Time.deltaTime);

        // Скорость проигрывания: бег — в погоне, иначе ходьба (на idle почти не влияет).
        animator.speed = state == State.Chase ? runAnimSpeed : walkAnimSpeed;
    }

    // ---------- Подсказки в окне Scene ----------

    void OnDrawGizmos()
    {
        // Маршрут виден всегда.
        if (patrolPoints == null || patrolPoints.Length == 0) return;

        Gizmos.color = new Color(1f, 0.3f, 0.2f);
        for (int i = 0; i < patrolPoints.Length; i++)
        {
            Transform a = patrolPoints[i];
            Transform b = patrolPoints[(i + 1) % patrolPoints.Length];
            if (a == null) continue;

            Gizmos.DrawSphere(a.position + Vector3.up, 1.5f);
            if (b != null) Gizmos.DrawLine(a.position + Vector3.up, b.position + Vector3.up);
        }
    }

    void OnDrawGizmosSelected()
    {
        // Конус зрения (жёлтый).
        Vector3 eye = EyePosition;
        Gizmos.color = Color.yellow;
        Vector3 left = Quaternion.Euler(0f, -viewAngle * 0.5f, 0f) * transform.forward;
        Vector3 right = Quaternion.Euler(0f, viewAngle * 0.5f, 0f) * transform.forward;
        Gizmos.DrawLine(eye, eye + left * viewDistance);
        Gizmos.DrawLine(eye, eye + right * viewDistance);
        Gizmos.DrawLine(eye, eye + transform.forward * viewDistance);
        Gizmos.DrawLine(eye + left * viewDistance, eye + transform.forward * viewDistance);
        Gizmos.DrawLine(eye + right * viewDistance, eye + transform.forward * viewDistance);

        // Слух: бег (оранжевый) и шаг (голубой) — кругами на полу.
        DrawCircle(transform.position + Vector3.up * 0.5f, hearRunDistance, new Color(1f, 0.6f, 0f));
        DrawCircle(transform.position + Vector3.up * 0.5f, hearWalkDistance, Color.cyan);

        // Радиус поимки (красный).
        DrawCircle(transform.position + Vector3.up * 0.5f, catchDistance, Color.red);
    }

    static void DrawCircle(Vector3 center, float radius, Color color)
    {
        Gizmos.color = color;
        const int segments = 48;
        Vector3 prev = center + new Vector3(radius, 0f, 0f);
        for (int i = 1; i <= segments; i++)
        {
            float a = i * Mathf.PI * 2f / segments;
            Vector3 next = center + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
            Gizmos.DrawLine(prev, next);
            prev = next;
        }
    }
}
