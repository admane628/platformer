using UnityEngine;

/// <summary>Curseur de la jauge d'énergie : la boule et la flèche glissent selon l'énergie de Noa.</summary>
public class CurseurJaugeSprite : MonoBehaviour
{
    [SerializeField] private Player joueur;
    [SerializeField] private RectTransform boule;
    [SerializeField] private RectTransform fleche;
    [SerializeField] private float lissage = 6f;

    private float t = -1f;

    public void Init(Player player, RectTransform ball, RectTransform arrow)
    {
        joueur = player;
        boule = ball;
        fleche = arrow;
    }

    /// <summary>Position affichée, de 0 à 1.</summary>
    public float Position { get { return t; } }

    void Update()
    {
        if (joueur == null || boule == null) return;
        float cible = Mathf.Clamp01(joueur.energie / 100f);
        float suivant = (t < 0f || lissage <= 0f) ? cible : Mathf.Lerp(t, cible, lissage * Time.unscaledDeltaTime);
        if (t >= 0f && Mathf.Abs(suivant - t) < 0.0005f) return;   // rien à redessiner
        t = suivant;
        Place(boule);
        if (fleche != null) Place(fleche);
    }

    // interface : ancrage proportionnel le long de la jauge
    private void Place(RectTransform rect)
    {
        float x = Mathf.Lerp(0.02f, 0.98f, t);
        rect.anchorMin = new Vector2(x, rect.anchorMin.y);
        rect.anchorMax = new Vector2(x, rect.anchorMax.y);
        rect.anchoredPosition = new Vector2(0f, rect.anchoredPosition.y);
    }
}
