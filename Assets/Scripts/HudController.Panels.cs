using System;
using System.Text;
using NutriRun.Core;
using UnityEngine;
using UnityEngine.UI;

public partial class HudController
{
    const string StateExhausted = "Épuisé", StateHeavy = "Alourdi", StateGreen = "Zone verte", StateOk = "Correct";

    // dernières valeurs affichées : le texte n'est reconstruit que s'il change
    int shownEnergy = -1, shownBoost = -1, shownDots = -1;
    string shownState;
    bool shownHill;

    public void ResetView()
    {
        pausePanel.SetActive(false);
        endPanel.SetActive(false);
        bubble.SetActive(false);
        banner.SetActive(false);
        hillLabel.SetActive(false);
        pending.Clear();
        ClearEffects();
        shownEnergy = shownBoost = shownDots = -1;
        shownState = null;
        shownHill = false;
    }

    /// <summary>
    /// Message de Dr Lila. Il remplace celui qui est affiché sauf si celui-ci est plus prioritaire :
    /// il attend alors son tour. Priorités : 0 fiche et intro, 1 réaction à un événement, 2 série réussie.
    /// </summary>
    public void Say(string message, float seconds = 3.5f, int priority = 1)
    {
        if (bubble.activeSelf && priority < bubblePriority) Enqueue(message, seconds, priority, 0f);
        else ShowBubble(message, seconds, priority);
    }

    void ShowBubble(string message, float seconds, int priority)
    {
        bubbleText.text = "Dr Lila : " + message;
        bubble.SetActive(true);
        bubbleUntil = Time.time + seconds;
        bubblePriority = priority;
    }

    void Enqueue(string message, float seconds, int priority, float delay)
    {
        const int MaxPending = 4;
        foreach (Queued q in pending) if (q.Text == message) return;
        if (pending.Count >= MaxPending) return;
        pending.Add(new Queued { Text = message, Seconds = seconds, NotBefore = Time.time + delay, Priority = priority });
    }

    /// <summary>Message de Dr Lila qui attend que la bulle soit libre (et que le délai soit passé).</summary>
    public void SayLater(string message, float seconds = 4f, float delay = 0f)
    {
        Enqueue(message, seconds, 0, delay);
    }

    public void Announce(string message, Color color, float seconds = 2.5f)
    {
        bannerText.text = message;
        bannerText.color = color;
        banner.SetActive(true);
        bannerUntil = Time.time + seconds;
    }

    public void ShowPause(bool visible) { pausePanel.SetActive(visible); }

    public void Refresh(GameRun run)
    {
        EnergyState energyState = run.Energy.State;
        string state = energyState == EnergyState.Exhausted ? StateExhausted
                     : energyState == EnergyState.Heavy ? StateHeavy
                     : run.Energy.InGreenZone ? StateGreen : StateOk;
        int energy = Mathf.RoundToInt(run.Energy.Value);
        if (energy != shownEnergy || state != shownState)
        {
            shownEnergy = energy;
            shownState = state;
            energyText.text = "Énergie " + energy + "  ·  " + state;
        }

        int count = run.Streak.CountAt(run.Time);
        if (count != shownDots)
        {
            shownDots = count;
            for (int i = 0; i < dots.Length; i++) dots[i].sprite = i < count ? dotFullSprite : dotEmptySprite;
        }

        int boost = run.Boosted ? Mathf.CeilToInt(run.BoostRemaining) : 0;
        if (boost != shownBoost)
        {
            shownBoost = boost;
            seriesText.text = boost > 0 ? "Élan + bouclier : " + boost + " s" : "Série";
            seriesText.color = boost > 0 ? Gold : Color.white;
        }

        bool hill = run.OnHill;
        if (hill != shownHill)
        {
            shownHill = hill;
            hillLabel.SetActive(hill);
        }
    }

    /// <summary>Écran de fin (victoire ou défaite) : score, conseil de Dr Lila et rappel des fiches « Le saviez-vous ? ».</summary>
    public void ShowEnd(GameRun run)
    {
        bool won = run.State == RunState.Won;
        endTitle.text = won ? "Arrivé en forme !" : DrLila.CauseLabel(run.Cause);

        var text = new StringBuilder(512);
        text.Append("Distance : ").Append(Mathf.RoundToInt(Mathf.Min(run.Distance, run.Zone.Length)))
            .Append(" m   ·   Zone verte : ").Append(Mathf.RoundToInt(run.GreenTime)).Append(" s\n");
        text.Append("Séries réussies : ").Append(run.Streak.Completed)
            .Append("   ·   Plus longue série : ").Append(run.Streak.LongestChain).Append("\n");
        text.Append("<b>Score : ").Append(run.Score).Append("</b>\n\n");
        if (!won) text.Append("Dr Lila : ").Append(DrLila.Advice(run.Cause)).Append("\n\n");

        endBody.text = text.ToString();

        var facts = new StringBuilder(512);
        facts.Append("<color=#FFD740>Le saviez-vous ?</color>");
        int lines = 0;
        if (won) { AppendFact(facts, run.Zone.Fact); lines++; }
        const int MaxFacts = 5;
        for (int i = 0; i < run.FactsSeen.Count && lines < MaxFacts; i++, lines++)
            AppendFact(facts, FoodFacts.Text(run.FactsSeen[i]));
        int hidden = run.FactsSeen.Count + (won ? 1 : 0) - lines;
        if (hidden > 0) facts.Append("\n<i>… et ").Append(hidden).Append(hidden > 1 ? " autres fiches" : " autre fiche").Append("</i>");
        endFacts.text = facts.ToString();
        endFacts.rectTransform.anchoredPosition = new Vector2(0f, won ? -236f : -330f);

        bubble.SetActive(false);
        banner.SetActive(false);
        hillLabel.SetActive(false);
        pending.Clear();
        endPanel.SetActive(true);
    }

    static void AppendFact(StringBuilder text, string fact)
    {
        text.Append("\n•  ").Append(fact);
    }

    GameObject BuildDialog(string name, Vector2 size, out Text title, out Text body,
        string first, Action onFirst, out Button firstButton, string second, Action onSecond, out Button secondButton)
    {
        Image veil = Panel(name, root, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000f, 4000f), new Color(0f, 0f, 0f, 0.7f));
        veil.raycastTarget = true;
        Image box = Panel("Cadre", veil.transform, new Vector2(0.5f, 0.5f), Vector2.zero, size, new Color(0.09f, 0.1f, 0.16f, 0.98f));
        title = Label("Titre", box.transform, new Vector2(0.5f, 1f), new Vector2(0f, -22f), new Vector2(size.x - 40f, 72f), TitleSize, TextAnchor.MiddleCenter);
        title.color = Gold;
        body = Label("Corps", box.transform, new Vector2(0.5f, 1f), new Vector2(0f, -104f), new Vector2(size.x - 60f, size.y - 230f), SmallText, TextAnchor.UpperCenter);
        firstButton = MakeButton(first, box.transform, new Vector2(-170f, 28f), onFirst, new Color(0.18f, 0.55f, 0.25f));
        secondButton = MakeButton(second, box.transform, new Vector2(170f, 28f), onSecond, new Color(0.3f, 0.34f, 0.45f));
        return veil.gameObject;
    }

    Button MakeButton(string text, Transform parent, Vector2 position, Action action, Color color)
    {
        Image image = Panel("Bouton" + text, parent, new Vector2(0.5f, 0f), position, new Vector2(300f, 90f), color);
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.onClick.AddListener(() => { if (action != null) action(); });
        Label("Texte", image.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(290f, 76f), BigText, TextAnchor.MiddleCenter).text = text;
        return button;
    }

    static RectTransform Node(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    Image Picture(string name, Transform parent, Sprite sprite, Vector2 anchor, Vector2 position, Vector2 size)
    {
        RectTransform rect = Node(name, parent);
        Place(rect, anchor, position, size);
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    Image Panel(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, Color color)
    {
        Image image = Picture(name, parent, null, anchor, position, size);
        image.preserveAspect = false;
        image.color = color;
        return image;
    }

    Text Label(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, int fontSize, TextAnchor alignment)
    {
        RectTransform rect = Node(name, parent);
        Place(rect, anchor, position, size);
        Text text = rect.gameObject.AddComponent<Text>();
        text.font = font;
        text.fontSize = fontSize;
        text.fontStyle = FontStyle.Bold;
        text.alignment = alignment;
        text.color = Color.white;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        rect.gameObject.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.55f);
        return text;
    }
}
