using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Contrôles de l'état du projet : scènes sans composant manquant, prefabs, images, animations, réglages.</summary>
public class ProjectTests
{
    const string Level = "Assets/Scenes/Level.unity";
    const string Menu = "Assets/Scenes/menu.unity";

    static IEnumerable<GameObject> AllObjects(Scene scene)
    {
        var stack = new Stack<Transform>(scene.GetRootGameObjects().Select(g => g.transform));
        while (stack.Count > 0)
        {
            Transform t = stack.Pop();
            yield return t.gameObject;
            foreach (Transform child in t) stack.Push(child);
        }
    }

    /// <summary>Ouvre la scène en plus de la scène courante, la vérifie puis la ferme.</summary>
    static void WithScene(string path, System.Action<Scene> check)
    {
        Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
        try { check(scene); }
        finally { EditorSceneManager.CloseScene(scene, true); }
    }

    static void AssertNothingMissing(Scene scene)
    {
        foreach (GameObject go in AllObjects(scene))
        {
            Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go), "script manquant sur " + go.name);
            foreach (Component component in go.GetComponents<Component>())
            {
                Assert.IsNotNull(component, "composant manquant sur " + go.name);
                var serialized = new SerializedObject(component);
                SerializedProperty property = serialized.GetIterator();
                while (property.NextVisible(true))
                    if (property.propertyType == SerializedPropertyType.ObjectReference &&
                        property.objectReferenceValue == null && !property.objectReferenceEntityIdValue.Equals(default(EntityId)))
                        Assert.Fail("référence manquante : " + go.name + "." + component.GetType().Name + "." + property.propertyPath);
            }
        }
    }

    static void AssertEveryReferenceIsSet(Component component)
    {
        var serialized = new SerializedObject(component);
        SerializedProperty property = serialized.GetIterator();
        while (property.NextVisible(true))
            if (property.propertyType == SerializedPropertyType.ObjectReference && property.propertyPath != "m_Script")
                Assert.IsNotNull(property.objectReferenceValue, component.GetType().Name + "." + property.propertyPath + " n'est pas renseigné");
    }

    [Test] public void SceneLevel_SansComposantManquant_ChampsDuJeuRenseignes()
    {
        WithScene(Level, scene =>
        {
            AssertNothingMissing(scene);
            var manager = Object.FindObjectsByType<GameManager>(FindObjectsInactive.Include).Single(m => m.gameObject.scene == scene);
            var hud = Object.FindObjectsByType<HudController>(FindObjectsInactive.Include).Single(h => h.gameObject.scene == scene);
            AssertEveryReferenceIsSet(manager);
            AssertEveryReferenceIsSet(hud);
            var generators = Object.FindObjectsByType<Generator>(FindObjectsInactive.Include).Where(g => g.gameObject.scene == scene).ToArray();
            Assert.AreEqual(2, generators.Length);
            foreach (Generator generator in generators) AssertEveryReferenceIsSet(generator);
            foreach (var spawner in Object.FindObjectsByType<MicrobeSpawner>(FindObjectsInactive.Include)) AssertEveryReferenceIsSet(spawner);
        });
    }

    [Test] public void SceneMenu_SansComposantManquant_BoutonsConfigures()
    {
        WithScene(Menu, scene =>
        {
            AssertNothingMissing(scene);
            var buttons = Object.FindObjectsByType<BoutonMenu>(FindObjectsInactive.Include).Where(b => b.gameObject.scene == scene).ToArray();
            Assert.AreEqual(2, buttons.Length, "boutons Jouer et Quitter");
            Assert.AreEqual(1, buttons.Count(b => b.IsQuit));
            Assert.AreEqual("Level", buttons.Single(b => !b.IsQuit).SceneName);
            foreach (BoutonMenu button in buttons) AssertEveryReferenceIsSet(button);
        });
    }

    [Test] public void BuildSettings_MenuPuisLevel_PaysageSeulement()
    {
        EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
        Assert.AreEqual(new[] { Menu, Level }, scenes.Select(s => s.path).ToArray());
        Assert.IsTrue(scenes.All(s => s.enabled));
        Assert.IsFalse(PlayerSettings.allowedAutorotateToPortrait);
        Assert.IsFalse(PlayerSettings.allowedAutorotateToPortraitUpsideDown);
        Assert.AreEqual("NutriRun", PlayerSettings.productName);
    }

    [TestCase("food.prefab")]
    [TestCase("badfood.prefab")]
    [TestCase("MicrobeWave.prefab")]
    public void PrefabsDeJeuSansPhysique2D(string file)
    {
        GameObject root = PrefabUtility.LoadPrefabContents("Assets/Prefabs/" + file);
        try
        {
            Assert.AreEqual(0, root.GetComponentsInChildren<Rigidbody2D>(true).Length, "Rigidbody2D inutile");
            Assert.AreEqual(0, root.GetComponentsInChildren<Collider2D>(true).Length, "Collider2D inutile");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    [TestCase("food.prefab")]
    [TestCase("badfood.prefab")]
    public void PrefabsAlimentAvecEclatIntegre(string file)
    {
        GameObject root = PrefabUtility.LoadPrefabContents("Assets/Prefabs/" + file);
        try
        {
            Assert.IsNotNull(root.GetComponent<MovingSprites>());
            Transform glow = root.transform.Find("Eclat");
            Assert.IsNotNull(glow);
            Assert.IsNotNull(glow.GetComponent<SpriteRenderer>().sprite);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    [Test] public void PrefabNoaSansSimulationPhysique()
    {
        GameObject root = PrefabUtility.LoadPrefabContents("Assets/Prefabs/Player.prefab");
        try
        {
            Rigidbody2D body = root.GetComponent<Rigidbody2D>();
            Assert.IsTrue(body == null || !body.simulated);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    [Test] public void ImagesDeResources_PixelArtNetSansCompression()
    {
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/Sprites" });
        Assert.Greater(guids.Length, 20);
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            Assert.AreEqual(FilterMode.Point, importer.filterMode, path);
            Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression, path);
            Assert.AreEqual(TextureImporterType.Sprite, importer.textureType, path);
            Assert.IsFalse(importer.mipmapEnabled, path);
        }
    }

    [Test] public void LeControllerDeNoaContientLesEtatsUtilises()
    {
        GameObject root = PrefabUtility.LoadPrefabContents("Assets/Prefabs/Player.prefab");
        try
        {
            var controller = root.GetComponent<Animator>().runtimeAnimatorController as AnimatorController;
            Assert.IsNotNull(controller, "Noa n'a pas de controller d'animation");
            var states = controller.layers.SelectMany(l => l.stateMachine.states).Select(s => s.state.name).ToArray();
            foreach (string needed in new[] { Player.WalkState, Player.HeavyState, Player.VeryHeavyState })
                CollectionAssert.Contains(states, needed, "état d'animation absent : " + needed);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
}
