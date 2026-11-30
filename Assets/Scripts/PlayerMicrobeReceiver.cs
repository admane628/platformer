
using UnityEngine;

public class PlayerMicrobeReceiver : MonoBehaviour
{
    [Header("Energie - valeur de test")]
    public float energie = 60f;

    [Header("Protection")]
    public bool bouclierActif = false;

    public void RecevoirAttaque(int degats)
    {
        if (bouclierActif)
        {
            Debug.Log("Bouclier actif ! Attaque bloquée.");
            return;
        }

        energie -= degats;

        energie = Mathf.Max(0, energie);

        Debug.Log("Attaque microbe ! Energie restante : " + energie);

        if (energie <= 0)
        {
            Debug.Log("Noa est épuisé !");
        }
    }
}
