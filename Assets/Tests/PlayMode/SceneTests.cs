using System.Collections;
using NUnit.Framework;
using NutriRun.Core;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class SceneTests : PlayTestBase
{
    [UnityTest] public IEnumerator DepartConformeAuGdd_BanniereEtBulleSuccessives()
    {
        yield return LoadLevel();
        Assert.AreEqual(60f, manager.Run.Energy.Value, 1f);
        Assert.AreEqual(1, manager.Noa.Lane);
        Assert.AreEqual(-5f, manager.PlayerX, 0.01f);
        Assert.IsNotNull(GameObject.Find("HUD"));
        StringAssert.Contains("Zone", manager.Hud.BannerText);
        Assert.AreEqual("", manager.Hud.BubbleText, "la bulle ne doit pas se superposer à la bannière de zone");
        yield return new WaitForSeconds(3.2f);
        Assert.AreEqual("", manager.Hud.BannerText);
        StringAssert.Contains("Dr Lila", manager.Hud.BubbleText);
    }

    [UnityTest] public IEnumerator AlimentsApparaissentAvecImageEtDefilent()
    {
        yield return LoadLevel();
        Advance(3f, true);
        Assert.Greater(manager.Items.Count, 0);
        foreach (MovingSprites item in manager.Items) Assert.IsNotNull(item.GetComponent<SpriteRenderer>().sprite);
        MovingSprites first = manager.Items[manager.Items.Count - 1];
        float x = first.transform.position.x;
        Advance(0.2f, true);
        Assert.Less(first.transform.position.x, x);
    }

    [UnityTest] public IEnumerator AlimentsEquilibresBrillentEtLaMalbouffeNon()
    {
        yield return LoadLevel();
        MovingSprites apple = manager.SpawnFood(FoodCatalog.Find("pomme"), 0, manager.Run.Distance + 8f);
        MovingSprites soda = manager.SpawnFood(FoodCatalog.Find("soda"), 2, manager.Run.Distance + 8f);
        Assert.IsTrue(apple.transform.Find("Eclat").gameObject.activeSelf);
        Assert.IsFalse(soda.transform.Find("Eclat").gameObject.activeSelf);
    }

    [UnityTest] public IEnumerator MangerSurSaVoie_MaisPasSurLaVoisine()
    {
        yield return LoadLevel();
        int before = manager.Run.BalancedEaten;
        manager.SpawnFood(FoodCatalog.Find("pomme"), manager.Noa.Lane, manager.Run.Distance + 0.4f);
        manager.Step(0.05f);
        Assert.AreEqual(before + 1, manager.Run.BalancedEaten);
        int junk = manager.Run.JunkEaten;
        manager.SpawnFood(FoodCatalog.Find("soda"), (manager.Noa.Lane + 1) % 3, manager.Run.Distance + 0.4f);
        manager.Step(0.05f);
        Assert.AreEqual(junk, manager.Run.JunkEaten);
    }

    [UnityTest] public IEnumerator ChangementDeVoieDeplaceNoa()
    {
        yield return LoadLevel();
        Assert.IsTrue(manager.Noa.ChangeLane(-1));
        Assert.IsFalse(manager.Noa.ChangeLane(-1));
        yield return new WaitForSeconds(0.4f);
        Assert.AreEqual(manager.Noa.laneY[0], manager.Noa.transform.position.y, 0.05f);
    }

    [UnityTest] public IEnumerator PauseArreteLaPartie_EtBoutonsFonctionnent()
    {
        yield return LoadLevel();
        manager.TogglePause();
        float d = manager.Run.Distance;
        yield return new WaitForSecondsRealtime(0.3f);
        Assert.AreEqual(d, manager.Run.Distance);
        Assert.IsTrue(manager.Hud.PauseVisible);
        manager.TogglePause();
        yield return new WaitForSeconds(0.2f);
        Assert.Greater(manager.Run.Distance, d);

        manager.Hud.PauseButton.onClick.Invoke();
        Assert.IsTrue(manager.Paused);
        manager.Hud.ResumeButton.onClick.Invoke();
        Assert.IsFalse(manager.Paused);
    }

    [UnityTest] public IEnumerator PauseAutomatiqueQuandLApplicationPerdLeFocus()
    {
        yield return LoadLevel();
        manager.gameObject.SendMessage("OnApplicationPause", true);
        Assert.IsTrue(manager.Paused);
        Assert.IsTrue(manager.Hud.PauseVisible);
    }

    [UnityTest] public IEnumerator PremiereFicheParGroupe_PuisPlusJamaisLaMeme()
    {
        yield return LoadLevel();
        manager.Hud.ResetView();
        manager.Eat(FoodCatalog.Find("pomme"));
        yield return null;
        StringAssert.Contains("Le saviez-vous ?", manager.Hud.BubbleText);
        StringAssert.Contains("fruits", manager.Hud.BubbleText);
        manager.Hud.ResetView();
        manager.Eat(FoodCatalog.Find("banane"));
        yield return null;
        Assert.AreEqual("", manager.Hud.BubbleText);
    }

    [UnityTest] public IEnumerator UnMessagePrioritaireNEstPasEcraseParUnMoinsPrioritaire()
    {
        yield return LoadLevel();
        manager.Hud.ResetView();
        manager.Hud.Say("Série", 0.4f, 2);
        manager.Hud.Say("Coup de barre", 2f, 1);
        manager.Hud.SayLater("Fiche", 2f);
        StringAssert.Contains("Série", manager.Hud.BubbleText);
        yield return new WaitForSeconds(0.7f);
        StringAssert.Contains("Coup de barre", manager.Hud.BubbleText);
    }

    [UnityTest] public IEnumerator PriseDAlimentAffichePointsHaloEtSerie()
    {
        yield return LoadLevel();
        manager.Eat(FoodCatalog.Find("pomme"));
        Assert.AreEqual("+8", GameObject.Find("Flottant0").GetComponent<Text>().text);
        manager.Eat(FoodCatalog.Find("soda"));
        Assert.AreEqual("+20", GameObject.Find("Flottant1").GetComponent<Text>().text);
        float stacked = GameObject.Find("Flottant1").GetComponent<RectTransform>().anchoredPosition.y;
        Assert.AreNotEqual(GameObject.Find("Flottant0").GetComponent<RectTransform>().anchoredPosition.y, stacked, "les textes rapprochés doivent s'empiler");
        manager.Eat(FoodCatalog.Find("riz"));
        manager.Eat(FoodCatalog.Find("carottes")); manager.Eat(FoodCatalog.Find("lait"));   // soda a cassé la série : on la refait
        manager.Eat(FoodCatalog.Find("salade"));
        Assert.IsTrue(manager.Run.Shielded, "série réussie attendue");
        manager.Step(0.05f);
        Assert.IsTrue(GameObject.Find("HaloBouclier").GetComponent<SpriteRenderer>().enabled);
    }

    [UnityTest] public IEnumerator VagueSubieDonneUnFlashRougeEtMoins8()
    {
        yield return LoadLevel();
        float before = manager.Run.Energy.Value;
        Assert.IsFalse(manager.OnWaveReached());
        Assert.AreEqual(before - 8f, manager.Run.Energy.Value, 0.01f);
        Assert.IsNotNull(GameObject.Find("Flash"), "flash rouge absent");
        StringAssert.Contains("8", GameObject.Find("Flottant0").GetComponent<Text>().text);
    }

    [UnityTest] public IEnumerator MonteeMarqueeSurLaBarreEtLibelleFixePendantToutLaMontee()
    {
        yield return LoadLevel();
        Assert.IsNotNull(GameObject.Find("HUD").transform.Find("ZoneSure/Route/Fond/Montee"), "segment de montée absent de la barre de route");
        Assert.IsFalse(manager.Hud.HillLabelVisible);
        while (!manager.Run.OnHill && manager.Run.State == RunState.Playing) Advance(1f, true);
        Assert.IsTrue(manager.Run.OnHill);
        Assert.IsTrue(manager.Hud.HillLabelVisible);
        Advance(5f, true);
        Assert.IsTrue(manager.Hud.HillLabelVisible, "le libellé doit rester pendant toute la montée");
        while (manager.Run.OnHill && manager.Run.State == RunState.Playing) Advance(1f, true);
        Assert.IsFalse(manager.Hud.HillLabelVisible);
    }

    [UnityTest] public IEnumerator LaVoieBasseResteLibre_LesMessagesSontDansLeCiel()
    {
        yield return LoadLevel();
        manager.Hud.Say("Dr Lila parle", 5f);
        yield return null;
        Camera cam = Camera.main;
        float topLaneTop = cam.WorldToViewportPoint(new Vector3(0f, manager.Noa.laneY[0] + 0.9f, 0f)).y;   // haut de Noa sur la voie la plus haute
        var bubble = GameObject.Find("Bulle").GetComponent<RectTransform>();
        var corners = new Vector3[4];
        bubble.GetWorldCorners(corners);
        float bubbleBottom = corners[0].y / Screen.height;
        Assert.Greater(bubbleBottom, topLaneTop - 0.02f, "la bulle ne doit pas descendre sur les voies");
    }
}
