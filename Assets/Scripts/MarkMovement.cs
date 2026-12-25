using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class MarkMovement : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float runSpeed = 5f;
    [SerializeField] private float crouchSpeed = 1f;
    [SerializeField] private float crouchHeight = 1f;
    [SerializeField] private float jumpHeight = 1.2f;
    // Сила притяжения. 9.81 — для персонажа ростом ~2; для большого Марка нужно больше.
    [SerializeField, Min(0.01f)] private float gravity = 9.81f;
    // Сколько секунд после схода с края Марк ещё считается стоящим на земле.
    [SerializeField, Min(0f)] private float groundedGraceTime = 0.1f;

    private CharacterController controller;
    private Animator animator;
    private MarkClimb climb; // необязательный компонент залезания
    private float verticalVelocity;
    private float lastGroundedTime = float.NegativeInfinity;
    private float standHeight;
    private Vector3 standCenter;
    private bool isCrouching;
    private bool controlEnabled = true;

    // Состояние Марка для других скриптов (монстры, укрытия, якоря).
    public bool IsCrouching => isCrouching;
    public bool IsRunning { get; private set; }
    public bool IsMoving { get; private set; }
    public bool IsControlEnabled => controlEnabled;

    // Заблокировать управление (смерть, текст якоря, лифт) или вернуть его.
    // Гравитация и анимации продолжают работать — Марк просто стоит на месте.
    public void SetControlEnabled(bool enabled)
    {
        controlEnabled = enabled;
    }

    // Присесть принудительно (укрытие). Пока управление заблокировано, Марк остаётся в приседе;
    // после возврата управления встанет сам, если Ctrl не зажат и над головой свободно.
    public void ForceCrouch()
    {
        isCrouching = true;
        ApplyControllerHeight();
    }

    // Сбросить движение после телепорта/возрождения: не падать по инерции, не оставаться в приседе.
    public void ResetMotion()
    {
        verticalVelocity = 0f;
        isCrouching = false;
        ApplyControllerHeight();
        IsMoving = false;
        IsRunning = false;
        if (animator != null)
        {
            animator.ResetTrigger("Jump");
            animator.SetFloat("Speed", 0f);
            animator.SetBool("IsRunning", false);
            animator.SetBool("IsCrouching", false);
        }
    }

    // Для проверки в Play Mode: правый клик по заголовку компонента в Inspector.
    [ContextMenu("Проверка: заблокировать управление")]
    private void DebugLockControl() => SetControlEnabled(false);

    [ContextMenu("Проверка: вернуть управление")]
    private void DebugUnlockControl() => SetControlEnabled(true);

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();
        climb = GetComponent<MarkClimb>();
        standHeight = controller.height;
        standCenter = controller.center;
    }

    private void Update()
    {
        // Пока Марк залезает на мебель, им управляет MarkClimb.
        if (climb != null && climb.IsClimbing)
        {
            verticalVelocity = 0f;
            IsMoving = false;
            IsRunning = false;
            return;
        }

        // Когда управление заблокировано, кнопки не читаем: Марк стоит, поза (присед) сохраняется.
        float horizontal = controlEnabled ? Input.GetAxisRaw("Horizontal") : 0f;
        float depth = controlEnabled ? Input.GetAxisRaw("Vertical") : 0f;

        Vector3 direction = new Vector3(horizontal, 0f, depth).normalized;
        bool isMoving = direction.sqrMagnitude > 0.01f;

        // Присед: держим Ctrl. Присесть можно только на земле,
        // встать — только если над головой свободно.
        bool crouchHeld = controlEnabled ? Input.GetKey(KeyCode.LeftControl) : isCrouching;
        if (crouchHeld && controller.isGrounded)
            isCrouching = true;
        else if (!crouchHeld && isCrouching && CanStandUp())
            isCrouching = false;

        ApplyControllerHeight();

        bool isRunning = controlEnabled && Input.GetKey(KeyCode.LeftShift) && isMoving && !isCrouching;
        IsMoving = isMoving;
        IsRunning = isRunning;
        // Запоминаем, когда Марк последний раз стоял на земле.
        if (controller.isGrounded)
            lastGroundedTime = Time.time;
        bool recentlyGrounded = Time.time - lastGroundedTime <= groundedGraceTime;

        // Space: сначала пробуем залезть на мебель перед Марком (можно и в прыжке).
        bool spacePressed = controlEnabled && Input.GetKeyDown(KeyCode.Space) && !isCrouching;
        if (spacePressed && climb != null && climb.TryStartClimb())
            return;

        // Прыжок: с земли или в первые доли секунды после схода с края.
        // verticalVelocity <= 0 не даёт прыгнуть второй раз, пока Марк летит вверх.
        bool jumpPressed = spacePressed && recentlyGrounded && verticalVelocity <= 0f;
        if (jumpPressed)
        {
            verticalVelocity = Mathf.Sqrt(jumpHeight * 2f * gravity);
            lastGroundedTime = float.NegativeInfinity;
        }

        // Для анимации: пока летит вверх — точно не на земле,
        // а короткие отрывы (ступенька, неровность) падением не считаем.
        bool groundedForAnimation = recentlyGrounded && verticalVelocity <= 0f;

        if (animator != null)
        {
            animator.SetFloat("Speed", direction.magnitude);
            animator.SetBool("IsRunning", isRunning);
            animator.SetBool("IsCrouching", isCrouching);
            animator.SetBool("IsGrounded", groundedForAnimation);
            if (jumpPressed)
                animator.SetTrigger("Jump");
            else if (groundedForAnimation)
                animator.ResetTrigger("Jump"); // не даём «забытому» прыжку сработать позже
        }

        if (isMoving)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(
                transform.rotation, targetRotation, 10f * Time.deltaTime);
        }

        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;

        verticalVelocity -= gravity * Time.deltaTime;

        float currentSpeed = isCrouching ? crouchSpeed : (isRunning ? runSpeed : moveSpeed);
        Vector3 movement = direction * currentSpeed;
        movement.y = verticalVelocity;

        controller.Move(movement * Time.deltaTime);
       
    }

    private void ApplyControllerHeight()
    {
        float h = isCrouching ? crouchHeight : standHeight;
        controller.height = h;
        // низ капсулы остаётся на уровне пола
        controller.center = new Vector3(
            standCenter.x,
            standCenter.y - standHeight / 2f + h / 2f,
            standCenter.z);
    }

    // Проверяем шаром по всей ширине Марка, а не тонким лучом из центра.
    // Шар стартует внутри капсулы Марка, поэтому его собственный коллайдер не мешает.
    private bool CanStandUp()
    {
        float radius = controller.radius * 0.9f;
        Vector3 bottom = transform.position + new Vector3(
            standCenter.x, standCenter.y - standHeight / 2f, standCenter.z);
        Vector3 origin = bottom + Vector3.up * (crouchHeight - radius);
        float distance = standHeight - crouchHeight;
        return !Physics.SphereCast(origin, radius, Vector3.up, out _, distance,
            ~0, QueryTriggerInteraction.Ignore);
    }
}