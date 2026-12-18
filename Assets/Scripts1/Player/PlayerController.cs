using UnityEngine;

namespace SOM.Player
{
    /// <summary>
    /// Управление Марком: ходьба, бег (Shift), прыжок, присед (Ctrl).
    /// Публикует состояние персонажа (присед, уровень шума), которое читают
    /// подсистемы ИИ монстров (MonsterVision) и укрытий (CoverZone).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Движение")]
        [SerializeField] private float walkSpeed = 3.5f;
        [SerializeField] private float runSpeed = 6.0f;
        [SerializeField] private float crouchSpeed = 1.8f;
        [SerializeField] private float jumpHeight = 1.2f;
        [SerializeField] private float gravity = -18.0f;

        [Header("Присед")]
        [SerializeField] private float standHeight = 1.8f;
        [SerializeField] private float crouchHeight = 1.0f;

        private CharacterController controller;
        private Vector3 velocity;
        private bool isCrouching;
        private bool isRunning;
        private bool inputEnabled = true;

        /// <summary>true, если Марк идёт в приседе. Читается MonsterVision (заметность) и CoverZone (под партой).</summary>
        public bool IsCrouching => isCrouching;

        /// <summary>
        /// Уровень шума персонажа: 0 — присед, 1 — ходьба, 2 — бег.
        /// Читается MonsterVision: чем выше шум, тем с большего расстояния монстр замечает Марка.
        /// </summary>
        public int NoiseLevel => isCrouching ? 0 : (isRunning ? 2 : 1);

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
        }

        private void Update()
        {
            if (!inputEnabled) return; // ввод заблокирован (текст якоря, экран поражения)

            isRunning = Input.GetKey(KeyCode.LeftShift) && !isCrouching;
            HandleCrouch();
            Move();
            ApplyGravity();
        }

        /// <summary>
        /// Переключает присед по Ctrl. Меняет высоту капсулы CharacterController,
        /// чтобы Марк пролезал под партами; уровень шума падает до нуля.
        /// </summary>
        private void HandleCrouch()
        {
            isCrouching = Input.GetKey(KeyCode.LeftControl);
            controller.height = isCrouching ? crouchHeight : standHeight;
        }

        /// <summary>
        /// Горизонтальное движение по оси X (2.5D, вид сбоку) и прыжок по Space.
        /// Скорость выбирается по состоянию: присед → ходьба → бег.
        /// </summary>
        private void Move()
        {
            float speed = isCrouching ? crouchSpeed : (isRunning ? runSpeed : walkSpeed);
            float moveX = Input.GetAxisRaw("Horizontal");
            Vector3 move = new Vector3(moveX * speed, 0f, 0f);
            controller.Move(move * Time.deltaTime);

            if (Input.GetKeyDown(KeyCode.Space) && controller.isGrounded)
            {
                velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }
        }

        /// <summary>Притягивает персонажа к земле между прыжками.</summary>
        private void ApplyGravity()
        {
            if (controller.isGrounded && velocity.y < 0f)
                velocity.y = -2f;
            velocity.y += gravity * Time.deltaTime;
            controller.Move(velocity * Time.deltaTime);
        }

        /// <summary>
        /// Блокирует или возвращает ввод игрока. Вызывается подсистемами
        /// Интерфейса (AnchorText — на время текста воспоминания)
        /// и Игрового потока (DeathHandler — при поимке).
        /// </summary>
        public void SetInputEnabled(bool enabled)
        {
            inputEnabled = enabled;
        }

        /// <summary>
        /// Мгновенно перемещает Марка в точку рестарта участка.
        /// Вызывается подсистемой Игрового потока при поимке.
        /// </summary>
        public void TeleportTo(Vector3 position)
        {
            controller.enabled = false;
            transform.position = position;
            controller.enabled = true;
        }
    }
}
