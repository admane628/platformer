using UnityEditor;
using UnityEngine;

public static partial class NutriRunSetup
{
    const string PrefabFolder = "Assets/Prefabs/";

    // Le jeu calcule lui-même les prises et les déplacements : aucune physique 2D n'est utile sur ces objets.
    static void ConfigurePrefabs()
    {
        Sprite glow = AssetDatabase.LoadAssetAtPath<Sprite>(GlowPath);
        EditPrefab("food.prefab", root => PrepareFood(root, glow));
        EditPrefab("badfood.prefab", root => PrepareFood(root, glow));
        EditPrefab("MicrobeWave.prefab", RemovePhysics);
        EditPrefab("Player.prefab", root =>
        {
            Rigidbody2D body = root.GetComponent<Rigidbody2D>();
            if (body != null) body.simulated = false;   // Noa est déplacée par script
        });
    }

    static void EditPrefab(string file, System.Action<GameObject> edit)
    {
        string path = PrefabFolder + file;
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            edit(root);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static void RemovePhysics(GameObject root)
    {
        foreach (Collider2D collider in root.GetComponentsInChildren<Collider2D>(true)) Object.DestroyImmediate(collider);
        foreach (Rigidbody2D body in root.GetComponentsInChildren<Rigidbody2D>(true)) Object.DestroyImmediate(body);
    }

    static void PrepareFood(GameObject root, Sprite glow)
    {
        RemovePhysics(root);
        Ensure<MovingSprites>(root);
        Transform halo = root.transform.Find("Eclat");
        if (halo == null)
        {
            halo = new GameObject("Eclat").transform;
            halo.SetParent(root.transform, false);
            halo.gameObject.AddComponent<SpriteRenderer>();
        }
        halo.localScale = Vector3.one * 1.5f;
        SpriteRenderer renderer = halo.GetComponent<SpriteRenderer>();
        renderer.sprite = glow;
        renderer.color = new Color(0.75f, 1f, 0.55f, 0.8f);
    }
}
