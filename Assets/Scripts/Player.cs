using NutriRun.Core;
using UnityEngine;

/// <summary>Noa : trois voies, et une apparence qui suit l'énergie (animations de l'équipe).</summary>
public class Player : MonoBehaviour
{
    // noms des états du controller d'animation de l'équipe (vérifiés par un test)
    public const string WalkState = "Walk", HeavyState = "Fat2", VeryHeavyState = "Fat4";

    [SerializeField] private float moveSpeed = 15f;

    [Tooltip("Hauteur du centre de Noa pour les voies haute, centrale et basse.")]
    public float[] laneY = { -0.9f, -1.95f, -3f };

    [Range(0, 100)] public float energie = 60f;   // valeur affichée (la règle est dans GameRun)

    public int Lane { get; private set; } = 1;

    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private string currentAnimation;

    void Awake()
    {
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void ResetLane()
    {
        Lane = 1;
        Vector3 p = transform.position;
        p.y = laneY[Lane];
        transform.position = p;
    }

    /// <summary>-1 monte d'une voie, +1 descend.</summary>
    public bool ChangeLane(int direction)
    {
        int next = Mathf.Clamp(Lane + direction, 0, laneY.Length - 1);
        bool changed = next != Lane;
        Lane = next;
        return changed;
    }

    void Update()
    {
        Vector3 p = transform.position;
        p.y = Mathf.MoveTowards(p.y, laneY[Lane], moveSpeed * Time.deltaTime);
        transform.position = p;
    }

    public void Show(EnergyState state, float energy, bool boosted)
    {
        energie = energy;
        // silhouette normale de 25 à 85 ; plus massive seulement quand Noa est alourdi (GDD 3.2)
        string wanted = state != EnergyState.Heavy ? WalkState : (energy > 92f ? VeryHeavyState : HeavyState);
        if (animator != null)
        {
            if (wanted != currentAnimation)
            {
                currentAnimation = wanted;
                animator.Play(wanted);
            }
            animator.speed = state == EnergyState.Exhausted ? 0.5f : (boosted ? 1.5f : 1f);
        }
        if (spriteRenderer != null)
        {
            Color tint = Color.white;
            if (state == EnergyState.Exhausted) tint = new Color(0.72f, 0.76f, 0.9f);
            else if (boosted) tint = new Color(1f, 0.95f, 0.6f);
            spriteRenderer.color = tint;
        }
    }

    public void Freeze()
    {
        if (animator != null) animator.speed = 0f;
    }
}
