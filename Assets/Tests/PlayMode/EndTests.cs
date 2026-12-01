using System.Collections;
using NUnit.Framework;
using NutriRun.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class EndTests : PlayTestBase
{
    [UnityTest] public IEnumerator DefaiteAffichee_AvecConseilEtFiches_PuisRejouer()
    {
        yield return LoadLevel();
        manager.Eat(FoodCatalog.Find("pomme"));
        manager.Eat(FoodCatalog.Find("soda"));
        manager.Run.Energy.Add(-200f);
        manager.Step(0.05f);
        Assert.AreEqual(RunState.Lost, manager.Run.State);
        Assert.IsTrue(manager.Hud.EndVisible);
        Assert.AreEqual("Énergie trop basse", manager.Hud.EndTitle);
        StringAssert.Contains("Dr Lila", manager.Hud.EndBody);
        StringAssert.Contains("Le saviez-vous ?", manager.Hud.EndBody);
        StringAssert.Contains(FoodFacts.Text(FactTopic.Fruit), manager.Hud.EndBody);
        StringAssert.Contains(FoodFacts.Text(FactTopic.JunkSugar), manager.Hud.EndBody);

        manager.Hud.RestartButton.onClick.Invoke();
        Assert.IsFalse(manager.Hud.EndVisible);
        Assert.AreEqual(60f, manager.Run.Energy.Value, 1f);
        Assert.AreEqual(0f, manager.Run.Distance, 0.5f);
    }

    [UnityTest] public IEnumerator ApresLaFin_PlusDeSpawnNiDePriseNiDeVague()
    {
        yield return LoadLevel();
        Advance(5f, true);
        manager.Run.Energy.Add(-200f);
        manager.Step(0.05f);
        Assert.AreEqual(RunState.Lost, manager.Run.State);
        int items = manager.Items.Count, eaten = manager.Run.BalancedEaten;
        manager.Step(2f);
        manager.Eat(FoodCatalog.Find("pomme"));
        Assert.AreEqual(items, manager.Items.Count);
        Assert.AreEqual(eaten, manager.Run.BalancedEaten);
        Assert.IsFalse(manager.OnWaveReached());
        Assert.AreEqual(0, Object.FindAnyObjectByType<MicrobeSpawner>().ActiveCount);
    }

    [UnityTest] public IEnumerator PartieCompleteJusquALArrivee_LigneEtAnnonceAvantLEcranDeFin()
    {
        yield return LoadLevel();
        manager.enabled = false;   // c'est le test qui fait avancer la partie
        bool sawLine = false;
        int frames = 0;
        while (manager.Run.State == RunState.Playing && frames < 20000)
        {
            if (manager.Run.Energy.Value < 50f) manager.Run.Energy.Add(25f);
            manager.Step(0.05f);
            frames++;
            sawLine |= GameObject.Find("LigneArrivee") != null;
            if (frames % 4 == 0) yield return null;   // laisse vivre vagues et animations
        }
        Assert.AreEqual(RunState.Won, manager.Run.State);
        Assert.IsTrue(sawLine, "la ligne d'arrivée n'est jamais apparue");
        StringAssert.Contains("Arrivée", manager.Hud.BannerText);
        Assert.IsFalse(manager.Hud.EndVisible, "l'écran de fin vient après l'arrivée");
        manager.enabled = true;
        yield return new WaitForSecondsRealtime(1.8f);
        Assert.IsTrue(manager.Hud.EndVisible);
        Assert.AreEqual("Arrivé en forme !", manager.Hud.EndTitle);
        StringAssert.Contains("Séries réussies", manager.Hud.EndBody);
        StringAssert.Contains("Score", manager.Hud.EndBody);
        StringAssert.Contains("Le saviez-vous ?", manager.Hud.EndBody);
        StringAssert.Contains(ZoneConfig.Market().Fact, manager.Hud.EndBody);
    }

    [UnityTest] public IEnumerator VagueAtteintNoaEtRetireDeLEnergie()
    {
        yield return LoadLevel();
        var spawner = Object.FindAnyObjectByType<MicrobeSpawner>();
        MicrobeWave wave = spawner.Spawn(manager.Noa.laneY[0]);
        yield return new WaitForSeconds(3.5f);
        Assert.IsTrue(wave.Resolved);
        Assert.GreaterOrEqual(manager.Run.WavesHit, 1);
    }

    [UnityTest] public IEnumerator LeMenuLanceLaPartie()
    {
        SceneManager.LoadScene("menu");
        yield return null;
        yield return null;
        BoutonMenu play = null;
        foreach (BoutonMenu b in Object.FindObjectsByType<BoutonMenu>(FindObjectsInactive.Include))
            if (!b.IsQuit) play = b;
        Assert.IsNotNull(play, "bouton Jouer absent");
        Assert.AreEqual("Level", play.SceneName);
        play.Click();
        yield return new WaitForSecondsRealtime(1.5f);
        Assert.AreEqual("Level", SceneManager.GetActiveScene().name);
    }
}
