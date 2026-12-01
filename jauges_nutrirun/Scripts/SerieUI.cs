using UnityEngine;
using UnityEngine.UI;

// À mettre sur l'objet UI des pastilles de série.
public class SerieUI : MonoBehaviour
{
    [SerializeField] private EnergieJoueur joueur;
    [SerializeField] private Image[] pastilles;      // les 3 pastilles
    [SerializeField] private Sprite pleine, vide;

    void Update()
    {
        if (joueur == null) return;
        int n = joueur.ElanActif ? pastilles.Length : joueur.Serie;
        for (int i = 0; i < pastilles.Length; i++)
            pastilles[i].sprite = i < n ? pleine : vide;
    }
}
