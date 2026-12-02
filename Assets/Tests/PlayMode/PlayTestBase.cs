using System.Collections;
using NUnit.Framework;
using NutriRun.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Charge la scène Level et donne quelques outils communs aux tests de jeu.</summary>
public abstract class PlayTestBase
{
    protected GameManager manager;

    [OneTimeSetUp]
    public void ScenesDansLesBuildSettings()
    {
        Assert.GreaterOrEqual(SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/Level.unity"), 0,
            "Level absent des Build Settings : lancer NutriRun > Configurer les scènes");
        Assert.GreaterOrEqual(SceneUtility.GetBuildIndexByScenePath("Assets/Scenes/menu.unity"), 0, "menu absent des Build Settings");
    }

    protected IEnumerator LoadLevel(int seed = 0)
    {
        SceneManager.LoadScene("Level");
        yield return null;
        yield return null;
        manager = GameManager.Instance;
        Assert.IsNotNull(manager, "GameManager absent de la scène Level");
        if (seed != 0) manager.StartRun(seed);
    }

    protected void Advance(float seconds, bool keepAlive = false)
    {
        for (float t = 0f; t < seconds && manager.Run.State == RunState.Playing; t += 0.05f)
        {
            if (keepAlive && manager.Run.Energy.Value < 50f) manager.Run.Energy.Add(25f);
            manager.Step(0.05f);
        }
    }
}

/// <summary>Joueur automatique : regarde la prochaine rangée et choisit une voie.</summary>
public static class BotPilot
{
    static float lastMove;

    /// <param name="starving">true : évite tous les aliments (pour perdre à coup sûr).</param>
    public static void Steer(GameManager manager, bool starving)
    {
        GameRun run = manager.Run;
        if (run.Time < lastMove) lastMove = 0f;   // nouvelle partie
        if (run.Time - lastMove < 0.25f) return;
        float next = float.MaxValue;
        foreach (MovingSprites item in manager.Items)
        {
            float ahead = item.Distance - run.Distance;
            if (ahead > -0.3f && ahead < next) next = ahead;
        }
        if (next == float.MaxValue) return;

        int lane = manager.Noa.Lane, best = lane;
        float bestScore = float.MinValue;
        for (int l = 0; l < 3; l++)
        {
            float score = -0.1f * Mathf.Abs(l - lane);
            foreach (MovingSprites item in manager.Items)
            {
                if (item.Lane != l || Mathf.Abs(item.Distance - run.Distance - next) > 0.01f) continue;
                score += starving ? -10f : Value(item.Food.Kind, run.Energy.Value);
            }
            if (score > bestScore) { bestScore = score; best = l; }
        }
        if (best != lane && manager.Noa.ChangeLane(best > lane ? 1 : -1)) lastMove = run.Time;
    }

    static float Value(FoodKind kind, float energy)
    {
        switch (kind)
        {
            case FoodKind.Balanced: return energy > 80f ? -1f : 10f;
            case FoodKind.Water: return 4f;
            default: return -5f;
        }
    }
}
