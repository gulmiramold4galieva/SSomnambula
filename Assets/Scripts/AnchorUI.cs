using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Экран для якорей: подсказка «[E] Взять…», белая вспышка и текст воспоминания.
// Создаёт свой Canvas сам при первом обращении — в сцену ничего добавлять не нужно.
// Оформление (шрифт, размеры, цвета) собрано в Build() — его легко поменять в одном месте.
public class AnchorUI : MonoBehaviour
{
    private static AnchorUI instance;

    public static bool HasInstance => instance != null;

    public static AnchorUI Instance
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

    private const float FlashInTime = 0.08f;
    private const float FlashOutTime = 0.7f;
    private const float FlashMaxAlpha = 0.9f;

    private Text promptText;
    private Image flashImage;
    private GameObject messagePanel;
    private Text messageText;
    private Text messageHintText;
    private Object promptOwner;
    private Coroutine flashRoutine;

    private static AnchorUI Create()
    {
        var root = new GameObject("AnchorUI (создаётся автоматически)");
        var ui = root.AddComponent<AnchorUI>();
        ui.Build();
        return ui;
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
        canvas.sortingOrder = 50; // поверх игры

        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // Встроенный шрифт Unity — в нём есть русские буквы.
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // Белая вспышка на весь экран.
        flashImage = CreateImage("Flash", transform, new Color(1f, 1f, 1f, 0f));
        Stretch(flashImage.rectTransform);

        // Подсказка внизу экрана.
        promptText = CreateText("Prompt", transform, font, 36, FontStyle.Normal);
        SetRect(promptText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(900f, 60f));
        promptText.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.8f);
        promptText.gameObject.SetActive(false);

        // Панель с текстом воспоминания по центру.
        Image panel = CreateImage("MessagePanel", transform, new Color(0f, 0f, 0f, 0.75f));
        SetRect(panel.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1400f, 320f));
        messagePanel = panel.gameObject;

        messageText = CreateText("Message", panel.transform, font, 44, FontStyle.Italic);
        SetRect(messageText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 25f), new Vector2(1300f, 220f));

        messageHintText = CreateText("Hint", panel.transform, font, 26, FontStyle.Normal);
        messageHintText.color = new Color(1f, 1f, 1f, 0.6f);
        SetRect(messageHintText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(600f, 40f));

        messagePanel.SetActive(false);
    }

    public void ShowPrompt(Object owner, string text)
    {
        promptOwner = owner;
        promptText.text = text;
        promptText.gameObject.SetActive(true);
    }

    // Прячет подсказку, только если её показывал этот же объект (чтобы якоря не мешали друг другу).
    public void HidePrompt(Object owner)
    {
        if (promptOwner != owner)
            return;
        promptOwner = null;
        promptText.gameObject.SetActive(false);
    }

    // Подсказку сейчас показывает кто-то другой (например, якорь рядом с укрытием).
    public bool IsPromptShownByOther(Object owner)
    {
        return promptOwner != null && promptOwner != owner && promptText.gameObject.activeSelf;
    }

    public void ShowMessage(string message, string hint)
    {
        messageText.text = message;
        messageHintText.text = hint;
        messagePanel.SetActive(true);
    }

    public void HideMessage()
    {
        messagePanel.SetActive(false);
    }

    public void Flash()
    {
        if (flashRoutine != null)
            StopCoroutine(flashRoutine);
        flashRoutine = StartCoroutine(FlashRoutine());
    }

    private IEnumerator FlashRoutine()
    {
        yield return FadeFlash(0f, FlashMaxAlpha, FlashInTime);
        yield return FadeFlash(FlashMaxAlpha, 0f, FlashOutTime);
        flashRoutine = null;
    }

    private IEnumerator FadeFlash(float from, float to, float duration)
    {
        Color c = flashImage.color;
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            c.a = Mathf.Lerp(from, to, t / duration);
            flashImage.color = c;
            yield return null;
        }
        c.a = to;
        flashImage.color = c;
    }

    // ---- Вспомогательные методы для сборки интерфейса из кода ----

    private static Image CreateImage(string name, Transform parent, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static Text CreateText(string name, Transform parent, Font font, int size, FontStyle style)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var text = go.GetComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = Color.white;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return text;
    }

    private static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static void SetRect(RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, anchor.y);
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }
}
