using System.Collections;
using UnityEngine;

// Интро по сценарию: чёрный экран, тиканье часов, гул → экран медленно проявляется →
// (гул остаётся на всю игру и затихает в начале финала)
// Марк растерян → игрок получает управление.
// Звуки: если поля Tick Clip / Hum Clip пустые — тиканье и гул генерируются прямо в коде.
// Найдёте настоящие звуки — просто перетащите их в эти поля.
public class IntroSequence : MonoBehaviour
{
    [Tooltip("Запускать интро сразу при старте сцены. Если потом будет главное меню — выключить и вызывать Play().")]
    [SerializeField] private bool playOnStart = true;

    [Header("Время")]
    [SerializeField] private float blackTime = 3f;      // сколько держится чёрный экран
    [SerializeField] private float revealTime = 4f;     // экран медленно проявляется
    [SerializeField] private float lostTime = 1f;       // Марк «растерян» — пауза до управления

    [Header("Звук")]
    [SerializeField] private AudioClip tickClip;
    [SerializeField] private AudioClip humClip;
    [SerializeField, Range(0f, 1f)] private float tickVolume = 0.5f;
    [SerializeField, Range(0f, 1f)] private float humVolume = 0.9f;
    [SerializeField] private float soundFadeOutTime = 5f; // тиканье затихает после того, как экран проявился
    [SerializeField] private float humFinalFadeTime = 3.5f; // гул затихает в финале, пока экран белеет

    private bool played;
    private AudioSource hum; // гул играет всю игру

    private void Start()
    {
        if (playOnStart)
            Play();
    }

    public void Play()
    {
        if (played) return;
        played = true;
        StartCoroutine(IntroRoutine());
    }

    private IEnumerator IntroRoutine()
    {
        var movement = FindAnyObjectByType<MarkMovement>();
        if (movement != null) movement.SetControlEnabled(false);

        ScreenFader fader = ScreenFader.Instance;
        fader.SetColor(Color.black);

        // «Попробовать снова» после смерти: без интро — только гул и быстрое проявление экрана.
        if (GameProgress.IsRetryLoad)
        {
            hum = CreateSource("Intro_Hum", humClip != null ? humClip : MakeHumClip(), 0f);
            StartCoroutine(FadeVolume(hum, humVolume, 1f));
            yield return new WaitForSecondsRealtime(0.3f);
            yield return fader.FadeIn(1f);
            if (movement != null) movement.SetControlEnabled(true);
            yield break;
        }

        AudioSource tick = CreateSource("Intro_Tick", tickClip != null ? tickClip : MakeTickClip(), tickVolume);
        hum = CreateSource("Intro_Hum", humClip != null ? humClip : MakeHumClip(), 0f);
        StartCoroutine(FadeVolume(hum, humVolume, 1.5f));

        // 1. Чёрный экран, тиканье и гул.
        yield return new WaitForSecondsRealtime(blackTime);

        // 2. Экран медленно проявляется.
        yield return fader.FadeIn(revealTime);

        // 3. Марк растерян… 4. …игрок получает управление.
        yield return new WaitForSecondsRealtime(lostTime);
        if (movement != null) movement.SetControlEnabled(true);

        // Тиканье затихает, гул остаётся на всю игру (до финала).
        yield return FadeVolume(tick, 0f, soundFadeOutTime);
        Destroy(tick.gameObject);
    }

    // Финал: экран заливает белым — гул плавно затихает.
    private void OnEnable() => FinalSequence.Started += OnFinalStarted;
    private void OnDisable() => FinalSequence.Started -= OnFinalStarted;

    private void OnFinalStarted()
    {
        if (hum != null)
            StartCoroutine(FadeOutAndDestroy(hum, humFinalFadeTime));
    }

    private static IEnumerator FadeOutAndDestroy(AudioSource src, float duration)
    {
        yield return FadeVolume(src, 0f, duration);
        if (src != null) Destroy(src.gameObject);
    }

    private AudioSource CreateSource(string name, AudioClip clip, float volume)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform, false);
        var src = go.AddComponent<AudioSource>();
        src.clip = clip;
        src.loop = true;
        src.spatialBlend = 0f; // обычный (не объёмный) звук
        src.volume = volume;
        src.playOnAwake = false;
        src.Play();
        return src;
    }

    private static IEnumerator FadeVolume(AudioSource src, float to, float duration)
    {
        float from = src.volume;
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            src.volume = Mathf.Lerp(from, to, t / duration);
            yield return null;
        }
        src.volume = to;
    }

    // ---------- Генерация звуков ----------

    private const int SampleRate = 44100;

    // Тиканье часов: «тик» и «так» раз в секунду (петля 2 секунды).
    private static AudioClip MakeTickClip()
    {
        int length = SampleRate * 2;
        float[] data = new float[length];
        var rnd = new System.Random(7);
        AddClick(data, 0, 2600f, 1f, rnd);              // тик
        AddClick(data, SampleRate, 1900f, 0.8f, rnd);   // так (чуть ниже и тише)

        var clip = AudioClip.Create("Intro_Tick (generated)", length, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static void AddClick(float[] data, int start, float freq, float amp, System.Random rnd)
    {
        int len = (int)(SampleRate * 0.05f); // 50 мс
        for (int i = 0; i < len && start + i < data.Length; i++)
        {
            float t = (float)i / SampleRate;
            float noise = (float)(rnd.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 900f);   // щелчок
            float ring = Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Exp(-t * 120f);      // звон механизма
            float body = Mathf.Sin(2f * Mathf.PI * 600f * t) * Mathf.Exp(-t * 200f) * 0.5f; // корпус
            data[start + i] += amp * (0.5f * noise + 0.35f * ring + 0.3f * body);
        }
    }

    // Низкий гул (петля 8 секунд, частоты подобраны так, чтобы петля была без щелчка).
    private static AudioClip MakeHumClip()
    {
        const float loop = 8f;
        int length = (int)(SampleRate * loop);
        float[] data = new float[length];
        for (int i = 0; i < length; i++)
        {
            float t = (float)i / SampleRate;
            float swell = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * 0.25f * t);     // медленно «дышит»
            float s = 0.55f * Mathf.Sin(2f * Mathf.PI * 55f * t)
                    + 0.25f * Mathf.Sin(2f * Mathf.PI * 110f * t + 0.6f)
                    + 0.15f * Mathf.Sin(2f * Mathf.PI * 82.5f * t + 1.3f)
                    + 0.06f * Mathf.Sin(2f * Mathf.PI * 165f * t + 2.1f);
            data[i] = 0.8f * swell * s;
        }
        var clip = AudioClip.Create("Intro_Hum (generated)", length, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
