using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using NutriRun.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// Joue la scène et enregistre des captures PNG (jeu + interface) à 16:9 et 20:9 pour relire le rendu à l'œil.
/// Dossier : variable d'environnement NUTRIRUN_CAPTURES, sinon Logs/captures dans le projet.
/// L'interface est en « Overlay » : le temps de la capture, ses canvas passent en « Screen Space - Camera ».
/// </summary>
[Category("Captures")]
public class CaptureTests : PlayTestBase
{
    static string Folder
    {
        get
        {
            string folder = System.Environment.GetEnvironmentVariable("NUTRIRUN_CAPTURES");
            if (string.IsNullOrEmpty(folder)) folder = Path.Combine(Application.dataPath, "..", "Logs", "captures");
            Directory.CreateDirectory(folder);
            return folder;
        }
    }

    // Prend une capture de la caméra principale (et de tous les canvas) dans une image de la taille demandée.
    static IEnumerator Shot(string name, int width, int height)
    {
        Camera cam = Camera.main;
        var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
        var restore = new List<Canvas>();
        cam.targetTexture = rt;
        cam.GetComponent<adapScreen>().Fit(width, height);   // même cadrage que sur un écran de cette taille
        foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude))
        {
            if (!canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay) continue;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            restore.Add(canvas);
        }
        yield return null;
        yield return null;
        Canvas.ForceUpdateCanvases();
        cam.Render();

        RenderTexture.active = rt;
        var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
        texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        texture.Apply();
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(Folder, name + ".png"), texture.EncodeToPNG());
        Object.Destroy(texture);

        cam.targetTexture = null;
        foreach (Canvas canvas in restore) canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        rt.Release();
        Object.Destroy(rt);
    }

    // Fait jouer le robot pendant un temps de jeu donné.
    void Play(float seconds)
    {
        for (float t = 0f; t < seconds && manager.Run.State == RunState.Playing; t += 0.05f)
        {
            BotPilot.Steer(manager, false);
            if (manager.Run.Energy.Value < 45f) manager.Run.Energy.Add(20f);
            manager.Step(0.05f);
        }
    }

    [UnityTest]
    public IEnumerator CapturesDuJeu([Values(1920, 2400)] int width)
    {
        const int height = 1080;
        string size = width == 1920 ? "16x9" : "20x9";

        SceneManager.LoadScene("menu");
        yield return null;
        yield return null;
        yield return Shot("menu_" + size, width, height);

        yield return LoadLevel(3);
        yield return Shot("jeu_depart_" + size, width, height);

        manager.enabled = false;
        Play(7f);
        manager.Eat(FoodCatalog.Find("pomme"));
        manager.Hud.ResetView();
        manager.Eat(FoodCatalog.Find("riz"));
        manager.Eat(FoodCatalog.Find("lait"));
        manager.Step(0.05f);
        yield return Shot("jeu_serie_halo_" + size, width, height);

        Play(8f);
        manager.Hud.Say("Le saviez-vous ? " + FoodFacts.Text(FactTopic.Vegetable));
        manager.Eat(FoodCatalog.Find("soda"));
        yield return Shot("jeu_bulle_malbouffe_" + size, width, height);

        manager.Hud.ResetView();
        Object.FindAnyObjectByType<MicrobeSpawner>().Spawn(manager.Noa.laneY[0]);
        int resolved = manager.Run.WavesHit + manager.Run.WavesBlocked;
        while (manager.Run.WavesHit + manager.Run.WavesBlocked == resolved && manager.Run.State == RunState.Playing)
        {
            if (manager.Run.Energy.Value < 45f) manager.Run.Energy.Add(20f);
            manager.Step(0.05f);
        }
        yield return Shot("jeu_vague_arrivee_sur_noa_" + size, width, height);

        while (!manager.Run.OnHill && manager.Run.State == RunState.Playing) Play(1f);
        Play(2f);
        yield return Shot("jeu_montee_" + size, width, height);

        while (manager.Run.Progress < 0.965f && manager.Run.State == RunState.Playing) Play(1f);
        yield return Shot("jeu_arrivee_proche_" + size, width, height);

        while (manager.Run.State == RunState.Playing) Play(0.5f);
        yield return Shot("jeu_arrivee_" + size, width, height);
        manager.enabled = true;
        yield return new WaitForSecondsRealtime(1.8f);
        yield return Shot("ecran_victoire_" + size, width, height);

        yield return LoadLevel(5);
        manager.TogglePause();
        yield return Shot("ecran_pause_" + size, width, height);
        manager.TogglePause();

        manager.Eat(FoodCatalog.Find("pomme"));
        manager.Eat(FoodCatalog.Find("burger"));
        manager.Eat(FoodCatalog.Find("soda"));
        manager.Run.Energy.Add(-200f);
        manager.Step(0.05f);
        yield return Shot("ecran_defaite_" + size, width, height);
    }
}
