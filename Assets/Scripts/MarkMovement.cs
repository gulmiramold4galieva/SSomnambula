using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class MarkMovement : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float runSpeed = 5f;
    [SerializeField] private float crouchSpeed = 1f;
    [SerializeField] private float crouchHeight = 1f;
    [SerializeField] private float jumpHeight = 1.2f;

    private CharacterController controller;
    private Animator animator;
    private float verticalVelocity;
    private float standHeight;
    private Vector3 standCenter;
    private bool isCrouching;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponentInChildren<Animator>();
        standHeight = controller.height;
        standCenter = controller.center;
    }

    private void Update()
    {
        float horizontal = Input.GetAxisRaw("Horizontal");
        float depth = Input.GetAxisRaw("Vertical");

        Vector3 direction = new Vector3(horizontal, 0f, depth).normalized;
        bool isMoving = direction.sqrMagnitude > 0.01f;

        // Присед: держим Ctrl. Встать можно, только если над головой свободно.
        if (Input.GetKey(KeyCode.LeftControl))
            isCrouching = true;
        else if (isCrouching && CanStandUp())
            isCrouching = false;

        ApplyControllerHeight();

        bool isRunning = Input.GetKey(KeyCode.LeftShift) && isMoving && !isCrouching;

        if (animator != null)
        {
            animator.SetFloat("Speed", direction.magnitude);
            animator.SetBool("IsRunning", isRunning);
            animator.SetBool("IsCrouching", isCrouching);
            animator.SetBool("IsGrounded", controller.isGrounded);
        }

        if (isMoving)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(
                transform.rotation, targetRotation, 10f * Time.deltaTime);
        }

        if (controller.isGrounded && verticalVelocity < 0f)
            verticalVelocity = -2f;
        if (controller.isGrounded && Input.GetKeyDown(KeyCode.Space) && !isCrouching)
            verticalVelocity = Mathf.Sqrt(jumpHeight * 2f * 9.81f);

        verticalVelocity += -9.81f * Time.deltaTime;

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

    private bool CanStandUp()
    {
        Vector3 origin = transform.position + Vector3.up * (crouchHeight - 0.1f);
        float distance = standHeight - crouchHeight + 0.1f;
        return !Physics.Raycast(origin, Vector3.up, distance, ~0, QueryTriggerInteraction.Ignore);
    }
}