using NutriRun.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Chef d'orchestre de la scène Level : il fait avancer la partie (GameRun) et la relie
/// aux scripts de l'équipe (Noa, générateurs, microbes, décor, interface).
/// </summary>
public partial class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private Player player;
    [SerializeField] private Generator goodGenerator;
    [SerializeField] private Generator badGenerator;
    [SerializeField] private MicrobeSpawner microbes;
    [SerializeField] private BackgroundScroller background;
    [SerializeField] private HudController hud;
    [SerializeField] private SfxPlayer sfx;
    [SerializeField] private Sprite glowSprite;
    [SerializeField] private Sprite finishFlagSprite;
    [SerializeField] private string menuScene = "menu";
    [Tooltip("0 = tirage différent à chaque partie.")]
    [SerializeField] private int seed = 0;

    const float PlayerStartX = -5f;
    const float FinishCelebration = 1.4f;   // secondes entre la ligne d'arrivée et l'écran de fin

    private ZoneConfig zone;
    private RowPlanner planner;
    private Camera cam;
    private float nextRow;
    private bool ended;
    private bool ready;
    private System.Func<bool> waveReached;
    private float endScreenAt = -1f;

    public GameRun Run { get; private set; }
    public bool Paused { get; private set; }
    public float PlayerX { get { return player.transform.position.x; } }
    public Player Noa { get { return player; } }
    public HudController Hud { get { return hud; } }

    void Awake()
    {
        Instance = this;
        Application.targetFrameRate = 60;
        Time.timeScale = 1f;
        cam = Camera.main;
        ready = player != null && goodGenerator != null && badGenerator != null && microbes != null &&
                hud != null && sfx != null && glowSprite != null && finishFlagSprite != null;
        if (!ready) Debug.LogError("GameManager : un champ n'est pas renseigné. Lancer NutriRun > Configurer les scènes.", this);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        Time.timeScale = 1f;
    }

    void Start()
    {
        if (!ready) return;
        zone = ZoneConfig.Market();
        Vector3 p = player.transform.position;
        p.x = PlayerStartX;
        player.transform.position = p;
        waveReached = OnWaveReached;
        goodGenerator.Preload();
        badGenerator.Preload();
        microbes.Preload();
        BuildShieldHalo();
        BuildFinishLine();
        hud.Build(player, zone, TogglePause, StartRun, GoToMenu);
        StartRun();
    }

    public void StartRun() { StartRun(seed); }

    /// <summary>Lance une partie ; une graine non nulle rend le tirage des aliments reproductible.</summary>
    public void StartRun(int forcedSeed)
    {
        ClearRoad();
        Run = new GameRun(zone);
        planner = new RowPlanner(zone, forcedSeed != 0 ? forcedSeed : System.Environment.TickCount);
        nextRow = FirstRow;
        ended = false;
        Paused = false;
        endScreenAt = -1f;
        runOn = 0f;
        Time.timeScale = 1f;
        player.ResetLane();
        player.Show(Run.Energy.State, Run.Energy.Value, false);
        UpdateHalo();
        MoveFinishLine();
        hud.ResetView();
        hud.Announce("Zone : " + zone.Name, Color.white, 2.5f);
        hud.SayLater(DrLila.Intro, 6f, 2.7f);   // après la bannière : jamais les deux en même temps
        hud.Refresh(Run);
    }

    void Update()
    {
        if (!ready || Run == null) return;
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && (keyboard.escapeKey.wasPressedThisFrame || keyboard.pKey.wasPressedThisFrame)) TogglePause();
        if (Paused) return;

        if (ended)
        {
            if (endScreenAt >= 0f) RunOn(Time.deltaTime);
            return;
        }

        int direction = LaneInput.Read();
        if (direction != 0) player.ChangeLane(direction);
        Step(Mathf.Min(Time.deltaTime, 0.05f));
    }

    /// <summary>Avance la partie d'un pas (appelé à chaque image, et par les tests).</summary>
    public void Step(float dt)
    {
        if (ended) return;
        TickResult tick = Run.Tick(dt);
        if (tick.Crash < 0f)
        {
            hud.FloatText("−" + Mathf.RoundToInt(-tick.Crash), CrashColor, NoaHead());
            hud.Say(DrLila.Crash);
        }
        if (Run.State != RunState.Playing)
        {
            hud.Refresh(Run);
            Finish();
            return;
        }

        if (background != null) background.SetWorldSpeed(Run.Speed, ViewWidth());
        if (tick.BecameExhausted) hud.Say(DrLila.Exhausted);
        if (tick.BecameHeavy) hud.Say(DrLila.Heavy);
        if (tick.HillWarning)
        {
            hud.Announce("Montée dans " + (int)Config.HillWarning + " s", HillColor, 3f);
            sfx.Play(Sfx.HillWarning);
        }

        planner.Observe(Run.Distance, Run.Time);
        SpawnRows();
        MoveItems();
        microbes.Advance(dt, PlayerX, waveReached);
        if (ended) return;   // la vague a mis fin à la partie
        MoveFinishLine();
        if (tick.WaveDue) SpawnWave();

        player.Show(Run.Energy.State, Run.Energy.Value, Run.Boosted);
        UpdateHalo();
        hud.Refresh(Run);
    }

    public void TogglePause()
    {
        if (ended) return;
        Paused = !Paused;
        Time.timeScale = Paused ? 0f : 1f;
        hud.ShowPause(Paused);
    }

    // Un appel, une notification, le retour au bureau : la partie ne doit pas continuer sans le joueur.
    void OnApplicationPause(bool paused) { if (paused) PauseIfPlaying(); }

#if UNITY_ANDROID || UNITY_IOS
    void OnApplicationFocus(bool focused) { if (!focused) PauseIfPlaying(); }
#endif

    void PauseIfPlaying()
    {
        if (ready && Run != null && !Paused && !ended) TogglePause();
    }

    void Finish()
    {
        ended = true;
        microbes.ReleaseAll();
        if (Run.State == RunState.Won)
        {
            // Noa franchit la ligne d'arrivée, puis l'écran de fin
            endScreenAt = Time.unscaledTime + FinishCelebration;
            hud.Announce("Arrivée !", Gold, FinishCelebration);
            sfx.Play(Sfx.Win);
        }
        else
        {
            ShowEndScreen();
        }
    }

    void ShowEndScreen()
    {
        endScreenAt = -1f;
        if (background != null) background.SetWorldSpeed(0f, ViewWidth());
        player.Freeze();
        hud.ShowEnd(Run);
        if (Run.State == RunState.Lost) sfx.Play(Sfx.Lose);
    }

    public void GoToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(menuScene);
    }

    float ViewWidth()
    {
        return cam != null ? 2f * cam.orthographicSize * cam.aspect : 18f;
    }
}
