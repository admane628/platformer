using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// À mettre sur chaque bouton du menu (Sprite Renderer + Box Collider 2D).
[RequireComponent(typeof(Collider2D))]
public class BoutonMenu : MonoBehaviour
{
    public enum Action { Jouer, Quitter }

    [SerializeField] private Action action = Action.Jouer;
    [SerializeField] private string sceneDuJeu = "SampleScene";   // nom exact de la scène du jeu
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip sonClic;
    [SerializeField] private bool attendreFinDuSon = true;

    private Collider2D col;
    private Camera cam;
    private Vector3 tailleDeBase;
    private bool enCoursDeTransition = false;

    void Awake()
    {
        col = GetComponent<Collider2D>();
        cam = Camera.main;
        tailleDeBase = transform.localScale;
        Time.timeScale = 1f;

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
    }

    void Update()
    {
        if (enCoursDeTransition) return;
        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        Vector2? clic = null;
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            clic = Mouse.current.position.ReadValue();
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
            clic = Touchscreen.current.primaryTouch.position.ReadValue();

        // Petit effet : le bouton grossit quand la souris passe dessus
        if (Mouse.current != null)
        {
            bool survol = col.OverlapPoint(VersMonde(Mouse.current.position.ReadValue()));
            transform.localScale = survol ? tailleDeBase * 1.08f : tailleDeBase;
        }

        if (clic.HasValue && col.OverlapPoint(VersMonde(clic.Value)))
            Cliquer();
    }

    public void JouerSonClic()
    {
        if (audioSource != null && sonClic != null)
        {
            audioSource.PlayOneShot(sonClic);
        }
    }

    Vector3 VersMonde(Vector2 ecran)
    {
        return cam.ScreenToWorldPoint(new Vector3(ecran.x, ecran.y, -cam.transform.position.z));
    }

    void Cliquer()
    {
        enCoursDeTransition = true;
        transform.localScale = tailleDeBase;
        JouerSonClic();
        StartCoroutine(ExecuterActionApresSon());
    }

    private IEnumerator ExecuterActionApresSon()
    {
        if (attendreFinDuSon && audioSource != null && sonClic != null)
        {
            yield return new WaitForSecondsRealtime(sonClic.length);
        }

        if (action == Action.Jouer)
        {
            SceneManager.LoadScene(sceneDuJeu);
        }
        else
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}