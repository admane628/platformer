using TMPro;
using UnityEngine;

public class AffichageChrono : MonoBehaviour
{
    [Header("Références")]
    [SerializeField] private GestionNiveauEtCreneau gestionNiveau;
    [SerializeField] private TMP_Text texteChrono;

    [Header("Format d'affichage")]
    [SerializeField] private string prefixe = "Temps : ";

    void Awake()
    {
        if (texteChrono == null)
            texteChrono = GetComponent<TMP_Text>();

        if (gestionNiveau == null)
            gestionNiveau = FindFirstObjectByType<GestionNiveauEtCreneau>();
    }

    void Update()
    {
        if (texteChrono == null || gestionNiveau == null) return;

        float secondesTotales = Mathf.Max(0f, gestionNiveau.TempsRestantNiveau);
        int minutes = Mathf.FloorToInt(secondesTotales / 60f);
        int secondes = Mathf.FloorToInt(secondesTotales % 60f);

        texteChrono.text = $"{prefixe}{minutes:00}:{secondes:00}";
    }
}