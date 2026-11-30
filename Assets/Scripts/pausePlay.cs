using UnityEngine;
using UnityEngine.InputSystem;

// À mettre sur le bouton (un objet avec Sprite Renderer + Circle Collider 2D).
// Un seul bouton : il affiche Play quand le jeu est arrêté, Pause quand le jeu tourne.
[RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
public class BoutonPlayPause : MonoBehaviour
{
    [SerializeField] private Sprite spritePlay;
    [SerializeField] private Sprite spritePause;
    [SerializeField] private bool demarrerEnPause = false;     // le jeu attend qu'on clique sur Play
    [SerializeField] private bool toucheEspace = true;        // Espace fait aussi play/pause

    public static bool EnPause { get; private set; }

    private SpriteRenderer sr;
    private Collider2D col;
    private Camera cam;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        col = GetComponent<Collider2D>();
        cam = Camera.main;
    }

    void Start()
    {
        if (demarrerEnPause) Pause(); else Jouer();
    }

    void Update()
    {
        // clic souris
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            TesterClic(Mouse.current.position.ReadValue());

        // doigt sur téléphone
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            TesterClic(Touchscreen.current.primaryTouch.position.ReadValue());

        // touche Espace
        if (toucheEspace && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
            Basculer();
    }

    void TesterClic(Vector2 positionEcran)
    {
        Vector3 monde = cam.ScreenToWorldPoint(new Vector3(positionEcran.x, positionEcran.y, -cam.transform.position.z));
        if (col.OverlapPoint(monde)) Basculer();
    }

    public void Basculer()
    {
        if (EnPause) Jouer(); else Pause();
    }

    public void Jouer()
    {
        EnPause = false;
        Time.timeScale = 1f;       // le jeu tourne
        sr.sprite = spritePause;   // on affiche Pause pour pouvoir arrêter
    }

    public void Pause()
    {
        EnPause = true;
        Time.timeScale = 0f;       // tout s'arrête (déplacements, énergie, animations)
        sr.sprite = spritePlay;    // on affiche Play pour pouvoir reprendre
    }
}
