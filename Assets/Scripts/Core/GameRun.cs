using System.Collections.Generic;
using UnityEngine;

namespace NutriRun.Core
{
    public enum RunState { Playing, Won, Lost }
    public enum DefeatCause { None, Hill, JunkChain, LowEnergy }

    public struct TickResult
    {
        public float Crash;            // contrecoup appliqué (valeur négative) ou 0
        public bool WaveDue;
        public bool HillWarning;
        public bool HillStarted;
        public bool BecameExhausted;
        public bool BecameHeavy;
    }

    /// <summary>État complet d'une partie, sans dépendance à la scène : c'est lui que testent les tests unitaires.</summary>
    public class GameRun
    {
        public readonly ZoneConfig Zone;
        public readonly EnergySystem Energy = new EnergySystem();
        public readonly StreakSystem Streak = new StreakSystem();

        readonly List<float> junkTimes = new List<float>();
        float boostUntil = -1f, shieldUntil = -1f, nextWave;
        bool warned, hillAnnounced;
        EnergyState previous = EnergyState.Normal;

        public float Time { get; private set; }
        public float Distance { get; private set; }
        public RunState State { get; private set; }
        public DefeatCause Cause { get; private set; }
        public int BalancedEaten { get; private set; }
        public int JunkEaten { get; private set; }
        public int WavesBlocked { get; private set; }
        public int WavesHit { get; private set; }
        public float GreenTime { get; private set; }
        /// <summary>Fiche débloquée par le dernier aliment mangé (None si elle l'était déjà).</summary>
        public FactTopic NewFact { get; private set; }

        readonly List<FactTopic> factsSeen = new List<FactTopic>();
        /// <summary>Sujets des fiches « Le saviez-vous ? » rencontrées, dans l'ordre.</summary>
        public IReadOnlyList<FactTopic> FactsSeen { get { return factsSeen; } }

        public GameRun(ZoneConfig zone)
        {
            Zone = zone;
            nextWave = zone.WaveInterval;
        }

        public bool OnHill { get { return Distance >= Zone.HillStart && Distance < Zone.HillStart + Zone.HillLength; } }
        public float Progress { get { return Distance >= Zone.Length ? 1f : Distance / Zone.Length; } }
        public bool Boosted { get { return Time < boostUntil; } }
        public bool Shielded { get { return Time < shieldUntil; } }
        public float BoostRemaining { get { return Boosted ? boostUntil - Time : 0f; } }
        public float ShieldRemaining { get { return Shielded ? shieldUntil - Time : 0f; } }
        public float Speed { get { return Config.BaseSpeed * Energy.SpeedMultiplier * (Boosted ? Config.BoostSpeed : 1f); } }

        /// <summary>Score : distance + 100 par série réussie + 30 par seconde en zone verte.</summary>
        public int Score { get { return (int)Distance + 100 * Streak.Completed + (int)(30f * GreenTime); } }

        /// <summary>
        /// Vitesse la plus basse plausible de Noa d'ici à la distance donnée, sans compter l'élan : état actuel,
        /// baisse naturelle de l'énergie, contrecoups déjà programmés, prochaine vague, et pire effet possible de deux malbouffes mangées d'ici là. Sert à planifier l'équité.
        /// </summary>
        public float SlowestSpeedTo(float distance)
        {
            float horizon = Mathf.Max(distance - Distance, 0f) / (Config.BaseSpeed * Config.ExhaustedSpeed);
            float drain = OnHill ? Config.DrainHill : Config.DrainFlat;
            float energy = Energy.Value - drain * horizon + Energy.PendingWithin(Time, horizon);
            if (Zone.WaveInterval > 0f && nextWave - Time <= horizon) energy -= Config.WaveDamage;
            float factor = Energy.SpeedMultiplier;
            // une malbouffe mangée d'ici là peut alourdir Noa (gain immédiat) ou l'épuiser (contrecoups différés, deux au plus)
            if (Energy.Value + Config.JunkGain > Config.HeavyAbove) factor = Mathf.Min(factor, Config.HeavySpeed);
            if (energy + 2f * Config.JunkCrash < Config.ExhaustedBelow) factor = Mathf.Min(factor, Config.ExhaustedSpeed);
            return Config.BaseSpeed * factor;
        }

        public TickResult Tick(float dt)
        {
            var result = new TickResult();
            if (State != RunState.Playing || dt <= 0f) return result;

            Time += dt;
            Distance += Speed * dt;
            result.Crash = Energy.Tick(dt, Time, OnHill);
            if (Energy.InGreenZone) GreenTime += dt;

            if (!warned && Zone.HillLength > 0f && Distance < Zone.HillStart &&
                (Zone.HillStart - Distance) / Speed <= Config.HillWarning)
            {
                warned = true;
                result.HillWarning = true;
            }
            if (!hillAnnounced && OnHill)
            {
                hillAnnounced = true;
                result.HillStarted = true;
            }
            if (Zone.WaveInterval > 0f && Time >= nextWave)
            {
                nextWave += Zone.WaveInterval;
                result.WaveDue = Distance < Zone.Length - Config.WaveMargin;
            }

            EnergyState now = Energy.State;
            if (now != previous)
            {
                result.BecameExhausted = now == EnergyState.Exhausted;
                result.BecameHeavy = now == EnergyState.Heavy;
                previous = now;
            }

            CheckEnd();
            return result;
        }

        /// <summary>Mange un aliment ; renvoie true si la série vient d'être réussie.</summary>
        public bool Eat(FoodInfo food)
        {
            if (State != RunState.Playing || food == null) return false;
            Energy.Eat(food, Time);
            FactTopic topic = FoodFacts.TopicOf(food);
            NewFact = FactTopic.None;
            if (topic != FactTopic.None && !factsSeen.Contains(topic))
            {
                factsSeen.Add(topic);
                NewFact = topic;
            }
            if (food.Kind == FoodKind.Balanced) BalancedEaten++;
            if (food.Kind == FoodKind.Junk || food.Kind == FoodKind.Trap)
            {
                JunkEaten++;
                junkTimes.Add(Time);
            }
            bool success = Streak.Register(food, Time);
            if (success)
            {
                boostUntil = Time + Config.BoostDuration;
                shieldUntil = Time + Config.BoostDuration;
            }
            return success;
        }

        /// <summary>Une vague atteint le joueur ; renvoie true si le bouclier l'a repoussée.</summary>
        public bool ResolveWave()
        {
            if (State != RunState.Playing) return false;
            if (Shielded)
            {
                WavesBlocked++;
                return true;
            }
            WavesHit++;
            Energy.Add(-Config.WaveDamage);
            CheckEnd();
            return false;
        }

        void CheckEnd()
        {
            if (Energy.IsDepleted)
            {
                State = RunState.Lost;
                Cause = FindCause();
            }
            else if (Distance >= Zone.Length)
            {
                State = RunState.Won;
            }
        }

        DefeatCause FindCause()
        {
            if (OnHill) return DefeatCause.Hill;
            int recent = 0;
            foreach (float t in junkTimes) if (Time - t <= 20f) recent++;
            return recent >= 2 ? DefeatCause.JunkChain : DefeatCause.LowEnergy;
        }
    }
}
