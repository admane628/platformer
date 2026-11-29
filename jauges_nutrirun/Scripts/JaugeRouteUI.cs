using UnityEngine;
using UnityEngine.UI;

// À mettre sur l'objet UI de la barre de progression.
public class JaugeRouteUI : MonoBehaviour
{
    [SerializeField] private Transform joueur;
    [SerializeField] private Transform arrivee;     // un objet vide posé sur la ligne d'arrivée
    [SerializeField] private Image remplissage;      // Image Type = Filled, Horizontal
    [SerializeField] private RectTransform tete;     // enfant de la barre

    private float xDepart;

    void Start() { if (joueur != null) xDepart = joueur.position.x; }

    void Update()
    {
        if (joueur == null || arrivee == null) return;
        float t = Mathf.Clamp01(Mathf.InverseLerp(xDepart, arrivee.position.x, joueur.position.x));
        if (remplissage != null) remplissage.fillAmount = t;
        if (tete != null)
        {
            tete.anchorMin = new Vector2(t, tete.anchorMin.y);
            tete.anchorMax = new Vector2(t, tete.anchorMax.y);
            tete.anchoredPosition = new Vector2(0f, tete.anchoredPosition.y);
        }
    }
}
