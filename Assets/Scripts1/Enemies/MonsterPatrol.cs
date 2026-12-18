using UnityEngine;
using UnityEngine.AI;

namespace SOM.Enemies
{
    /// <summary>
    /// Патрулирование монстра по точкам маршрута (NavMesh).
    /// Подписан на событие NoiseHandler.OnNoise: услышав шум ксерокса,
    /// монстр прерывает патруль и идёт проверять источник шума.
    /// Коллега и Учитель — два экземпляра этого класса с разными настройками.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class MonsterPatrol : MonoBehaviour
    {
        [SerializeField] private Transform[] patrolPoints;
        [SerializeField] private float patrolSpeed = 1.4f;
        [SerializeField] private float noiseCheckSpeed = 2.2f;
        [SerializeField] private float waitAtPoint = 1.5f;

        private NavMeshAgent agent;
        private int currentIndex;
        private float waitTimer;
        private bool investigatingNoise;

        private void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            agent.speed = patrolSpeed;
        }

        private void OnEnable()
        {
            NoiseHandler.OnNoise += GoToNoise;
        }

        private void OnDisable()
        {
            NoiseHandler.OnNoise -= GoToNoise;
        }

        private void Update()
        {
            if (investigatingNoise)
            {
                // Дошли до источника шума — постояли и вернулись к патрулю.
                if (!agent.pathPending && agent.remainingDistance <= 0.3f)
                {
                    waitTimer += Time.deltaTime;
                    if (waitTimer >= waitAtPoint)
                    {
                        investigatingNoise = false;
                        waitTimer = 0f;
                        agent.speed = patrolSpeed;
                        MoveToNextPatrolPoint();
                    }
                }
                return;
            }

            if (!agent.pathPending && agent.remainingDistance <= 0.3f)
            {
                waitTimer += Time.deltaTime;
                if (waitTimer >= waitAtPoint)
                {
                    waitTimer = 0f;
                    MoveToNextPatrolPoint();
                }
            }
        }

        /// <summary>Переключает монстра на источник шума (вызывается NoiseHandler.Emit).</summary>
        /// <param name="position">Мировая позиция источника шума.</param>
        public void GoToNoise(Vector3 position)
        {
            investigatingNoise = true;
            waitTimer = 0f;
            agent.speed = noiseCheckSpeed;
            agent.SetDestination(position);
        }

        private void MoveToNextPatrolPoint()
        {
            if (patrolPoints == null || patrolPoints.Length == 0) return;
            currentIndex = (currentIndex + 1) % patrolPoints.Length;
            agent.SetDestination(patrolPoints[currentIndex].position);
        }
    }
}
