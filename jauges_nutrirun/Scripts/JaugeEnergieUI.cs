using UnityEngine;

// À mettre sur l'objet UI de la jauge d'énergie.
public class JaugeEnergieUI : MonoBehaviour
{
    [SerializeField] private EnergieJoueur joueur;
    [SerializeField] private RectTransform curseur; // enfant de la barre
    [SerializeField] private float lissage = 8f;

    private float affiche;

    void Start() { if (joueur != null) affiche = joueur.energie; }

    void Update()
    {
        if (joueur == null || curseur == null) return;
        affiche = Mathf.Lerp(affiche, joueur.energie, lissage * Time.unscaledDeltaTime);
        float t = affiche / 100f;
        // on place le curseur grâce à ses ancres : 0 = bord gauche, 1 = bord droit
        curseur.anchorMin = new Vector2(t, curseur.anchorMin.y);
        curseur.anchorMax = new Vector2(t, curseur.anchorMax.y);
        curseur.anchoredPosition = new Vector2(0f, curseur.anchoredPosition.y);
    }
}
