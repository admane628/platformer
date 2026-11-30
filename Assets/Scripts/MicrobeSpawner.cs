
using UnityEngine;

public class MicrobeSpawner : MonoBehaviour
{
    [Header("Prefab")]
    [SerializeField] private GameObject microbeWavePrefab;

    [Header("Position d'apparition")]
    [SerializeField] private float positionX = 10f;
    [SerializeField] private float positionY = -2.5f;

    [Header("Frequence")]
    [SerializeField] private float intervalleNormal = 12f;
    [SerializeField] private float intervalleFinal = 6f;

    private float timer = 0f;
    private bool finDePartie = false;

    void Update()
    {
        if (microbeWavePrefab == null)
        {
            Debug.LogWarning("Aucun prefab de bactérie assigné !");
            return;
        }

        timer += Time.deltaTime;

        float intervalle = finDePartie ? intervalleFinal : intervalleNormal;

        if (timer >= intervalle)
        {
            Debug.Log("Le minuteur a atteint " + intervalle + " secondes !");
            ApparaitreVague();
            timer = 0f;
        }
    }

    void ApparaitreVague()
    {
        Vector3 position = new Vector3(
            positionX,
            positionY,
            0f
        );

        Instantiate(
            microbeWavePrefab,
            position,
            Quaternion.identity
        );

        Debug.Log("NOUVELLE VAGUE CREEE !");
    }

    public void ActiverFrequenceFinale()
    {
        finDePartie = true;
        timer = 0f;

        Debug.Log("Passage à une vague toutes les 6 secondes");
    }
}
