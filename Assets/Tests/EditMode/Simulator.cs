using System.Collections.Generic;
using NutriRun.Core;
using UnityEngine;

namespace NutriRun.Tests
{
    public enum Bot { Attentive, Idle, JunkEater, Random }

    /// <summary>Joue une zone complète sans Unity (Core seul) avec un joueur automatique : sert à régler l'offre d'aliments.</summary>
    public static class Simulator
    {
        const float Dt = 0.05f;
        const float CatchWindow = 0.6f;     // identique à GameManager
        const float LaneChangeDelay = 0.25f; // un joueur humain change de voie au plus quatre fois par seconde

        public static GameRun Play(int seed, Bot bot)
        {
            float unused;
            return Play(seed, bot, out unused);
        }

        /// <param name="maxGapSeconds">Plus long temps passé entre deux rangées portant un aliment équilibré, mesuré dans la partie.</param>
        public static GameRun Play(int seed, Bot bot, out float maxGapSeconds)
        {
            maxGapSeconds = 0f;
            var balancedRows = new Queue<float>();
            float lastBalancedTime = 0f;
            var run = new GameRun(ZoneConfig.Market());
            var planner = new RowPlanner(run.Zone, seed);
            var random = new System.Random(seed * 7919 + 1);
            var road = new List<KeyValuePair<float, PlannedFood>>();
            float nextRow = 20f, waveAt = -1f, lastMove = 0f;
            int lane = 1;
            while (run.State == RunState.Playing && run.Time < 400f)
            {
                while (nextRow <= run.Distance + 17f && nextRow < run.Zone.Length - 4f)
                {
                    bool hasBalanced = false;
                    foreach (PlannedFood p in planner.NextRow(nextRow, run.Distance, run.Time, run.SlowestSpeedTo(nextRow)))
                    {
                        road.Add(new KeyValuePair<float, PlannedFood>(nextRow, p));
                        hasBalanced |= p.Food.Kind == FoodKind.Balanced;
                    }
                    if (hasBalanced) balancedRows.Enqueue(nextRow);
                    nextRow += Config.RowSpacing;
                }
                if (run.Time - lastMove > LaneChangeDelay)
                {
                    int target = Choose(bot, run, road, lane, random);
                    if (target != lane) { lane += target > lane ? 1 : -1; lastMove = run.Time; }
                }
                if (run.Tick(Dt).WaveDue) waveAt = run.Time + 2.2f;
                planner.Observe(run.Distance, run.Time);
                while (balancedRows.Count > 0 && run.Distance >= balancedRows.Peek())
                {
                    balancedRows.Dequeue();
                    maxGapSeconds = Mathf.Max(maxGapSeconds, run.Time - lastBalancedTime);
                    lastBalancedTime = run.Time;
                }   // la vague met environ 2 s à atteindre Noa
                for (int i = road.Count - 1; i >= 0; i--)
                {
                    float ahead = road[i].Key - run.Distance;
                    if (road[i].Value.Lane == lane && Mathf.Abs(ahead) <= CatchWindow) { run.Eat(road[i].Value.Food); road.RemoveAt(i); }
                    else if (ahead < -CatchWindow) road.RemoveAt(i);
                }
                if (waveAt > 0f && run.Time >= waveAt) { run.ResolveWave(); waveAt = -1f; }
            }
            return run;
        }

        static int Choose(Bot bot, GameRun run, List<KeyValuePair<float, PlannedFood>> road, int lane, System.Random random)
        {
            if (bot == Bot.Idle) return 1;
            if (bot == Bot.Random) return random.Next(8) == 0 ? Mathf.Clamp(lane + (random.Next(2) == 0 ? -1 : 1), 0, 2) : lane;
            if (road.Count == 0) return lane;

            float first = road[0].Key;
            int best = lane; float bestScore = float.MinValue;
            for (int l = 0; l < 3; l++)
            {
                float score = -0.1f * Mathf.Abs(l - lane);
                foreach (var item in road)
                {
                    if (item.Key != first || item.Value.Lane != l) continue;
                    score += Value(bot, item.Value.Food.Kind, run.Energy.Value);
                }
                if (score > bestScore) { bestScore = score; best = l; }
            }
            return best;
        }

        static float Value(Bot bot, FoodKind kind, float energy)
        {
            if (bot == Bot.JunkEater)
                return kind == FoodKind.Junk ? 10f : kind == FoodKind.Balanced ? 5f : 1f;
            switch (kind)
            {
                case FoodKind.Balanced: return energy > 62f ? -1f : 10f;   // vise la zone verte (40 à 70)
                case FoodKind.Water: return 4f;
                default: return -5f;
            }
        }
    }
}
