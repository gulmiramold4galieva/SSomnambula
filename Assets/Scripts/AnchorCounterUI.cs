using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Счётчик якорей: три ромба сверху по центру (фоторамка, чашка, дневник).
// Тусклый ромб — якорь не найден, тёплый светящийся — собран.
// Показывается ненадолго: когда Марк получает управление, после подбора якоря и пока зажат Tab.
// На финале исчезает. Создаётся сам в игровой сцене — в сцену ничего добавлять не нужно.
public class AnchorCounterUI : MonoBehaviour
{
    private const float ShowTime = 4f;      // сколько секунд виден после подбора
    private const float FadeSpeed = 3f;     // скорость появления / исчезновения
    private const KeyCode ShowKey = KeyCode.Tab;

    private static readonly Color DimFill = new Color(1f, 1f, 1f, 0.12f);
    private static readonly Color DimOutline = new Color(1f, 1f, 1f, 0.45f);
    private static readonly Color LitFill = new Color(1f, 0.83f, 0.52f, 1f);
    private static readonly Color LitGlow = new Color(1f, 0.75f, 0.4f, 0.22f);

    private CanvasGroup group;
    private readonly Image[] fills = new Image[Anchor.TotalAnchors];
    private readonly Image[] glows = new Image[Anchor.TotalAnchors];
    private readonly RectTransform[] diamonds = new RectTransform[Anchor.TotalAnchors];
    private readonly float[] pulse = new float[Anchor.TotalAnchors];

    private float showTimer;
    private bool finalStarted;
    private bool shownOnStart;
    private MarkMovement movement;

    // ---------- Появление в игровой сцене ----------

    private static AnchorCounterUI instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => instance = null;

    // Первая сцена при нажатии Play.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void OnFirstSceneLoaded()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        CreateIfGameScene(SceneManager.GetActiveScene());
    }

    // Следующие загрузки (меню → игра, «Попробовать снова»).
    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => CreateIfGameScene(scene);

    private static void CreateIfGameScene(Scene scene)
    {
        if (scene.name != GameProgress.GameSceneName || instance != null)
            return;
        var go = new GameObject("AnchorCounterUI (создаётся автоматически)");
        instance = go.AddComponent<AnchorCounterUI>();
        instance.Build();
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    private void OnEnable()
    {
        Anchor.Collected += OnAnchorCollected;
        FinalSequence.Started += OnFinalStarted;
    }

    private void OnDisable()
    {
        Anchor.Collected -= OnAnchorCollected;
        FinalSequence.Started -= OnFinalStarted;
    }

    private void Start()
    {
        movement = FindAnyObjectByType<MarkMovement>();
        Refresh();
    }

    // ---------- Логика ----------

    private void OnAnchorCollected(Anchor anchor)
    {
        Refresh();
        pulse[(int)anchor.Type] = 1f; // ромб вспыхивает
        showTimer = ShowTime;
    }

    private void OnFinalStarted() => finalStarted = true;

    private void Refresh()
    {
        for (int i = 0; i < Anchor.TotalAnchors; i++)
        {
            bool lit = GameProgress.IsAnchorCollected((AnchorType)i);
            fills[i].color = lit ? LitFill : DimFill;
            glows[i].color = lit ? LitGlow : Color.clear;
        }
    }

    private void Update()
    {
        // Первый раз, когда Марк получил управление (после интро), — показать, сколько всего якорей.
        if (!shownOnStart && movement != null && movement.IsControlEnabled)
        {
            shownOnStart = true;
            showTimer = ShowTime;
        }

        showTimer -= Time.deltaTime;
        bool visible = !finalStarted && (showTimer > 0f || Input.GetKey(ShowKey));
        group.alpha = Mathf.MoveTowards(group.alpha, visible ? 1f : 0f, FadeSpeed * Time.deltaTime);

        for (int i = 0; i < Anchor.TotalAnchors; i++)
        {
            pulse[i] = Mathf.MoveTowards(pulse[i], 0f, Time.deltaTime * 1.5f);
            float s = 1f + 0.6f * pulse[i] * pulse[i];
            diamonds[i].localScale = new Vector3(s, s, 1f);
        }
    }

    // ---------- Сборка интерфейса из кода ----------

    private void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40; // под текстом якорей (50) и под затемнением (100)

        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var row = new GameObject("Diamonds", typeof(RectTransform), typeof(CanvasGroup));
        row.transform.SetParent(transform, false);
        var rowRt = (RectTransform)row.transform;
        rowRt.anchorMin = rowRt.anchorMax = new Vector2(0.5f, 1f);
        rowRt.pivot = new Vector2(0.5f, 1f);
        rowRt.anchoredPosition = new Vector2(0f, -50f);
        rowRt.sizeDelta = new Vector2(240f, 60f);
        group = row.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        const float spacing = 70f;
        for (int i = 0; i < Anchor.TotalAnchors; i++)
        {
            var d = new GameObject("Diamond_" + (AnchorType)i, typeof(RectTransform));
            d.transform.SetParent(row.transform, false);
            var rt = (RectTransform)d.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2((i - 1) * spacing, 0f);
            rt.sizeDelta = Vector2.zero;
            diamonds[i] = rt;

            glows[i] = Square("Glow", d.transform, 44f, Color.clear);
            fills[i] = Square("Fill", d.transform, 22f, DimFill);
            var outline = fills[i].gameObject.AddComponent<Outline>();
            outline.effectColor = DimOutline;
            outline.effectDistance = new Vector2(1.5f, 1.5f);
        }
    }

    // Квадрат, повёрнутый на 45° — ромб.
    private static Image Square(string name, Transform parent, float size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(size, size);
        rt.localRotation = Quaternion.Euler(0f, 0f, 45f);
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }
}
