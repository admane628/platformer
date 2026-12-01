using NutriRun.Core;
using UnityEngine;

/// <summary>Un aliment posé sur la route. Sa position est pilotée par le GameManager.</summary>
public class MovingSprites : MonoBehaviour
{
    public FoodInfo Food { get; private set; }
    public int Lane { get; private set; }
    public float Distance { get; private set; }
    public Generator Owner { get; private set; }

    SpriteRenderer body;
    SpriteRenderer glow;   // enfant « Eclat » du prefab, allumé pour les aliments équilibrés

    void Awake()
    {
        body = GetComponent<SpriteRenderer>();
        Transform child = transform.Find("Eclat");
        if (child != null) glow = child.GetComponent<SpriteRenderer>();
    }

    public void Setup(Generator owner, FoodInfo food, Sprite sprite, int lane, float distance)
    {
        Owner = owner;
        Food = food;
        Lane = lane;
        Distance = distance;
        int order = 10 + lane;
        body.sprite = sprite;
        body.color = Color.white;
        body.sortingOrder = order;
        if (glow != null)
        {
            glow.gameObject.SetActive(food.Kind == FoodKind.Balanced);
            glow.sortingOrder = order - 1;
        }
    }
}
