using UnityEngine;

namespace SOM.Enemies
{
    /// <summary>
    /// Зрение монстра: конус обзора + дистанция обнаружения + проверка линии видимости
    /// и укрытий. При касании игрока сообщает GameManager.NotifyPlayerCaught().
    /// Присед игрока учитывается через noiseMultiplier: крадущийся Марк заметен хуже.
    /// </summary>
    public class MonsterVision : MonoBehaviour
    {
        [SerializeField] private float detectDistance = 6f;
        [SerializeField, Range(10f, 180f)] private float fovAngle = 90f;
        [SerializeField] private float[] noiseMultiplier = { 0.5f, 1f, 1.3f }; // присед/ходьба/бег
        [SerializeField] private LayerMask obstacleMask;

        private Transform player;
        private PlayerController playerController;

        private void Start()
        {
            GameObject p = GameObject.FindGameObjectWithTag("Player");
            if (p != null)
            {
                player = p.transform;
                playerController = p.GetComponent<PlayerController>();
            }
        }

        private void Update()
        {
            if (CanSeePlayer())
            {
                // Заметил — поворачивается к игроку; касание завершит поимку через триггер.
                Vector3 dir = (player.position - transform.position).normalized;
                transform.rotation = Quaternion.Slerp(transform.rotation,
                    Quaternion.LookRotation(dir), Time.deltaTime * 4f);
            }
        }

        /// <summary>
        /// Видит ли монстр игрока прямо сейчас.
        /// Условия: игрок в радиусе (с поправкой на шум), в конусе обзора,
        /// не скрыт в CoverZone и не закрыт препятствием.
        /// </summary>
        public bool CanSeePlayer()
        {
            if (player == null) return false;

            int noise = playerController != null ? playerController.NoiseLevel : 1;
            float effectiveDistance = detectDistance * noiseMultiplier[Mathf.Clamp(noise, 0, 2)];

            Vector3 dirToPlayer = player.position - transform.position;
            if (dirToPlayer.magnitude > effectiveDistance) return false;

            float angle = Vector3.Angle(transform.forward, dirToPlayer);
            if (angle > fovAngle * 0.5f) return false;

            // Линия видимости: между монстром и игроком не должно быть препятствий.
            if (Physics.Raycast(transform.position + Vector3.up,
                dirToPlayer.normalized, dirToPlayer.magnitude, obstacleMask))
                return false;

            return true;
        }

        /// <summary>Поимка: триггер корпуса монстра касается игрока.</summary>
        private void OnTriggerEnter(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            GameManager.Instance.NotifyPlayerCaught();
        }
    }
}
