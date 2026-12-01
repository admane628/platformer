using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

public class GestionNiveauEtCreneau : MonoBehaviour
{
    [Header("Progression des niveaux")]
    [SerializeField] private int niveauActuel = 1;
    [SerializeField] private int niveauObjectifPourGagner = 5; // exemple : gagner au niveau 5
    [SerializeField] private float dureeInitialeSecondes = 120f; // 2 minutes
    [SerializeField] private float bonusParNiveauSecondes = 120f; // +2 minutes à chaque level

    [Header("Créneau (temps ou voie/spawn)")]
    [SerializeField] private int creneauActuel = 1;
    [SerializeField] private float dureeCreneauSecondes = 30f;

    [Header("Fin de partie (Défaite / Victoire)")]
    [SerializeField] private string sceneGameOver = ""; // laisse vide si tu utilises un panneau UI
    [SerializeField] private GameObject panneauGameOver;
    [SerializeField] private bool mettreEnPauseAuGameOver = true;

    private float tempsRestantNiveau;
    private float timerCreneau;
    private bool partieTerminee = false;
    private bool aGagne = false;

    public int NiveauActuel => niveauActuel;
    public int CreneauActuel => creneauActuel;
    public float TempsRestantNiveau => tempsRestantNiveau;
    public bool PartieTerminee => partieTerminee;

    void Start()
    {
        tempsRestantNiveau = dureeInitialeSecondes;
        timerCreneau = 0f;
        partieTerminee = false;
        aGagne = false;

        if (panneauGameOver != null)
            panneauGameOver.SetActive(false);
    }

    void Update()
    {
        if (partieTerminee) return;

        // Décompte du temps du niveau
        tempsRestantNiveau -= Time.deltaTime;

        // Si le temps arrive à 0 et que le joueur n'a pas gagné -> Game Over
        if (tempsRestantNiveau <= 0f)
        {
            tempsRestantNiveau = 0f;
            if (!aGagne)
            {
                FinDuJeuDefaite();
                return;
            }
        }

        // Gestion des créneaux
        timerCreneau += Time.deltaTime;
        if (timerCreneau >= dureeCreneauSecondes)
        {
            timerCreneau -= dureeCreneauSecondes;
            AjouterCreneau();
        }

        // Raccourci de test : touche L pour passer au niveau suivant
        if (Keyboard.current != null && Keyboard.current.lKey.wasPressedThisFrame)
        {
            PasserAuNiveauSuivant();
        }
    }

    public void AjouterCreneau(int increment = 1)
    {
        creneauActuel += increment;
        Debug.Log($"Nouveau créneau actif : {creneauActuel} (Niveau {niveauActuel})");
    }

    public void PasserAuNiveauSuivant()
    {
        if (partieTerminee) return;

        niveauActuel++;

        if (niveauActuel >= niveauObjectifPourGagner)
        {
            aGagne = true;
            partieTerminee = true;
            Debug.Log("Victoire ! Objectif atteint.");
            return;
        }

        // +2 minutes (120 secondes) à chaque passage de niveau
        tempsRestantNiveau += bonusParNiveauSecondes;
        AjouterCreneau();
        Debug.Log($"Niveau {niveauActuel} atteint ! +2 min ajoutées. Temps restant : {tempsRestantNiveau:F1}s");
    }

    public void FinDuJeuDefaite()
    {
        if (partieTerminee || aGagne) return;

        partieTerminee = true;
        Debug.Log("Temps écoulé (0) sans victoire : le jeu prend fin !");

        if (panneauGameOver != null)
            panneauGameOver.SetActive(true);

        if (mettreEnPauseAuGameOver)
            Time.timeScale = 0f;

        if (!string.IsNullOrEmpty(sceneGameOver))
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(sceneGameOver);
        }
    }
}