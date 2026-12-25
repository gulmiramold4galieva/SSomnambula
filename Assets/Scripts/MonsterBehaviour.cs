using UnityEngine;
using UnityEngine.AI;

// Поведение монстра. Этап 2: патруль по точкам.
// Монстр ходит по точкам маршрута по кругу и на каждой стоит немного.
// Скорость передаётся в аниматор (параметр Speed): 0 — стоит, ~1 — идёт, >1.5 — бежит.
[RequireComponent(typeof(NavMeshAgent))]
public class MonsterBehaviour : MonoBehaviour
{
    [Header("Маршрут")]
    [Tooltip("Точки маршрута по порядку. После последней монстр идёт к первой.")]
    public Transform[] patrolPoints;

    [Tooltip("Сколько секунд монстр стоит на каждой точке.")]
    public float waitAtPoint = 2f;

    [Header("Скорость")]
    [Tooltip("Скорость ходьбы при патруле.")]
    public float patrolSpeed = 6f;

    [Tooltip("На каком расстоянии точка считается достигнутой.")]
    public float arriveDistance = 2f;

    [Header("Анимация")]
    [Tooltip("Аниматор монстра. Если пусто — найдётся сам.")]
    public Animator animator;

    NavMeshAgent agent;
    int currentPoint;
    float waitTimer;

    static readonly int SpeedHash = Animator.StringToHash("Speed");

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
    }

    void Start()
    {
        agent.speed = patrolSpeed;

        if (!agent.isOnNavMesh)
        {
            Debug.LogWarning("[MonsterBehaviour] " + name + " не стоит на NavMesh. Нажми Bake на NavMesh_Office.", this);
            return;
        }

        GoToCurrentPoint();
    }

    void Update()
    {
        UpdateAnimator();

        if (!agent.isOnNavMesh || patrolPoints == null || patrolPoints.Length == 0) return;

        Patrol();
    }

    void Patrol()
    {
        if (agent.pathPending) return;

        bool arrived = agent.remainingDistance <= Mathf.Max(arriveDistance, agent.stoppingDistance);
        if (!arrived) return;

        // Стоим на точке, потом идём к следующей.
        waitTimer += Time.deltaTime;
        if (waitTimer < waitAtPoint) return;

        waitTimer = 0f;
        currentPoint = (currentPoint + 1) % patrolPoints.Length;
        GoToCurrentPoint();
    }

    void GoToCurrentPoint()
    {
        if (patrolPoints == null || patrolPoints.Length == 0) return;

        Transform target = patrolPoints[currentPoint];
        if (target == null) return;

        agent.speed = patrolSpeed;
        agent.SetDestination(target.position);
    }

    void UpdateAnimator()
    {
        if (animator == null) return;

        // 1 = обычная ходьба патруля. Бег позже будет давать больше 1.5.
        float speed = patrolSpeed > 0.01f ? agent.velocity.magnitude / patrolSpeed : 0f;
        animator.SetFloat(SpeedHash, speed, 0.1f, Time.deltaTime);
    }

    // Рисуем маршрут в окне Scene.
    void OnDrawGizmos()
    {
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
}
