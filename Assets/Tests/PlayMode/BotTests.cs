using System.Collections;
using NUnit.Framework;
using NutriRun.Core;
using UnityEngine;
using UnityEngine.TestTools;

/// <summary>Parties complètes jouées par un robot dans la vraie scène : une victoire et une défaite, sans erreur dans le journal.</summary>
public class BotTests : PlayTestBase
{
    // Joue une partie entière ; Unity fait échouer le test si une erreur ou une exception est écrite dans le journal.
    IEnumerator Play(int seed, bool starving)
    {
        yield return LoadLevel(seed);
        manager.enabled = false;   // le robot fait avancer la partie lui-même
        int steps = 0;
        while (manager.Run.State == RunState.Playing && steps < 20000)
        {
            BotPilot.Steer(manager, starving);
            manager.Step(0.05f);
            if (++steps % 3 == 0) yield return null;
        }
        manager.enabled = true;
        yield return new WaitForSecondsRealtime(1.8f);   // arrivée, puis écran de fin
        Debug.Log("BOT seed=" + seed + " etat=" + manager.Run.State + " duree=" + manager.Run.Time.ToString("0.0") +
                  " distance=" + Mathf.RoundToInt(manager.Run.Distance) + " score=" + manager.Run.Score +
                  " series=" + manager.Run.Streak.Completed + " vaguesSubies=" + manager.Run.WavesHit +
                  " vaguesBloquees=" + manager.Run.WavesBlocked);
    }

    [UnityTest] public IEnumerator BotAttentif_JoueUneZoneEtGagne()
    {
        yield return Play(3, false);
        Assert.AreEqual(RunState.Won, manager.Run.State);
        Assert.IsTrue(manager.Hud.EndVisible);
        Assert.AreEqual("Arrivé en forme !", manager.Hud.EndTitle);
        Assert.GreaterOrEqual(manager.Run.Streak.Completed, 1, "un joueur attentif réussit des séries");
    }

    [UnityTest] public IEnumerator BotAffame_JoueUneZoneEtPerd()
    {
        yield return Play(3, true);
        Assert.AreEqual(RunState.Lost, manager.Run.State);
        Assert.IsTrue(manager.Hud.EndVisible);
        Assert.AreEqual(DrLila.CauseLabel(manager.Run.Cause), manager.Hud.EndTitle);
        StringAssert.Contains(DrLila.Advice(manager.Run.Cause), manager.Hud.EndBody);
    }
}
