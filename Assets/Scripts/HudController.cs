using System;
using NutriRun.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>Interface construite avec les images de l'équipe : énergie, série, route, bulles, pause et fin.</summary>
public partial class HudController : MonoBehaviour
{
    [Header("Images de l'équipe")]
    public Sprite gaugeSprite, cursorSprite, arrowSprite, energyIcon;
    public Sprite routeBackSprite, routeFillSprite, headSprite, flagSprite;
    public Sprite dotFullSprite, dotEmptySprite, playSprite, pauseSprite;

    static readonly Color Dark = new Color(0.09f, 0.1f, 0.16f, 0.86f);
    static readonly Color Gold = new Color(1f, 0.84f, 0.25f);
    static readonly Color Orange = new Color(1f, 0.55f, 0.12f);

    // tailles de texte pour un canvas de 720 de haut : lisibles sur un téléphone tenu à bout de bras
    const int SmallText = 26, MediumText = 30, BigText = 34, BannerSize = 52, TitleSize = 54;

    Canvas canvas;
    RectTransform root;      // zone sûre : tout le HUD utile
    RectTransform effects;   // plein écran : flash et textes flottants
    Font font;
    Text endFacts, energyText, seriesText, hillText, bubbleText, bannerText, endTitle, endBody;
    Image[] dots;
    GameObject bubble, banner, hillLabel, pausePanel, endPanel;
    ZoneConfig zone;

    public Canvas Canvas { get { return canvas; } }
    public Button PauseButton { get; private set; }
    public Button ResumeButton { get; private set; }
    public Button RestartButton { get; private set; }
    public bool EndVisible { get { return endPanel != null && endPanel.activeSelf; } }
    public bool PauseVisible { get { return pausePanel != null && pausePanel.activeSelf; } }
    public bool HillLabelVisible { get { return hillLabel != null && hillLabel.activeSelf; } }
    public string BubbleText { get { return bubble != null && bubble.activeSelf ? bubbleText.text : ""; } }
    public string BannerText { get { return banner != null && banner.activeSelf ? bannerText.text : ""; } }
    public string EndTitle { get { return endTitle != null ? endTitle.text : ""; } }
    public string EndBody { get { return endBody != null ? endBody.text + "\n" + endFacts.text : ""; } }

    public void Build(Player player, ZoneConfig zoneConfig, Action resume, Action restart, Action menu)
    {
        if (root != null) return;
        zone = zoneConfig;
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        EnsureEventSystem();

        var canvasObject = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 1f;   // la hauteur de l'interface reste de 720 : même disposition en 16:9 et 20:9

        effects = Node("Effets", canvasObject.transform);
        Stretch(effects);
        root = Node("ZoneSure", canvasObject.transform);
        FitSafeArea();

        BuildEnergy(player);
        BuildStreak();
        BuildRoute();
        BuildMessages();
        BuildEffects();
        pausePanel = BuildDialog("Pause", new Vector2(900f, 460f), out Text pauseTitle, out Text pauseBody,
            "Reprendre", resume, out Button resumeButton, "Menu", menu, out Button pauseMenu);
        ResumeButton = resumeButton;
        pauseTitle.text = "Pause";
        pauseBody.text = "Glisse vers le haut ou le bas pour changer de voie.";
        endPanel = BuildDialog("Fin", new Vector2(1120f, 660f), out endTitle, out endBody,
            "Rejouer", restart, out Button restartButton, "Menu", menu, out Button endMenu);
        RestartButton = restartButton;
        endBody.fontSize = SmallText;
        endFacts = Label("Fiches", endBody.transform.parent, new Vector2(0.5f, 1f), new Vector2(0f, -300f), new Vector2(1040f, 230f), SmallText, TextAnchor.UpperLeft);
        ResetView();
    }

    // Sans EventSystem (ou sans actions d'entrée) les boutons ne répondraient pas dans l'application.
    static void EnsureEventSystem()
    {
        EventSystem existing = EventSystem.current != null ? EventSystem.current : FindAnyObjectByType<EventSystem>();
        if (existing == null) existing = new GameObject("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();
        var module = existing.GetComponent<InputSystemUIInputModule>();
        if (module == null) module = existing.gameObject.AddComponent<InputSystemUIInputModule>();
        if (module.actionsAsset == null) module.AssignDefaultActions();
    }

    void BuildEnergy(Player player)
    {
        Image panel = Panel("Energie", root, new Vector2(0f, 1f), new Vector2(16f, -12f), new Vector2(460f, 124f), Dark);
        Picture("Icone", panel.transform, energyIcon, new Vector2(0f, 1f), new Vector2(12f, -16f), new Vector2(60f, 60f));
        Image gauge = Picture("Jauge", panel.transform, gaugeSprite, new Vector2(0f, 1f), new Vector2(86f, -28f), new Vector2(356f, 42f));
        gauge.preserveAspect = false;
        gauge.gameObject.AddComponent<Canvas>();   // la boule bouge à chaque image : son propre canvas, le reste du HUD n'est pas recomposé
        Image ball = Picture("Boule", gauge.transform, cursorSprite, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(42f, 46f));
        ball.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        Image arrow = Picture("Fleche", gauge.transform, arrowSprite, new Vector2(0.5f, 1f), new Vector2(0f, 16f), new Vector2(24f, 20f));
        arrow.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        CurseurJaugeSprite cursor = gauge.gameObject.AddComponent<CurseurJaugeSprite>();
        cursor.Init(player, ball.rectTransform, arrow.rectTransform);
        energyText = Label("Texte", panel.transform, new Vector2(0f, 0f), new Vector2(86f, 8f), new Vector2(370f, 40f), SmallText + 2, TextAnchor.MiddleLeft);
    }

    void BuildStreak()
    {
        Image panel = Panel("Serie", root, new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(320f, 104f), Dark);
        seriesText = Label("Titre", panel.transform, new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(316f, 36f), SmallText, TextAnchor.MiddleCenter);
        dots = new Image[Config.StreakSize];
        for (int i = 0; i < dots.Length; i++)
            dots[i] = Picture("Pastille" + i, panel.transform, dotEmptySprite, new Vector2(0.5f, 0f), new Vector2((i - 1) * 54f, 8f), new Vector2(46f, 46f));

        // libellé fixe pendant toute la montée
        Image chip = Panel("Montee", root, new Vector2(0.5f, 1f), new Vector2(0f, -144f), new Vector2(400f, 46f), new Color(0.85f, 0.38f, 0.05f, 0.95f));
        hillText = Label("Texte", chip.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(390f, 44f), MediumText, TextAnchor.MiddleCenter);
        hillText.text = "MONTÉE : énergie ×2";
        hillLabel = chip.gameObject;
    }

    void BuildRoute()
    {
        Image panel = Panel("Route", root, new Vector2(1f, 1f), new Vector2(-108f, -12f), new Vector2(340f, 84f), Dark);
        Image back = Picture("Fond", panel.transform, routeBackSprite, new Vector2(0f, 0.5f), new Vector2(26f, 0f), new Vector2(250f, 20f));
        back.preserveAspect = false;
        back.gameObject.AddComponent<Canvas>();   // la tête de Noa bouge à chaque image
        Image fill = Picture("Rempli", back.transform, routeFillSprite, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(250f, 20f));
        fill.preserveAspect = false;
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;

        // segment de la montée sur la barre
        RectTransform hill = Node("Montee", back.transform);
        hill.anchorMin = new Vector2(zone.HillStart / zone.Length, 0f);
        hill.anchorMax = new Vector2((zone.HillStart + zone.HillLength) / zone.Length, 1f);
        hill.offsetMin = hill.offsetMax = Vector2.zero;
        Image hillBar = hill.gameObject.AddComponent<Image>();
        hillBar.color = Orange;
        hillBar.raycastTarget = false;

        Image head = Picture("Tete", back.transform, headSprite, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(42f, 42f));
        head.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        Picture("Drapeau", panel.transform, flagSprite, new Vector2(1f, 0.5f), new Vector2(-12f, 4f), new Vector2(32f, 54f));
        back.gameObject.AddComponent<JaugeRouteUI>().Init(fill, head.rectTransform);

        Image pause = Picture("BoutonPause", root, pauseSprite, new Vector2(1f, 1f), new Vector2(-16f, -16f), new Vector2(76f, 76f));
        pause.raycastTarget = true;
        PauseButton = pause.gameObject.AddComponent<Button>();
        pause.gameObject.AddComponent<BoutonPlayPause>().Init(playSprite, pauseSprite);
    }

    // Les messages restent dans le ciel, au-dessus de la voie haute : ils ne cachent jamais les aliments.
    void BuildMessages()
    {
        Image panel = Panel("Bulle", root, new Vector2(0.5f, 1f), new Vector2(0f, -198f), new Vector2(1060f, 92f), new Color(1f, 1f, 1f, 0.92f));
        bubbleText = Label("Texte", panel.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1030f, 88f), MediumText, TextAnchor.MiddleCenter);
        bubbleText.color = new Color(0.07f, 0.28f, 0.16f);
        Destroy(bubbleText.GetComponent<Shadow>());
        bubble = panel.gameObject;
        // l'annonce a son propre fond sombre : lisible sur n'importe quel décor
        Image bannerPanel = Panel("Annonce", root, new Vector2(0.5f, 1f), new Vector2(0f, -298f), new Vector2(760f, 72f), new Color(0.09f, 0.1f, 0.16f, 0.78f));
        bannerText = Label("Texte", bannerPanel.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(740f, 70f), BannerSize, TextAnchor.MiddleCenter);
        banner = bannerPanel.gameObject;
    }
}
