using UnityEngine;
using UnityEngine.InputSystem;

public class Player : MonoBehaviour
{
    private Animator animator;
    private string[] animationNames = { "Walk", "Fat1", "Fat2", "Fat3", "Fat4" };
    private int currentIndex = 0;
    
    [Header("Énergie")]
    [Range(0, 100)] public float energie = 50f;
    [SerializeField] [Range(0, 100)] private float pourcentageChangement = 10f;

    [Header("Déplacement")]
    [SerializeField] private float moveAmount = 1f;
    [SerializeField] private float moveSpeed = 15f;
    private Vector3 targetPosition;

    [Header("Énergie")]
    [Range(0, 100)] public float energie = 50f;
    [SerializeField] private float gainParSeconde = 5f;   // +5 chaque seconde
    [SerializeField] private float energieMax = 100f;
    private float timer;

    void Start()
    {
        animator = GetComponent<Animator>();
        targetPosition = transform.position;

        PlayAnimation(currentIndex);
    }

    void Update()
    {
        if (Keyboard.current == null) return;

        if (Keyboard.current.upArrowKey.wasPressedThisFrame && targetPosition.y < -1.5)
        {
            if (Keyboard.current.upArrowKey.wasPressedThisFrame && targetPosition.y < -1.5f)
                targetPosition.y += moveAmount;

            if (Keyboard.current.downArrowKey.wasPressedThisFrame && targetPosition.y > -3.5f)
                targetPosition.y -= moveAmount;
        }

        // ---- l'énergie augmente chaque seconde
        timer += Time.deltaTime;
        if (timer >= 1f)
        {
            timer -= 1f;
            energie = Mathf.Min(energie + gainParSeconde, energieMax);
        }

        // ---- la silhouette suit l'énergie
        MettreAJourAnimation();
    }

    void FixedUpdate()
    {
        transform.position = Vector3.MoveTowards(transform.position, targetPosition, moveSpeed * Time.fixedDeltaTime);
    }

    public void ajouterEnergie()
    {
        energie = Mathf.Min(energie + energie * pourcentageChangement / 100f, 100f);
        GameObject fond = GameObject.Find("fond/RawImage");
        BackgroundScroller bg = fond.GetComponent<BackgroundScroller>();
        bg.scrollSpeed = bg.scrollSpeed * 1.2f; // increase it by 20%
    }

    public void baisserEnergie()
    {
        energie = Mathf.Max(energie - energie * pourcentageChangement / 100f, 0f);
        GameObject fond = GameObject.Find("fond/RawImage");
        BackgroundScroller bg = fond.GetComponent<BackgroundScroller>();
        bg.scrollSpeed = bg.scrollSpeed * 0.8f; // decrease it by 20%
    }

    void PlayAnimation(int index)
    {
        string targetAnimation = animationNames[index];
        animator.Play(targetAnimation);
    }

    public void PlayNextAnimation()
    {
        // Incrémente l'index sans dépasser la taille du tableau
        int originalIndex = currentIndex;
        currentIndex = Mathf.Min(currentIndex + 1, animationNames.Length - 1);
 
        PlayAnimation(currentIndex);
    }
}