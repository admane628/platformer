using UnityEngine;

// À mettre sur chaque aliment (avec un Collider2D en Is Trigger).
public class Nourriture : MonoBehaviour
{
    public enum Famille { Equilibre, Eau, Malbouffe, Piege }

    [SerializeField] private Famille famille = Famille.Equilibre;
    [Tooltip("Pour les aliments équilibrés : Fruits, Légumes, Céréales, Protéines, Laitiers")]
    [SerializeField] private string groupe = "Fruits";

    void OnTriggerEnter2D(Collider2D other)
    {
        EnergieJoueur energie = other.GetComponent<EnergieJoueur>();
        if (energie == null) return;

        // valeurs du GDD
        switch (famille)
        {
            case Famille.Equilibre: energie.Manger(famille, groupe, 8f, 0f, 0f); break;
            case Famille.Eau:       energie.Manger(famille, "", 3f, 0f, 0f); break;
            case Famille.Malbouffe: energie.Manger(famille, "", 20f, -12f, 4f); break;
            case Famille.Piege:     energie.Manger(famille, "", 12f, -8f, 4f); break;
        }

        // si l'aliment fait partie d'un choix, les autres disparaissent aussi
        if (transform.parent != null && transform.parent.name.StartsWith("Choix"))
            Destroy(transform.parent.gameObject);
        else
            Destroy(gameObject);
    }
}
