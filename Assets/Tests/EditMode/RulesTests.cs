using NUnit.Framework;
using NutriRun.Core;
using UnityEngine;

public class RulesTests
{
    static FoodInfo F(string id) { return FoodCatalog.Find(id); }
    static readonly FoodInfo Trap = new FoodInfo("jus", "Jus sucré", FoodKind.Trap);

    [Test] public void EnergieDepartEt_Bornes()
    {
        var e = new EnergySystem();
        Assert.AreEqual(60f, e.Value);
        e.Add(500f); Assert.AreEqual(100f, e.Value);
        e.Add(-500f); Assert.AreEqual(0f, e.Value);
        Assert.IsTrue(e.IsDepleted);
    }

    [TestCase(24.9f, EnergyState.Exhausted, 0.5f)]
    [TestCase(25f, EnergyState.Normal, 1f)]
    [TestCase(85f, EnergyState.Normal, 1f)]
    [TestCase(85.1f, EnergyState.Heavy, 0.6f)]
    public void EtatsEtVitesses(float value, EnergyState state, float speed)
    {
        var e = new EnergySystem(value);
        Assert.AreEqual(state, e.State);
        Assert.AreEqual(speed, e.SpeedMultiplier);
    }

    [Test] public void PerteDoubleeEnMontee()
    {
        var flat = new EnergySystem(60f); var hill = new EnergySystem(60f);
        flat.Tick(2f, 2f, false); hill.Tick(2f, 2f, true);
        Assert.AreEqual(57f, flat.Value, 0.001f);
        Assert.AreEqual(54f, hill.Value, 0.001f);
    }

    [Test] public void EauRalentitLaBaissePendantCinqSecondes()
    {
        var e = new EnergySystem(60f);
        e.Eat(F("eau"), 0f);
        e.Tick(2f, 2f, false);
        Assert.AreEqual(61.5f, e.Value, 0.001f);
        e.Tick(2f, 6f, false);
        Assert.AreEqual(58.5f, e.Value, 0.001f);
    }

    [Test] public void MalbouffeContrecoupApresQuatreSecondes()
    {
        var e = new EnergySystem(50f);
        e.Eat(F("burger"), 0f);
        Assert.AreEqual(70f, e.Value);
        Assert.AreEqual(0f, e.Tick(0f, 3.9f, false));
        Assert.AreEqual(-12f, e.Tick(0f, 4f, false));
        Assert.AreEqual(58f, e.Value, 0.001f);
    }

    [Test] public void PiegeDonne12PuisRetire8()
    {
        var e = new EnergySystem(50f);
        e.Eat(Trap, 0f); Assert.AreEqual(62f, e.Value);
        e.Tick(0f, 4f, false); Assert.AreEqual(54f, e.Value);
    }

    [Test] public void SerieAvecDeuxGroupes()
    {
        var s = new StreakSystem();
        Assert.IsFalse(s.Register(F("pomme"), 1f));
        Assert.IsFalse(s.Register(F("carottes"), 2f));
        Assert.IsTrue(s.Register(F("banane"), 3f));
    }

    [Test] public void TroisFruitsNeSuffisentPas_PuisUnLegumeReussit()
    {
        var s = new StreakSystem();
        s.Register(F("pomme"), 1f); s.Register(F("banane"), 2f);
        Assert.IsFalse(s.Register(F("pomme"), 3f));
        Assert.IsTrue(s.Register(F("salade"), 4f));
    }

    [Test] public void SerieExpireApresQuinzeSecondes()
    {
        var s = new StreakSystem();
        s.Register(F("pomme"), 0f); s.Register(F("riz"), 1f);
        Assert.IsFalse(s.Register(F("lait"), 20f));
        Assert.AreEqual(1, s.CountAt(20f));
    }

    [Test] public void EauNeutre_MalbouffeEtPiegeCassent()
    {
        var s = new StreakSystem();
        s.Register(F("pomme"), 1f); s.Register(F("riz"), 2f); s.Register(F("eau"), 3f);
        Assert.AreEqual(2, s.CountAt(3f));
        s.Register(F("soda"), 4f); Assert.AreEqual(0, s.CountAt(4f));
        s.Register(F("pomme"), 5f); s.Register(Trap, 6f); Assert.AreEqual(0, s.CountAt(6f));
        Assert.AreEqual(2, s.LongestChain);
    }

    [Test] public void ChaqueImageDeLEquipeEstClassee()
    {
        foreach (string folder in new[] { "Sprites/food", "Sprites/badfood" })
            foreach (Sprite sprite in Resources.LoadAll<Sprite>(folder))
                Assert.IsNotNull(F(sprite.texture.name), "image sans famille : " + sprite.texture.name);
    }

    [Test] public void ChaqueAlimentDuJeuAUneImage()
    {
        var names = new System.Collections.Generic.HashSet<string>();
        foreach (string folder in new[] { "Sprites/food", "Sprites/badfood" })
            foreach (Sprite sprite in Resources.LoadAll<Sprite>(folder)) names.Add(sprite.texture.name);
        foreach (FoodInfo food in FoodCatalog.All)
            Assert.IsTrue(names.Contains(food.Id), "aliment sans image : " + food.Id);
    }

    [TestCase(0f, 80f, -1)]
    [TestCase(0f, -80f, 1)]
    [TestCase(90f, 40f, 0)]
    [TestCase(0f, 5f, 0)]
    public void GlisserHautBas(float x, float y, int expected)
    {
        Assert.AreEqual(expected, LaneInput.Swipe(new Vector2(x, y), 0f));
    }
}
