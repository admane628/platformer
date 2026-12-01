using System.Collections.Generic;
using NutriRun.Core;
using UnityEngine;

/// <summary>Crée les aliments d'un dossier d'images (un générateur « bons aliments », un générateur « malbouffe »).</summary>
public class Generator : MonoBehaviour
{
    public GameObject foodPrefab;
    public string spriteFolder = "Sprites/food";
    [Tooltip("Taille affichée d'un aliment.")]
    public float itemScale = 1.05f;

    readonly Stack<MovingSprites> pool = new Stack<MovingSprites>();
    Dictionary<string, Sprite> sprites;

    /// <summary>Charge les images et prépare quelques aliments : évite tout chargement pendant la partie.</summary>
    public void Preload(int pooled = 8)
    {
        if (sprites == null) Load();
        while (pool.Count < pooled) pool.Push(Create());
    }

    /// <summary>Image d'un aliment (nom du fichier), ou null si ce dossier ne la contient pas.</summary>
    public Sprite SpriteFor(string id)
    {
        if (sprites == null) Load();
        Sprite sprite;
        return sprites.TryGetValue(id, out sprite) ? sprite : null;
    }

    void Load()
    {
        sprites = new Dictionary<string, Sprite>();
        // la taille (pixels par unité), le filtre « Point » et l'absence de compression sont réglés à l'import
        foreach (Sprite sprite in Resources.LoadAll<Sprite>(spriteFolder))
            if (sprite != null && !sprites.ContainsKey(sprite.texture.name)) sprites.Add(sprite.texture.name, sprite);
    }

    MovingSprites Create()
    {
        GameObject go = Instantiate(foodPrefab);
        go.transform.localScale = Vector3.one * itemScale;
        go.SetActive(false);
        MovingSprites item = go.GetComponent<MovingSprites>();
        if (item == null) item = go.AddComponent<MovingSprites>();
        return item;
    }

    public MovingSprites Spawn(FoodInfo food, Sprite sprite, Vector3 position, int lane, float distance)
    {
        MovingSprites item = pool.Count > 0 ? pool.Pop() : Create();
        item.transform.position = position;
        item.gameObject.SetActive(true);
        item.Setup(this, food, sprite, lane, distance);
        return item;
    }

    public void Release(MovingSprites item)
    {
        item.gameObject.SetActive(false);
        pool.Push(item);
    }
}
