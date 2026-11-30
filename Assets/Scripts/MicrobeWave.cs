
using UnityEngine;

public class MicrobeWave : MonoBehaviour
{
    [Header("Movement Settings")]
    public float speed = 9f;
    public bool toDestroy = true;

    private float leftBoundaryX;

    void Start()
    {
        Camera cam = Camera.main;

        Vector3 leftEdge = cam.ViewportToWorldPoint(
            new Vector3(0, 0, cam.nearClipPlane)
        );

        leftBoundaryX = leftEdge.x - 1f;
    }

    void Update()
    {
        // Déplacement vers la gauche
        transform.Translate(Vector2.left * speed * Time.deltaTime);

        // Destruction hors écran
        if (transform.position.x < leftBoundaryX)
        {
            Destroy(gameObject);
        }
    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        if (toDestroy && collision.gameObject.name == "Player")
        {
            Debug.Log("CONTACT AVEC LES MICROBES !");

            // Récupération du script Player
            Player player = collision.gameObject.GetComponent<Player>();

            // Destruction de la vague et de ses trois bactéries
            Destroy(gameObject);
        }
    }
}
