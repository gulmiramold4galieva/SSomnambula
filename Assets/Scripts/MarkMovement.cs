using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class MarkMovement : MonoBehaviour
{
[SerializeField] private float moveSpeed = 2f;

private CharacterController controller;
private Animator animator;
private float verticalVelocity;

private void Awake()
{
    controller = GetComponent<CharacterController>();
    animator = GetComponentInChildren<Animator>();
}

private void Update()
{
    float horizontal = Input.GetAxisRaw("Horizontal");
    float depth = Input.GetAxisRaw("Vertical");

    Vector3 direction = new Vector3(horizontal, 0f, depth).normalized;

    if (animator != null)
    {
        animator.SetFloat("Speed", direction.magnitude);
    }

    if (direction.sqrMagnitude > 0.01f)
    {
        Quaternion targetRotation = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            targetRotation,
            10f * Time.deltaTime
        );
    }

    if (controller.isGrounded && verticalVelocity < 0f)
    {
        verticalVelocity = -2f;
    }

    verticalVelocity += -9.81f * Time.deltaTime;

    Vector3 movement = direction * moveSpeed;
    movement.y = verticalVelocity;

    controller.Move(movement * Time.deltaTime);
}
}