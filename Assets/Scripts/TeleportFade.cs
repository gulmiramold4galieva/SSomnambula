using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class TeleportFade : MonoBehaviour
{
    public Image fadeImage;
    public Transform player;
    public float fadeOutDuration = 0.7f;   // время затемнения
    public float blackHold = 0.3f;         // пауза на чёрном экране
    public float fadeInDuration = 0.7f;    // время появления

    public void TeleportTo(Transform target)
    {
        StartCoroutine(TeleportRoutine(target));
    }

    IEnumerator TeleportRoutine(Transform target)
    {
        // 1. Затемняем
        yield return Fade(0f, 1f, fadeOutDuration);

        // 2. Держим чёрный экран (несколько кадров + пауза)
        yield return new WaitForSeconds(blackHold);
        yield return new WaitForEndOfFrame();

        // 3. Перемещаем игрока
        player.position = target.position;
        var cam = FindAnyObjectByType<CameraFollow2_5D>(); // или как называется ваш скрипт
        if (cam != null) cam.SnapToTarget();
        // Если у игрока есть Rigidbody — сбросьте скорость:
        var rb = player.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        // 4. Ждём, чтобы камера/физика обновились, ПОКА экран чёрный
        yield return null;
        yield return new WaitForEndOfFrame();

        // 5. Плавно открываем
        yield return Fade(1f, 0f, fadeInDuration);
    }

    IEnumerator Fade(float from, float to, float duration)
    {
        float t = 0f;
        Color c = fadeImage.color;
        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            c.a = Mathf.Lerp(from, to, t);
            fadeImage.color = c;
            yield return null;
        }
        c.a = to;
        fadeImage.color = c;
    }
}