using UnityEngine;

// Sur un objet avec un BoxCollider2D (Is Trigger) qui couvre une montée.
public class ZoneMontee : MonoBehaviour
{
    void OnTriggerEnter2D(Collider2D other)
    {
        EnergieJoueur e = other.GetComponent<EnergieJoueur>();
        if (e != null) e.enMontee = true;
    }

    void OnTriggerExit2D(Collider2D other)
    {
        EnergieJoueur e = other.GetComponent<EnergieJoueur>();
        if (e != null) e.enMontee = false;
    }
}
