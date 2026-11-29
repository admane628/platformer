using UnityEngine;
using UnityEngine.InputSystem;

public class Player : MonoBehaviour
{
    private Animator animator;
    private string[] animationNames = { "Walk", "Fat1", "Fat2", "Fat3", "Fat4" };
    private int currentIndex = -1;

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
        MettreAJourAnimation();

        PlayAnimation(currentIndex);
    }

    void Update()
    {
        // ---- changement de voie
        if (Keyboard.current != null)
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

    // 0-25 : Walk | 25-40 : Fat1 | 40-70 : Fat2 | 70-85 : Fat3 | 85-100 : Fat4
    void MettreAJourAnimation()
    {
        int index;
        if (energie < 25) index = 0;
        else if (energie < 40) index = 1;
        else if (energie < 70) index = 2;
        else if (energie < 85) index = 3;
        else index = 4;

        if (index != currentIndex)   // on ne relance l'animation que si elle change
        {
            currentIndex = index;
            animator.Play(animationNames[currentIndex]);
        }
    }

    // Pour plus tard : appelle-la quand le joueur mange (ex. AjouterEnergie(8))
    public void AjouterEnergie(float valeur)
    {
        energie = Mathf.Clamp(energie + valeur, 0f, energieMax);
    void PlayAnimation(int index)
    {
        string targetAnimation = animationNames[index];
        animator.Play(targetAnimation);
    }

    public void PlayNextAnimation(){
        // Incrémente l'index sans dépasser la taille du tableau
        int originalIndex = currentIndex ;
        currentIndex = Mathf.Min(currentIndex + 1, animationNames.Length - 1);
        if(originalIndex != currentIndex){
            GameObject fond = GameObject.Find("fond/RawImage");
            BackgroundScroller bg = fond.GetComponent<BackgroundScroller>();
            bg.scrollSpeed = bg.scrollSpeed * 0.8f ; // decrease it by 20%
        }
        PlayAnimation(currentIndex);
    }
}