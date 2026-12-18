using UnityEngine;

namespace SOM.Player
{
    /// <summary>Забирание на мебель: кресло → комод, ящики → стол.</summary>
    public class ClimbController : MonoBehaviour
    {
        [SerializeField] private float climbDuration = 0.8f;
        [SerializeField] private ClimbPoint[] climbPoints;

        private PlayerController player;
        private bool climbing;

        private void Awake() => player = GetComponent<PlayerController>();

        private void Update()
        {
            if (climbing || !Input.GetKeyDown(KeyCode.E)) return;

            ClimbPoint point = FindNearestPoint();
            if (point != null) StartCoroutine(Climb(point));
        }

        private ClimbPoint FindNearestPoint()
        {
            ClimbPoint best = null;
            float bestDist = float.MaxValue;
            foreach (var p in climbPoints)
            {
                float d = Vector3.Distance(transform.position, p.transform.position);
                if (d < p.ActivationRadius && d < bestDist) { best = p; bestDist = d; }
            }
            return best;
        }

        private System.Collections.IEnumerator Climb(ClimbPoint point)
        {
            climbing = true;
            player.SetInputEnabled(false);

            Vector3 start = transform.position;
            Vector3 top = point.TopPoint.position;
            float t = 0f;

            while (t < 1f)
            {
                t += Time.deltaTime / climbDuration;
                transform.position = Vector3.Lerp(start, top, t);
                yield return null;
            }

            player.SetInputEnabled(true);
            climbing = false;
        }
    }
}
