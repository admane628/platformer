using System.Collections.Generic;
using NUnit.Framework;
using NutriRun.Core;
using NutriRun.Tests;
using UnityEngine;

public class RunTests
{
    static FoodInfo F(string id) { return FoodCatalog.Find(id); }

    // 3 u/s : épuisé ; 3,6 : alourdi ; 6 : normal ; 7,5 : en élan
    [TestCase(3f)] [TestCase(3.6f)] [TestCase(6f)] [TestCase(7.5f)]
    public void PlanificateurEquiteEnSecondesEtVoieLibre(float speed)
    {
        for (int seed = 1; seed <= 200; seed++)
        {
            var planner = new RowPlanner(ZoneConfig.Market(), seed);
            float lastRow = 0f, observedTo = 0f;
            for (float d = 20f; d < 500f; d += Config.RowSpacing)
            {
                float player = d - 17f;
                for (float x = observedTo; x < player; x += speed * 0.05f) planner.Observe(x, x / speed);
                observedTo = player;
                List<PlannedFood> row = planner.NextRow(d, player, player / speed, speed);
                var lanes = new HashSet<int>();
                bool safe = false;
                foreach (PlannedFood p in row)
                {
                    Assert.IsTrue(lanes.Add(p.Lane), "deux aliments sur la même voie");
                    if (p.Food.Kind == FoodKind.Balanced)
                    {
                        Assert.LessOrEqual((d - lastRow) / speed, Config.MaxSecondsBetweenBalanced + 0.1f,
                            "plus de 8 s entre deux rangées équilibrées à " + speed + " u/s, graine " + seed);
                        lastRow = d;
                    }
                    if (p.Food.Kind == FoodKind.Balanced || p.Food.Kind == FoodKind.Water) safe = true;
                    Assert.AreNotEqual(FoodKind.Trap, p.Food.Kind, "la zone 2 n'a pas de piège");
                }
                if (row.Count == 3) Assert.IsTrue(safe, "trois voies sans bon choix");
                Assert.LessOrEqual((d + Config.RowSpacing - lastRow) / speed, Config.MaxSecondsBetweenBalanced + 0.1f,
                    "la rangée suivante serait atteinte plus de 8 s après le dernier équilibré, " + speed + " u/s, graine " + seed);
            }
        }
    }

    [Test] public void PremieresRangeesSansMalbouffeEtAvecDeuxGroupes()
    {
        for (int seed = 1; seed <= 200; seed++)
        {
            var planner = new RowPlanner(ZoneConfig.Market(), seed);
            var groups = new HashSet<FoodGroup>();
            for (int i = 0; i < Config.TutorialRows; i++)
                foreach (PlannedFood p in planner.NextRow(20f + i * Config.RowSpacing, 6f))
                {
                    Assert.AreEqual(FoodKind.Balanced, p.Food.Kind, "malbouffe dans le tutoriel, graine " + seed);
                    groups.Add(p.Food.Group);
                }
            Assert.GreaterOrEqual(groups.Count, 2, "moins de 2 groupes dans le tutoriel, graine " + seed);
        }
    }

    [Test] public void RepartitionDesRangees_60PourCentAUnAliment()
    {
        int one = 0, total = 0;
        for (int seed = 1; seed <= 200; seed++)
        {
            var planner = new RowPlanner(ZoneConfig.Market(), seed);
            for (int i = 0; i < 24; i++)
            {
                int count = planner.NextRow(20f + i * Config.RowSpacing, 6f).Count;
                if (i < Config.TutorialRows) continue;
                total++;
                if (count == 1) one++;
            }
        }
        Assert.That(one / (float)total, Is.InRange(0.55f, 0.65f));
    }

    [Test] public void LesAlimentsSontDe65PourCentEquilibres_EtPeuDEau()
    {
        int balanced = 0, water = 0, total = 0;
        for (int seed = 1; seed <= 300; seed++)
        {
            var planner = new RowPlanner(ZoneConfig.Market(), seed);
            for (int i = 0; i < 24; i++)
                foreach (PlannedFood p in planner.NextRow(20f + i * Config.RowSpacing, 6f))
                {
                    if (i < Config.TutorialRows) continue;
                    total++;
                    if (p.Food.Kind == FoodKind.Balanced) balanced++;
                    if (p.Food.Kind == FoodKind.Water) water++;
                }
        }
        Debug.Log("OFFRE equilibres=" + (balanced / (float)total).ToString("0.000") + " eau=" + (water / (float)total).ToString("0.000"));
        Assert.That(balanced / (float)total, Is.InRange(0.64f, 0.72f));
        Assert.Less(water / (float)total, 0.07f);
    }

    [Test] public void LaPlusLongueSerie_EauNeutre_MalbouffeRemetAZero()
    {
        var run = new GameRun(ZoneConfig.Market());
        foreach (string id in new[] { "pomme", "eau", "riz", "carottes", "lait" }) run.Eat(F(id));
        Assert.AreEqual(4, run.Streak.LongestChain);
        run.Eat(F("soda")); run.Eat(F("pomme")); run.Eat(F("riz"));
        Assert.AreEqual(4, run.Streak.LongestChain, "la plus longue série ne diminue pas");
        for (int i = 0; i < 4; i++) run.Eat(F("salade"));
        Assert.AreEqual(6, run.Streak.LongestChain);
    }

    [Test] public void VagueRetire8_SaufAvecBouclier()
    {
        var run = new GameRun(ZoneConfig.Market());
        Assert.IsFalse(run.ResolveWave());
        Assert.AreEqual(52f, run.Energy.Value, 0.001f);
        run.Eat(F("pomme")); run.Eat(F("riz")); Assert.IsTrue(run.Eat(F("carottes")));
        float before = run.Energy.Value;
        Assert.IsTrue(run.Shielded && run.Boosted);
        Assert.IsTrue(run.ResolveWave());
        Assert.AreEqual(before, run.Energy.Value);
        Assert.AreEqual(Config.BaseSpeed * run.Energy.SpeedMultiplier * 1.25f, run.Speed, 0.001f);
    }

    [Test] public void VaguesToutesLes12Secondes_EtAnnonceDeLaMontee()
    {
        var run = new GameRun(ZoneConfig.Market());
        int waves = 0, warnings = 0, hills = 0; float firstWave = 0f, warnAt = 0f, hillAt = 0f;
        while (run.State == RunState.Playing && run.Time < 200f)
        {
            if (run.Energy.Value < 50f) run.Energy.Add(20f);
            TickResult t = run.Tick(0.05f);
            if (t.WaveDue) { waves++; if (waves == 1) firstWave = run.Time; }
            if (t.HillWarning) { warnings++; warnAt = run.Time; }
            if (t.HillStarted) { hills++; hillAt = run.Time; }
        }
        Assert.AreEqual(RunState.Won, run.State);
        Assert.AreEqual(12f, firstWave, 0.1f);
        Assert.GreaterOrEqual(waves, 4);
        Assert.AreEqual(1, warnings); Assert.AreEqual(1, hills);
        Assert.AreEqual(Config.HillWarning, hillAt - warnAt, 0.5f);
    }

    [Test] public void DefaiteEnergieBasse_PuisPlusRienNeBouge()
    {
        var run = new GameRun(ZoneConfig.Market());
        while (run.State == RunState.Playing) run.Tick(0.05f);
        Assert.AreEqual(RunState.Lost, run.State);
        Assert.AreEqual(DefeatCause.LowEnergy, run.Cause);
        float d = run.Distance; run.Tick(1f); Assert.AreEqual(d, run.Distance);
    }

    [Test] public void DefaiteApresEnchainementDeMalbouffe()
    {
        var run = new GameRun(ZoneConfig.Market());
        run.Eat(F("soda")); run.Eat(F("donut"));
        run.Energy.Add(-200f); run.ResolveWave();
        Assert.AreEqual(DefeatCause.JunkChain, run.Cause);
        StringAssert.Contains("malbouffe", DrLila.Advice(run.Cause).ToLower());
    }

    [Test] public void ScoreCompteDistanceSerieEtZoneVerte()
    {
        var run = new GameRun(ZoneConfig.Market());
        for (int i = 0; i < 20; i++) run.Tick(0.05f);
        run.Eat(F("pomme")); run.Eat(F("riz")); Assert.IsTrue(run.Eat(F("carottes")));
        Assert.AreEqual(1, run.Streak.Completed);
        Assert.AreEqual((int)run.Distance + 100 + (int)(30f * run.GreenTime), run.Score);
        Assert.Greater(run.GreenTime, 0f);
    }

    [Test] public void FicheDebloqueeUneSeuleFoisParGroupe()
    {
        var run = new GameRun(ZoneConfig.Market());
        run.Eat(F("pomme"));
        Assert.AreEqual(FactTopic.Fruit, run.NewFact);
        run.Eat(F("banane"));
        Assert.AreEqual(FactTopic.None, run.NewFact);
        run.Eat(F("eau")); Assert.AreEqual(FactTopic.Water, run.NewFact);
        run.Eat(F("soda")); Assert.AreEqual(FactTopic.JunkSugar, run.NewFact);
        run.Eat(F("burger")); Assert.AreEqual(FactTopic.JunkFat, run.NewFact);
        CollectionAssert.AreEqual(new[] { FactTopic.Fruit, FactTopic.Water, FactTopic.JunkSugar, FactTopic.JunkFat }, run.FactsSeen);
    }

    [Test] public void ToutAlimentDuCatalogueAUneFicheNonVide()
    {
        foreach (FoodInfo food in FoodCatalog.All)
        {
            FactTopic topic = FoodFacts.TopicOf(food);
            Assert.AreNotEqual(FactTopic.None, topic, food.Id);
            Assert.IsNotEmpty(FoodFacts.Text(topic), food.Id);
        }
    }

    // 8 s du GDD, en secondes de partie ; 0,1 s de marge = deux pas de simulation (0,05 s) pour l'instant d'arrivée sur la rangée
    const float Limit = Config.MaxSecondsBetweenBalanced + 0.1f;

    static void Gap(float[] max, int[] over, int bot, float gap)
    {
        max[bot] = Mathf.Max(max[bot], gap);
        if (gap > Limit) over[bot]++;
    }

    [Test] public void Equilibrage_SurDeuxCentsGraines()
    {
        const int Seeds = 200;
        int attentive = 0, idle = 0, junkWins = 0, randomWins = 0;
        float duration = 0f, attentiveScore = 0f, junkScore = 0f;
        var maxGap = new float[4]; var over = new int[4];
        for (int seed = 1; seed <= Seeds; seed++)
        {
            float gap;
            GameRun good = Simulator.Play(seed, Bot.Attentive, out gap);
            Gap(maxGap, over, 0, gap);
            if (good.State == RunState.Won) { attentive++; duration += good.Time; }
            attentiveScore += good.Score;
            if (Simulator.Play(seed, Bot.Idle, out gap).State == RunState.Won) idle++;
            Gap(maxGap, over, 1, gap);
            if (Simulator.Play(seed, Bot.Random, out gap).State == RunState.Won) randomWins++;
            Gap(maxGap, over, 2, gap);
            GameRun junk = Simulator.Play(seed, Bot.JunkEater, out gap);
            Gap(maxGap, over, 3, gap);
            if (junk.State == RunState.Won) junkWins++;
            junkScore += junk.Score;
        }
        float mean = duration / Mathf.Max(1, attentive);
        Debug.Log("EQUILIBRAGE attentif=" + attentive + "/" + Seeds + " immobile=" + idle + "/" + Seeds +
                  " aleatoire=" + randomWins + "/" + Seeds + " malbouffe=" + junkWins + "/" + Seeds +
                  " duree=" + mean.ToString("0.0") + " s scoreAttentif=" + (attentiveScore / Seeds).ToString("0") +
                  " scoreMalbouffe=" + (junkScore / Seeds).ToString("0") + " ecartMax(attentif/immobile/aleatoire/malbouffe)=" + maxGap[0].ToString("0.00") + "/" + maxGap[1].ToString("0.00") + "/" +
                  maxGap[2].ToString("0.00") + "/" + maxGap[3].ToString("0.00") + " s, graines au-dessus de " + Limit + " s=" + over[0] + "/" + over[1] + "/" + over[2] + "/" + over[3]);
        string[] names = { "attentif", "immobile", "aléatoire", "malbouffe" };
        for (int b = 0; b < 4; b++)
            Assert.AreEqual(0, over[b], "écart de plus de " + Limit + " s entre deux rangées équilibrées, joueur " + names[b] + " (max " + maxGap[b].ToString("0.00") + " s)");
        Assert.GreaterOrEqual(attentive, 0.85f * Seeds, "un joueur attentif doit presque toujours gagner");
        Assert.LessOrEqual(idle, 0.15f * Seeds, "ne rien faire ne doit pas suffire");
        Assert.That(mean, Is.InRange(70f, 110f), "durée moyenne d'une zone");
        Assert.Less(junkScore, attentiveScore, "le joueur qui mange de la malbouffe ne doit pas battre l'attentif en score");
    }
}
