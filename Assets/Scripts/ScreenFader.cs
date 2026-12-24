using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Затемнение экрана (чёрное или белое) для смерти, финала и интро.
// Создаёт свой Canvas сам при первом обращении — в сцену ничего добавлять не нужно.
// Это отдельная система: затемнение лифтов (TeleportFade, Гульмира) не затрагивается.
public class ScreenFader : MonoBehaviour
{
    private static ScreenFader instance;

    public static bool HasInstance => instance != null;

    public static ScreenFader Instance
    {
        get
        {
            if (instance == null)
                instance = Create();
            return instance;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => instance = null;

    private Image image;

    private static ScreenFader Create()
    {
        var root = new GameObject("ScreenFader (создаётся автоматически)");
        var fader = root.AddComponent<ScreenFader>();
        fader.Build();
        return fader;
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    private void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100; // поверх игры и текста якорей

        var go = new GameObject("Fade", typeof(RectTransform), typeof(Image));
        go.transform.SetParent(transform, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        image = go.GetComponent<Image>();
        image.color = new Color(0f, 0f, 0f, 0f);
        image.raycastTarget = false;
    }

    // Экран плавно заливается цветом (чёрным, белым…).
    public IEnumerator FadeOut(Color color, float duration)
    {
        Color c = new Color(color.r, color.g, color.b, image.color.a);
        yield return FadeAlpha(c, 1f, duration);
    }

    // Экран плавно открывается.
    public IEnumerator FadeIn(float duration)
    {
        yield return FadeAlpha(image.color, 0f, duration);
    }

    // Сразу залить экран цветом (например, чёрный экран в начале интро).
    public void SetColor(Color color)
    {
        image.color = new Color(color.r, color.g, color.b, 1f);
    }

    private IEnumerator FadeAlpha(Color c, float to, float duration)
    {
        float from = c.a;
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            c.a = Mathf.Lerp(from, to, t / duration);
            image.color = c;
            yield return null;
        }
        c.a = to;
        image.color = c;
    }
}
