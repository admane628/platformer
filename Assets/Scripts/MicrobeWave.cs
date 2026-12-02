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

    /// <summary>Fait avancer la vague d'un pas de simulation (le même temps que le reste de la partie).</summary>
    public void Advance(float dt, float playerX, System.Func<bool> onReached)
    {
        float direction = repoussee ? 1f : -1f;
        transform.Translate(Vector2.right * direction * vitesse * dt, Space.World);

        if (!Resolved && transform.position.x + avance <= playerX + 0.4f)
        {
            Resolved = true;
            repoussee = onReached();
            if (!gameObject.activeSelf) return;   // la partie s'est terminée et a retiré la vague
        }

        float x = transform.position.x;
        if (x < limiteGauche || x > limiteDroite) owner.Release(this);
    }
}
