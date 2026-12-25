using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Финал: Марк берёт дневник в школе → экран заливает белым → Марк в нормальной спальне →
// белый свет угасает → игрок осматривается → снова белый экран → титры (текст из сценария) →
// сигнал Finished → экран Леры End («СОН ЗАВЕРШЁН»).
// Сцена End открывается сама; сигнал Finished оставлен на случай, если понадобится.
// Белый экран ScreenFader — sortingOrder 100, титры — 110.
public class FinalSequence : MonoBehaviour
{
    // Титры показаны — пора показывать конечный экран.
    public static event Action Finished;
    // Финал начался (дневник взят) — например, чтобы затих гул.
    public static event Action Started;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Finished = null;
        Started = null;
    }

    [Header("Куда перенести Марка (нормальная спальня)")]
    [SerializeField] private Transform spawnPoint;

    [Header("Переход «Растворение» (школа → белый экран)")]
    [SerializeField] private float dimTime = 1f;          // свет немного гаснет
    [SerializeField, Range(0f, 1f)] private float dimAmount = 0.5f;
    [SerializeField] private float whiteFadeTime = 2.5f;  // экран заливает белым
    [SerializeField] private float whiteHoldTime = 2f;

    [Header("Нормальная комната")]
    [SerializeField] private float revealTime = 3f;       // белый свет угасает
    [SerializeField] private float exploreTime = 20f;     // сколько секунд можно осмотреться

    [Header("Титры")]
    [SerializeField] private float creditsWhiteTime = 3f;
    [SerializeField] private float titleFadeTime = 2f;
    [SerializeField] private float lineDelay = 1.5f;
    [SerializeField] private float creditsHoldTime = 4f;  // сколько титры висят до экрана End
    [Tooltip("После титров открыть экран Леры «СОН ЗАВЕРШЁН» (сцена End).")]
    [SerializeField] private bool loadEndScene = true;
    [SerializeField] private string title = "Сомнамбула";
    [SerializeField] private string[] lines =
    {
        "Самый важный дедлайн — это твоя жизнь.",
        "Не забывай останавливаться, чтобы понять, куда ты бежишь."
    };

    private bool started;

    private void OnEnable() => Anchor.Collected += OnAnchorCollected;
    private void OnDisable() => Anchor.Collected -= OnAnchorCollected;

    private void OnAnchorCollected(Anchor anchor)
    {
        if (started || anchor.Type != AnchorType.Diary)
            return;
        started = true;
        StartCoroutine(FinalRoutine());
    }

    // Для проверки в Play Mode: правый клик по заголовку компонента в Inspector.
    [ContextMenu("Проверка: запустить финал")]
    private void DebugStart()
    {
        if (started) return;
        started = true;
        StartCoroutine(FinalRoutine());
    }

    private IEnumerator FinalRoutine()
    {
        var movement = FindAnyObjectByType<MarkMovement>();
        var climb = movement != null ? movement.GetComponent<MarkClimb>() : null;
        var controller = movement != null ? movement.GetComponent<CharacterController>() : null;

        if (climb != null) climb.CancelClimb();
        if (movement != null) movement.SetControlEnabled(false);
        Started?.Invoke();

        // Монстры больше не нужны: выключаем, чтобы никто не поймал Марка во время финала.
        foreach (var monster in FindObjectsByType<MonsterBehaviour>(FindObjectsSortMode.None))
            monster.enabled = false;

        ScreenFader fader = ScreenFader.Instance;

        // 1. Свет гаснет… 2. …и экран заливает белым.
        yield return FadeTo(fader, Color.black, dimAmount, dimTime);
        yield return fader.FadeOut(Color.white, whiteFadeTime);
        yield return new WaitForSecondsRealtime(whiteHoldTime * 0.5f);

        // 3. Переносим Марка, пока экран белый.
        if (movement != null && spawnPoint != null)
        {
            if (controller != null) controller.enabled = false;
            movement.transform.SetPositionAndRotation(spawnPoint.position, spawnPoint.rotation);
            if (controller != null) controller.enabled = true;
            movement.ResetMotion();

            var cam = FindAnyObjectByType<CameraFollow2_5D>();
            if (cam != null && cam.target != null)
                cam.SnapToTarget();
        }
        else
        {
            Debug.LogWarning("[FinalSequence] Не задан Spawn Point или не найден Марк.", this);
        }

        yield return new WaitForSecondsRealtime(whiteHoldTime * 0.5f);

        // 4. Белый свет угасает — светлая комната.
        yield return fader.FadeIn(revealTime);
        if (movement != null) movement.SetControlEnabled(true);

        yield return new WaitForSecondsRealtime(exploreTime);

        // 5. Белый экран и титры.
        if (movement != null) movement.SetControlEnabled(false);
        yield return fader.FadeOut(Color.white, creditsWhiteTime);
        yield return ShowCredits();
        yield return new WaitForSecondsRealtime(creditsHoldTime);

        // 6. Дальше — конечный экран Леры.
        Debug.Log("[FinalSequence] Титры показаны — сигнал Finished.", this);
        Finished?.Invoke();

        // 7. Экран Леры «СОН ЗАВЕРШЁН» (кнопки «Играть снова» и «В меню»).
        if (loadEndScene && Application.CanStreamedLevelBeLoaded(GameProgress.EndSceneName))
            UnityEngine.SceneManagement.SceneManager.LoadScene(GameProgress.EndSceneName);
    }

    // Частичное затемнение (свет «гаснет», но не до конца).
    private IEnumerator FadeTo(ScreenFader fader, Color color, float alpha, float duration)
    {
        // FadeOut ведёт до полной заливки, поэтому останавливаемся на нужной доле.
        var routine = fader.FadeOut(color, duration / Mathf.Max(alpha, 0.01f));
        float t = 0f;
        while (t < duration && routine.MoveNext())
        {
            t += Time.unscaledDeltaTime;
            yield return routine.Current;
        }
    }

    private IEnumerator ShowCredits()
    {
        var root = new GameObject("Credits (создаётся автоматически)");
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 110; // поверх белого экрана (у ScreenFader 100)
        var scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var titleGroup = CreateText(root.transform, font, title, 96, FontStyle.Bold, 120f);
        yield return Fade(titleGroup, titleFadeTime);

        float y = -40f;
        foreach (string line in lines)
        {
            yield return new WaitForSecondsRealtime(lineDelay);
            var group = CreateText(root.transform, font, line, 44, FontStyle.Italic, y);
            yield return Fade(group, titleFadeTime);
            y -= 80f;
        }
    }

    private static CanvasGroup CreateText(Transform parent, Font font, string text, int size, FontStyle style, float y)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(CanvasGroup), typeof(Text));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = new Vector2(0f, 0.5f);
        rt.anchorMax = new Vector2(1f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, y);
        rt.sizeDelta = new Vector2(-200f, size * 2f);

        var t = go.GetComponent<Text>();
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.fontStyle = style;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = new Color(0.1f, 0.1f, 0.1f);
        t.raycastTarget = false;

        var group = go.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        return group;
    }

    private static IEnumerator Fade(CanvasGroup group, float duration)
    {
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            group.alpha = t / duration;
            yield return null;
        }
        group.alpha = 1f;
    }
}
