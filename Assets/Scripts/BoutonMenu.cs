using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>Bouton du menu (Sprite Renderer + Collider 2D) : tactile et souris, avec son de clic.</summary>
[RequireComponent(typeof(Collider2D))]
public class BoutonMenu : MonoBehaviour
{
    [Tooltip("Scène à charger.")]
    [SerializeField] private string sceneName;
    [SerializeField] private bool quitBtn = false;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip sonClic;

    public string SceneName { get { return sceneName; } }
    public bool IsQuit { get { return quitBtn; } }

    private Collider2D col;
    private Camera cam;
    private Vector3 baseScale;
    private bool busy;
    private bool mouseWasDown, touchWasDown;

    void Awake()
    {
        col = GetComponent<Collider2D>();
        cam = Camera.main;
        baseScale = transform.localScale;
        Time.timeScale = 1f;
    }

    void Update()
    {
        if (busy || cam == null) return;

        // souris : survol et clic ; doigt : toucher. Seuls les boutons réagissent, pas le fond.
        // L'appui est détecté par comparaison avec l'image précédente (identique pour souris et doigt).
        Mouse mouse = Mouse.current;
        bool mouseDown = mouse != null && mouse.leftButton.isPressed;
        if (mouse != null)
        {
            Vector2 position = mouse.position.ReadValue();
            bool over = Hit(position);
            transform.localScale = over ? baseScale * 1.08f : baseScale;
            if (mouseDown && !mouseWasDown && over) { mouseWasDown = true; Click(); return; }
        }
        mouseWasDown = mouseDown;

        Touchscreen touch = Touchscreen.current;
        bool touchDown = touch != null && touch.primaryTouch.press.isPressed;
        if (touchDown && !touchWasDown && Hit(touch.primaryTouch.position.ReadValue())) { touchWasDown = true; Click(); return; }
        touchWasDown = touchDown;
    }

    private bool Hit(Vector2 screen)
    {
        return col.OverlapPoint(cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z)));
    }

    public void Click()
    {
        if (busy) return;
        busy = true;
        transform.localScale = baseScale;
        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        if (audioSource != null && sonClic != null)
        {
            audioSource.PlayOneShot(sonClic);
            yield return new WaitForSecondsRealtime(Mathf.Min(sonClic.length, 0.5f));
        }
        if (quitBtn)
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
            busy = false;
        }
        else if (!string.IsNullOrEmpty(sceneName))
        {
            SceneManager.LoadScene(sceneName);
        }
        else
        {
            Debug.LogError("BoutonMenu : aucune scène indiquée.", this);
            busy = false;
        }
    }
}
