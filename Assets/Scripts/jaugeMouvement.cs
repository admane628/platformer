using UnityEngine;

// Sur la Jauge (Sprite Renderer). "boule" et "fleche" doivent être des enfants de la Jauge.
public class CurseurJaugeSprite : MonoBehaviour
{
    [SerializeField] private Player joueur; // Le Player
    [SerializeField] private Transform boule;                // Boule qui glisse sur la jauge
    [SerializeField] private Transform fleche;               // Flèche qui pointe la boule
    [SerializeField] private float decalageFlecheY = 0.45f; // Position verticale de la flèche (+ au-dessus, - en dessous)
    [SerializeField] private float marge = 0.1f;             // Marge sur les bords arrondis
    [SerializeField] private float lissage = 6f;             // 0 = instantané

    private float demiLargeur;
    private float t;

    void Start()
    {
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null && sr.sprite != null)
        {
            demiLargeur = sr.sprite.bounds.extents.x - marge;
        }

        if (joueur != null)
        {
            t = Mathf.Clamp01(joueur.energie / 100f);
        }
    }

    void Update()
    {
        if (joueur == null || boule == null) return;

        float cible = Mathf.Clamp01(joueur.energie / 100f);
        t = lissage > 0f ? Mathf.Lerp(t, cible, lissage * Time.deltaTime) : cible;

        float xPos = Mathf.Lerp(-demiLargeur, demiLargeur, t);

        // 1. Position de la boule sur la jauge
        Vector3 posBoule = boule.localPosition;
        posBoule.x = xPos;
        boule.localPosition = posBoule;

        // 2. Position de la flèche alignée sur X pour pointer la boule
        if (fleche != null)
        {
            Vector3 posFleche = fleche.localPosition;
            posFleche.x = xPos;
            posFleche.y = decalageFlecheY;
            fleche.localPosition = posFleche;
        }
    }
}