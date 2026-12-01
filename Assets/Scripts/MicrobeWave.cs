using UnityEngine;

/// <summary>Vague de bactéries sur les trois voies : impossible à éviter, seul le bouclier protège.</summary>
public class MicrobeWave : MonoBehaviour
{
    public float vitesse = 7f;
    public float limiteGauche = -12f;
    public float limiteDroite = 16f;
    [Tooltip("Décalage horizontal des bactéries par rapport à l'objet.")]
    public float avance = 0.8f;

    public bool Resolved { get; private set; }

    private MicrobeSpawner owner;
    private bool repoussee;

    public void Launch(MicrobeSpawner spawner)
    {
        owner = spawner;
        Resolved = false;
        repoussee = false;
    }

    void Update()
    {
        float direction = repoussee ? 1f : -1f;
        transform.Translate(Vector2.right * direction * vitesse * Time.deltaTime, Space.World);

        GameManager manager = GameManager.Instance;
        if (manager != null && !Resolved && transform.position.x + avance <= manager.PlayerX + 0.4f)
        {
            Resolved = true;
            repoussee = manager.OnWaveReached();
        }

        float x = transform.position.x;
        if (x < limiteGauche || x > limiteDroite) { if (owner != null) owner.Release(this); else Destroy(gameObject); }
    }
}
