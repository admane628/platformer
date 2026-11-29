using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// À mettre sur le personnage. Gère l'énergie (0-100), la série, l'élan et le bouclier.
public class EnergieJoueur : MonoBehaviour
{
    [Header("Énergie")]
    public float energie = 60f;
    [SerializeField] private float perteSurPlat = 1.5f;
    [SerializeField] private float perteEnMontee = 3f;
    [HideInInspector] public bool enMontee = false;

    [Header("Série / élan")]
    [SerializeField] private int alimentsPourSerie = 3;
    [SerializeField] private float fenetreSerie = 15f;
    [SerializeField] private float dureeElan = 10f;

    public int Serie { get; private set; }
    public bool ElanActif { get; private set; }
    public bool BouclierActif => ElanActif;
    public bool Perdu { get; private set; }

    private float debutSerie;
    private readonly HashSet<string> groupesSerie = new HashSet<string>();
    private PersoCorpulence corpulence;

    void Awake() => corpulence = GetComponent<PersoCorpulence>();

    void Update()
    {
        if (Perdu) return;

        energie -= (enMontee ? perteEnMontee : perteSurPlat) * Time.deltaTime;
        energie = Mathf.Clamp(energie, 0f, 100f);

        // la série est perdue si elle dépasse la fenêtre de temps
        if (Serie > 0 && Time.time - debutSerie > fenetreSerie) CasserSerie();

        // silhouette du personnage selon l'énergie
        if (corpulence != null)
        {
            if (energie < 25) corpulence.corpulence = 0;
            else if (energie < 40) corpulence.corpulence = 1;
            else if (energie < 70) corpulence.corpulence = 2;
            else if (energie < 85) corpulence.corpulence = 3;
            else corpulence.corpulence = 4;
        }

        if (energie <= 0f) Defaite();
    }

    // Multiplicateur de vitesse : épuisé ×0,5, alourdi ×0,6, élan ×1,25
    public float Multiplicateur
    {
        get
        {
            float m = 1f;
            if (energie < 25) m = 0.5f;
            else if (energie > 85) m = 0.6f;
            if (ElanActif) m *= 1.25f;
            return m;
        }
    }

    public void Manger(Nourriture.Famille famille, string groupe, float immediat, float retarde, float delai)
    {
        if (Perdu) return;
        energie = Mathf.Clamp(energie + immediat, 0f, 100f);
        if (retarde != 0f) StartCoroutine(EffetRetarde(retarde, delai));

        switch (famille)
        {
            case Nourriture.Famille.Equilibre:
                if (Serie == 0) { debutSerie = Time.time; groupesSerie.Clear(); }
                Serie++;
                groupesSerie.Add(groupe);
                // il faut au moins deux groupes différents (fruit, légume, protéine...)
                if (Serie >= alimentsPourSerie)
                {
                    if (groupesSerie.Count >= 2) StartCoroutine(Elan());
                    CasserSerie();
                }
                break;
            case Nourriture.Famille.Eau:
                break; // l'eau ne casse pas la série
            default:
                CasserSerie(); // malbouffe et pièges
                break;
        }
    }

    public void SubirAttaque(float degats)
    {
        if (BouclierActif || Perdu) return;
        energie = Mathf.Clamp(energie - degats, 0f, 100f);
    }

    void CasserSerie() { Serie = 0; groupesSerie.Clear(); }

    IEnumerator EffetRetarde(float valeur, float delai)
    {
        yield return new WaitForSeconds(delai);
        energie = Mathf.Clamp(energie + valeur, 0f, 100f);
    }

    IEnumerator Elan()
    {
        ElanActif = true;
        yield return new WaitForSeconds(dureeElan);
        ElanActif = false;
    }

    void Defaite()
    {
        Perdu = true;
        Debug.Log("Partie perdue : énergie à 0");
        Time.timeScale = 0f; // à remplacer par ton écran « Pas encore ! »
    }
}
