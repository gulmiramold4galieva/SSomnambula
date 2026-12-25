using System.Collections.Generic;
using UnityEngine;

// Длинные руки (пальцы) монстра-коллеги волочатся по полу, а не проваливаются сквозь него.
// Рука у этой модели такая длинная, что под полом оказывается даже запястье.
// Каждый кадр после анимации идём по цепочке костей от плеча к кончику пальцев: если сустав ушёл под пол,
// сгибаем кость так, чтобы сустав лёг на пол (пальцы тянутся за монстром).
// Вешается на объект с Animator (корень модели, Humanoid).
[RequireComponent(typeof(Animator))]
public class MonsterHandsIK : MonoBehaviour
{
    [Tooltip("На какой высоте над полом держать пальцы.")]
    [SerializeField] private float handLift = 0.3f;
    [Tooltip("Насколько выше ног монстра начинать поиск пола.")]
    [SerializeField] private float rayStartAbove = 15f;
    [Tooltip("Насколько глубоко искать пол.")]
    [SerializeField] private float rayDepth = 60f;
    [Tooltip("Рисовать в окне Scene цепочку пальцев (зелёная — после сгиба).")]
    [SerializeField] private bool debugDraw = false;

    private Animator animator;
    private readonly List<Transform> leftChain = new List<Transform>();
    private readonly List<Transform> rightChain = new List<Transform>();
    private readonly RaycastHit[] hits = new RaycastHit[8];

    private void Awake()
    {
        animator = GetComponent<Animator>();
        BuildChain(animator.GetBoneTransform(HumanBodyBones.LeftUpperArm), leftChain);
        BuildChain(animator.GetBoneTransform(HumanBodyBones.RightUpperArm), rightChain);
        if (leftChain.Count < 2 && rightChain.Count < 2)
            Debug.LogWarning("[MonsterHandsIK] Не нашла кости кистей/пальцев — скрипт ничего не будет делать.", this);
    }

    // Цепочка: плечо → локоть → запястье → пальцы (самый длинный путь по дочерним костям).
    private static void BuildChain(Transform start, List<Transform> chain)
    {
        chain.Clear();
        Transform t = start;
        while (t != null)
        {
            chain.Add(t);
            Transform next = null;
            float best = -1f;
            foreach (Transform child in t)
            {
                float len = Vector3.Distance(t.position, child.position) + LongestPath(child);
                if (len > best) { best = len; next = child; }
            }
            t = next;
        }
    }

    private static float LongestPath(Transform t)
    {
        float best = 0f;
        foreach (Transform child in t)
            best = Mathf.Max(best, Vector3.Distance(t.position, child.position) + LongestPath(child));
        return best;
    }

    // После анимации этого кадра.
    private void LateUpdate()
    {
        KeepAboveFloor(leftChain, out _);
        KeepAboveFloor(rightChain, out _);
    }

    private bool KeepAboveFloor(List<Transform> chain, out float floorY)
    {
        floorY = 0f;
        if (chain.Count < 2) return false;
        if (!FindFloor(chain[0].position, out floorY)) return false;
        float minY = floorY + handLift;
        Vector3 back = -transform.forward; // если палец висит вертикально — пусть тянется назад

        for (int i = 0; i < chain.Count - 1; i++)
        {
            Transform bone = chain[i];
            Vector3 p = bone.position;
            Vector3 c = chain[i + 1].position;
            if (c.y >= minY) continue; // этот сустав над полом

            Vector3 dir = c - p;
            float length = dir.magnitude;
            if (length < 0.0001f) continue;

            // Сколько можно опуститься: до пола, но не больше длины кости.
            float dy = Mathf.Clamp(minY - p.y, -length, 0f);
            Vector3 flat = new Vector3(dir.x, 0f, dir.z);
            if (flat.magnitude < 0.2f * length) flat = back;
            flat.Normalize();
            Vector3 newDir = flat * Mathf.Sqrt(Mathf.Max(0f, length * length - dy * dy)) + Vector3.up * dy;

            bone.rotation = Quaternion.FromToRotation(dir, newDir) * bone.rotation;
        }

        if (debugDraw)
            for (int i = 0; i < chain.Count - 1; i++)
                Debug.DrawLine(chain[i].position, chain[i + 1].position, Color.green);
        return true;
    }

    private bool FindFloor(Vector3 hand, out float floorY)
    {
        floorY = 0f;
        float startY = Mathf.Max(hand.y, transform.position.y) + rayStartAbove;
        Vector3 start = new Vector3(hand.x, startY, hand.z);
        float length = startY - transform.position.y + rayDepth;
        int count = Physics.RaycastNonAlloc(start, Vector3.down, hits, length, ~0, QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        bool found = false;
        for (int i = 0; i < count; i++)
        {
            Transform t = hits[i].transform;
            if (t.IsChildOf(transform) || t.CompareTag("Player"))
                continue; // сам монстр и Марк — не пол
            // Пол ищем около ног монстра, а не на столе/шкафу высоко над ними.
            if (hits[i].point.y > transform.position.y + 3f)
                continue;
            if (hits[i].distance < best)
            {
                best = hits[i].distance;
                floorY = hits[i].point.y;
                found = true;
            }
        }
        return found;
    }
}
