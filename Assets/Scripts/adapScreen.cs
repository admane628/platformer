using UnityEngine;

/// <summary>Garde la même largeur visible sur tous les écrans.</summary>
[RequireComponent(typeof(Camera))]
public class adapScreen : MonoBehaviour
{
    public float largeurcible = 18f;
    [Tooltip("Hauteur du décor (0 = ignorée). Sur un écran plus large que le décor, la caméra est remontée pour garder le haut visible (titre du menu).")]
    public float hauteurDecor = 0f;

    private Camera cam;
    private int width, height;
    private float baseY;

    void Awake() { cam = GetComponent<Camera>(); baseY = transform.position.y; Apply(); }

    void Update()
    {
        if (Screen.width != width || Screen.height != height) Apply();
    }

    private void Apply()
    {
        width = Screen.width;
        height = Screen.height;
        Fit(width, height);
    }

    /// <summary>Cadre la caméra pour une surface de cette taille en pixels (aussi utilisé par les captures de test).</summary>
    public void Fit(int pixelsWide, int pixelsHigh)
    {
        if (pixelsWide <= 0 || pixelsHigh <= 0) return;
        cam.orthographicSize = largeurcible / (2f * pixelsWide / pixelsHigh);
        if (hauteurDecor > 0f)
        {
            Vector3 p = transform.position;
            p.y = baseY + Mathf.Max(0f, hauteurDecor - 2f * cam.orthographicSize) / 2f;
            transform.position = p;
        }
    }
}
