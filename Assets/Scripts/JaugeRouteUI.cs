using UnityEngine;
using UnityEngine.UI;

/// <summary>Barre de progression de la route : remplissage et tête de Noa.</summary>
public class JaugeRouteUI : MonoBehaviour
{
    [SerializeField] private Image remplissage;      // Image Type = Filled, Horizontal
    [SerializeField] private RectTransform tete;     // enfant de la barre

    private float affiche = -1f;

    public void Init(Image fill, RectTransform head)
    {
        remplissage = fill;
        tete = head;
    }

    void Update()
    {
        if (GameManager.Instance == null || GameManager.Instance.Run == null) return;
        float t = GameManager.Instance.Run.Progress;
        if (Mathf.Abs(t - affiche) < 0.0005f) return;   // rien à redessiner
        affiche = t;
        if (remplissage != null) remplissage.fillAmount = t;
        if (tete != null)
        {
            tete.anchorMin = new Vector2(t, tete.anchorMin.y);
            tete.anchorMax = new Vector2(t, tete.anchorMax.y);
            tete.anchoredPosition = new Vector2(0f, tete.anchoredPosition.y);
        }
    }
}
