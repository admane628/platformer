using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Vie de l'interface : expiration des bulles, textes flottants, flash rouge et zone sûre.</summary>
public partial class HudController
{
    struct Queued { public string Text; public float Seconds; public float NotBefore; public int Priority; }

    class FloatingText { public Text Text; public RectTransform Rect; public float Age = 99f; public float Offset; }

    const int FloatCount = 8;
    const float FloatLife = 0.9f;
    const float FloatRise = 110f;     // pixels de canvas parcourus pendant la vie du texte

    readonly List<Queued> pending = new List<Queued>();
    int bubblePriority;
    float lastFloatTime = -10f, lastFloatOffset;
    readonly FloatingText[] floating = new FloatingText[FloatCount];
    int nextFloating;
    float bubbleUntil, bannerUntil;
    Image flash;
    Camera worldCamera;
    Rect shownSafeArea;
    int shownWidth, shownHeight;

    void BuildEffects()
    {
        flash = Panel("Flash", effects, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Color.clear);
        Stretch(flash.rectTransform);
        flash.gameObject.SetActive(false);

        for (int i = 0; i < FloatCount; i++)
        {
            Text text = Label("Flottant" + i, effects, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(260f, 70f), 48, TextAnchor.MiddleCenter);
            Outline outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            outline.effectDistance = new Vector2(2f, -2f);
            text.gameObject.SetActive(false);
            floating[i] = new FloatingText { Text = text, Rect = text.rectTransform };
        }
    }

    void ClearEffects()
    {
        flash.gameObject.SetActive(false);
        foreach (FloatingText f in floating)
        {
            f.Age = 99f;
            f.Text.gameObject.SetActive(false);
        }
    }

    /// <summary>Texte qui s'élève au-dessus d'un point du monde : « +8 », « −12 »…</summary>
    public void FloatText(string message, Color color, Vector3 worldPosition)
    {
        if (worldCamera == null) worldCamera = Camera.main;
        if (worldCamera == null) return;
        Vector3 view = worldCamera.WorldToViewportPoint(worldPosition);
        FloatingText f = floating[nextFloating];
        nextFloating = (nextFloating + 1) % FloatCount;
        f.Age = 0f;
        // des prises rapprochées s'empilent au lieu de se superposer
        f.Offset = Time.time - lastFloatTime < 0.7f && lastFloatOffset < 160f ? lastFloatOffset + 54f : 0f;
        lastFloatTime = Time.time;
        lastFloatOffset = f.Offset;
        f.Text.text = message;
        f.Text.color = color;
        f.Rect.anchorMin = f.Rect.anchorMax = new Vector2(view.x, view.y);
        f.Rect.anchoredPosition = new Vector2(0f, f.Offset);
        f.Text.gameObject.SetActive(true);
    }

    /// <summary>Voile coloré plein écran qui s'estompe (vague de microbes subie).</summary>
    public void Flash(Color color)
    {
        flash.color = color;
        flash.gameObject.SetActive(true);
    }

    void Update()
    {
        if (root == null) return;
        WatchSafeArea();
        float dt = Time.deltaTime;

        for (int i = 0; i < FloatCount; i++)
        {
            FloatingText f = floating[i];
            if (f.Age > FloatLife) continue;
            f.Age += dt;
            if (f.Age > FloatLife) { f.Text.gameObject.SetActive(false); continue; }
            float t = f.Age / FloatLife;
            f.Rect.anchoredPosition = new Vector2(0f, f.Offset + FloatRise * (1f - (1f - t) * (1f - t)));
            Color c = f.Text.color;
            c.a = t < 0.6f ? 1f : (1f - t) / 0.4f;
            f.Text.color = c;
        }

        if (flash.gameObject.activeSelf)
        {
            Color c = flash.color;
            c.a -= dt * 1.1f;
            if (c.a <= 0f) flash.gameObject.SetActive(false);
            else flash.color = c;
        }

        if (banner.activeSelf && Time.time > bannerUntil) banner.SetActive(false);
        if (bubble.activeSelf && Time.time > bubbleUntil) bubble.SetActive(false);
        if (!bubble.activeSelf && pending.Count > 0) ShowNextPending();
    }

    // Le message en attente de plus haute priorité (à priorité égale : le plus ancien) passe quand la bulle est libre.
    void ShowNextPending()
    {
        int best = -1;
        for (int i = 0; i < pending.Count; i++)
            if (Time.time >= pending[i].NotBefore && (best < 0 || pending[i].Priority > pending[best].Priority)) best = i;
        if (best < 0) return;
        Queued next = pending[best];
        pending.RemoveAt(best);
        ShowBubble(next.Text, next.Seconds, next.Priority);
    }

    // La zone sûre change à la rotation de l'écran (paysage gauche / droite) et à chaque changement de résolution.
    void WatchSafeArea()
    {
        if (Screen.safeArea != shownSafeArea || Screen.width != shownWidth || Screen.height != shownHeight) FitSafeArea();
    }

    void FitSafeArea()
    {
        shownSafeArea = Screen.safeArea;
        shownWidth = Screen.width;
        shownHeight = Screen.height;
        if (shownWidth <= 0 || shownHeight <= 0) return;
        root.anchorMin = new Vector2(shownSafeArea.xMin / shownWidth, shownSafeArea.yMin / shownHeight);
        root.anchorMax = new Vector2(shownSafeArea.xMax / shownWidth, shownSafeArea.yMax / shownHeight);
        root.offsetMin = root.offsetMax = Vector2.zero;
    }
}
