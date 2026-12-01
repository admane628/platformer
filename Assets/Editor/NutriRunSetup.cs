using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Branche les scènes de l'équipe sur le jeu. Menu Unity : NutriRun > Configurer les scènes. Peut être relancé sans danger.</summary>
public static partial class NutriRunSetup
{
    public const string LevelPath = "Assets/Scenes/Level.unity";
    public const string MenuPath = "Assets/Scenes/menu.unity";
    public const string GlowPath = "Assets/Sprites/eclat.png";
    const string ResourcesSprites = "Assets/Resources/Sprites";

    [MenuItem("NutriRun/Configurer les scènes")]
    public static void Run()
    {
        ImportResourceSprites();
        CreateGlowSprite();
        ConfigurePrefabs();
        ConfigureLevel();
        ConfigureMenu();
        ConfigureProject();
        AssetDatabase.SaveAssets();
        Debug.Log("NUTRIRUN SETUP OK");
    }

    // Toutes les images de Resources/Sprites : pixel art net, sans compression, une unité de haut pour un aliment de 32 px.
    static void ImportResourceSprites()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ResourcesSprites }))
            ImportPixelArt(AssetDatabase.GUIDToAssetPath(guid), 0f);
    }

    /// <param name="pixelsPerUnit">0 : une unité de haut si l'image fait moins de 100 px, sinon 100 pixels par unité.</param>
    static void ImportPixelArt(string path, float pixelsPerUnit, bool repeat = false)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.GetSourceTextureWidthAndHeight(out int width, out int height);
        float ppu = pixelsPerUnit > 0f ? pixelsPerUnit : Mathf.Min(100f, height);
        TextureWrapMode wrap = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;

        bool changed = importer.textureType != TextureImporterType.Sprite ||
                       importer.spriteImportMode != SpriteImportMode.Single ||
                       !Mathf.Approximately(importer.spritePixelsPerUnit, ppu) ||
                       importer.filterMode != FilterMode.Point ||
                       importer.textureCompression != TextureImporterCompression.Uncompressed ||
                       importer.mipmapEnabled || importer.wrapMode != wrap;
        if (!changed) return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = ppu;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.wrapMode = wrap;
        importer.SaveAndReimport();
    }

    // Disque lumineux doux : éclat des aliments équilibrés et halo du bouclier (généré une fois, puis enregistré comme image).
    static void CreateGlowSprite()
    {
        if (!File.Exists(GlowPath))
        {
            const int n = 64;
            var texture = new Texture2D(n, n, TextureFormat.RGBA32, false);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                    float a = Mathf.Clamp01(1f - d);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * (3f - 2f * a)));
                }
            texture.Apply();
            File.WriteAllBytes(GlowPath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(GlowPath);
        }
        var importer = (TextureImporter)AssetImporter.GetAtPath(GlowPath);
        if (importer.textureType == TextureImporterType.Sprite && importer.spritePixelsPerUnit == 64f) return;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 64f;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();
    }

    static Sprite SpriteAt(string file)
    {
        string path = "Assets/Sprites/" + file;
        Sprite sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()
            .OrderByDescending(s => s.rect.width * s.rect.height).FirstOrDefault();
        if (sprite == null)
        {
            ImportPixelArt(path, 100f);
            sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        if (sprite == null) throw new System.InvalidOperationException("Image introuvable : " + path);
        return sprite;
    }

    static T Find<T>() where T : Object
    {
        T found = Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
        if (found == null) throw new System.InvalidOperationException("Composant absent de la scène : " + typeof(T).Name);
        return found;
    }

    static void Set(Object target, string field, Object value)
    {
        var serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(field);
        if (property == null) throw new System.InvalidOperationException("Champ inconnu : " + field);
        property.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    static T Ensure<T>(GameObject go) where T : Component
    {
        T component = go.GetComponent<T>();
        return component != null ? component : go.AddComponent<T>();
    }
}
