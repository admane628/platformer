using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static partial class NutriRunSetup
{
    static void ConfigureLevel()
    {
        Scene scene = EditorSceneManager.OpenScene(LevelPath, OpenSceneMode.Single);

        // ancienne interface posée à la main (mal placée) : remplacée par HudController
        foreach (GameObject root in scene.GetRootGameObjects())
            if (root.name == "Canvas" || root.name == "icone_energie_0" || root.name == "bouton_pause_0")
                Object.DestroyImmediate(root);

        Player player = Find<Player>();
        player.transform.position = new Vector3(-5f, player.laneY[1], 0f);
        PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
        SpriteRenderer body = player.GetComponent<SpriteRenderer>();
        body.sortingOrder = 15;
        PrefabUtility.RecordPrefabInstancePropertyModifications(body);
        Rigidbody2D rigidbody = player.GetComponent<Rigidbody2D>();
        if (rigidbody != null)
        {
            rigidbody.simulated = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(rigidbody);
        }

        Generator[] generators = Object.FindObjectsByType<Generator>(FindObjectsInactive.Include);
        Generator good = generators.First(g => g.spriteFolder == "Sprites/food");
        Generator bad = generators.First(g => g.spriteFolder == "Sprites/badfood");

        GameObject host = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "GameManager") ?? new GameObject("GameManager");
        GameManager manager = Ensure<GameManager>(host);
        HudController hud = Ensure<HudController>(host);
        Ensure<AudioSource>(host).playOnAwake = false;
        SfxPlayer sfx = Ensure<SfxPlayer>(host);

        Set(manager, "player", player);
        Set(manager, "goodGenerator", good);
        Set(manager, "badGenerator", bad);
        Set(manager, "microbes", Find<MicrobeSpawner>());
        Set(manager, "background", Find<BackgroundScroller>());
        Set(manager, "hud", hud);
        Set(manager, "sfx", sfx);
        Set(manager, "glowSprite", AssetDatabase.LoadAssetAtPath<Sprite>(GlowPath));
        Set(manager, "finishFlagSprite", SpriteAt("icone_drapeau.png"));

        hud.gaugeSprite = SpriteAt("jauge_energie_fond.png");
        hud.cursorSprite = SpriteAt("jauge_energie_curseur.png");
        hud.arrowSprite = SpriteAt("fléche.png");
        hud.energyIcon = SpriteAt("icone_energie.png");
        hud.routeBackSprite = SpriteAt("jauge_route_fond.png");
        hud.routeFillSprite = SpriteAt("jauge_route_rempli.png");
        hud.headSprite = SpriteAt("icone_tete.png");
        hud.flagSprite = SpriteAt("icone_drapeau.png");
        hud.dotFullSprite = SpriteAt("pastille_pleine.png");
        hud.dotEmptySprite = SpriteAt("pastille_vide.png");
        hud.playSprite = SpriteAt("bouton_play.png");
        hud.pauseSprite = SpriteAt("bouton_pause.png");
        EditorUtility.SetDirty(hud);

        // le décor défile par coordonnées de texture : mode Repeat réglé une fois pour toutes à l'import
        foreach (RawImage image in Object.FindObjectsByType<RawImage>(FindObjectsInactive.Include))
        {
            image.raycastTarget = false;
            string texturePath = image.texture != null ? AssetDatabase.GetAssetPath(image.texture) : null;
            var importer = string.IsNullOrEmpty(texturePath) ? null : AssetImporter.GetAtPath(texturePath) as TextureImporter;
            if (importer != null && importer.wrapMode != TextureWrapMode.Repeat)
            {
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.SaveAndReimport();
            }
        }

        EventSystem events = Object.FindAnyObjectByType<EventSystem>();
        if (events == null) events = new GameObject("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();
        StandaloneInputModule old = events.GetComponent<StandaloneInputModule>();
        if (old != null) Object.DestroyImmediate(old);
        InputSystemUIInputModule module = Ensure<InputSystemUIInputModule>(events.gameObject);
        if (module.actionsAsset == null) module.AssignDefaultActions();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static void ConfigureMenu()
    {
        Scene scene = EditorSceneManager.OpenScene(MenuPath, OpenSceneMode.Single);
        var click = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sprites/some-part-of-the-weapon-or-equipment-came-off.mp3");
        foreach (BoutonMenu button in Object.FindObjectsByType<BoutonMenu>(FindObjectsInactive.Include))
        {
            AudioSource source = Ensure<AudioSource>(button.gameObject);
            source.playOnAwake = false;
            Set(button, "audioSource", source);
            Set(button, "sonClic", click);
        }

        // le décor du menu est prévu en 16:9 (18 x 10,125 unités) : sur 20:9 le titre reste visible
        foreach (adapScreen screen in Object.FindObjectsByType<adapScreen>(FindObjectsInactive.Include))
        {
            screen.hauteurDecor = 10.125f;
            EditorUtility.SetDirty(screen);
        }

        // le fond du menu est un Sprite Renderer : le RawImage vide et son défilement ne servaient à rien
        foreach (BackgroundScroller scroller in Object.FindObjectsByType<BackgroundScroller>(FindObjectsInactive.Include))
        {
            RawImage image = scroller.GetComponent<RawImage>();
            Object.DestroyImmediate(scroller);
            if (image != null) Object.DestroyImmediate(image);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static void ConfigureProject()
    {
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MenuPath, true),
            new EditorBuildSettingsScene(LevelPath, true)
        };
        PlayerSettings.productName = "NutriRun";
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.nutrirun.game");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
    }
}
