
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

        if (cam != null)
        {
            Vector3 leftEdge = cam.ViewportToWorldPoint(
                new Vector3(0, 0, cam.nearClipPlane)
            );

            leftBoundaryX = leftEdge.x - 1f;
        }
    }

    void Update()
    {
        transform.Translate(Vector2.left * speed * Time.deltaTime);

        if (transform.position.x < leftBoundaryX)
        {
            Destroy(gameObject);
        }
    }

    void OnTriggerEnter2D(Collider2D collision)
    {
        if (!toDestroy) return;

        Player player = collision.GetComponentInParent<Player>();

        if (player != null)
        {
            Debug.Log("CONTACT AVEC LES MICROBES !");

            player.baisserEnergie();

            Debug.Log("Énergie restante : " + player.energie);

            Destroy(gameObject);
        }
    }
}
