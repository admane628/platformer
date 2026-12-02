using System.Collections.Generic;
using UnityEngine;

namespace NutriRun.Core
{
    public enum EnergyState { Exhausted, Normal, Heavy }

    /// <summary>Jauge unique de 0 à 100 : baisse naturelle, gains, contrecoups différés, effet de l'eau.</summary>
    public class EnergySystem
    {
        struct Pending { public float Due; public float Amount; }

        readonly List<Pending> pending = new List<Pending>();
        float slowUntil = -1f;

        public float Value { get; private set; }

        public EnergySystem(float start = Config.StartEnergy) { Value = Mathf.Clamp(start, 0f, 100f); }

        public void Add(float amount) { Value = Mathf.Clamp(Value + amount, 0f, 100f); }

        public void Eat(FoodInfo food, float now)
        {
            Add(food.Immediate);
            if (food.Delayed < 0f)
            {
                Pending p; p.Due = now + Config.CrashDelay; p.Amount = food.Delayed;
                pending.Add(p);
            }
            if (food.Kind == FoodKind.Water) slowUntil = now + Config.WaterSlowDuration;
        }

        /// <summary>Somme (négative) des contrecoups qui tomberont dans les secondes à venir.</summary>
        public float PendingWithin(float now, float horizon)
        {
            float sum = 0f;
            for (int i = 0; i < pending.Count; i++) if (pending[i].Due <= now + horizon) sum += pending[i].Amount;
            return sum;
        }

        /// <summary>Avance d'un pas ; renvoie la somme (négative) des contrecoups appliqués.</summary>
        public float Tick(float dt, float now, bool onHill)
        {
            float drain = onHill ? Config.DrainHill : Config.DrainFlat;
            if (now < slowUntil) drain *= Config.WaterSlowFactor;
            Add(-drain * dt);

            float applied = 0f;
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                if (pending[i].Due > now) continue;
                applied += pending[i].Amount;
                Add(pending[i].Amount);
                pending.RemoveAt(i);
            }
            return applied;
        }

        public EnergyState State
        {
            get
            {
                if (Value < Config.ExhaustedBelow) return EnergyState.Exhausted;
                if (Value > Config.HeavyAbove) return EnergyState.Heavy;
                return EnergyState.Normal;
            }
        }

        public float SpeedMultiplier
        {
            get
            {
                if (State == EnergyState.Exhausted) return Config.ExhaustedSpeed;
                if (State == EnergyState.Heavy) return Config.HeavySpeed;
                return 1f;
            }
        }

        public bool IsDepleted { get { return Value <= 0f; } }
        public bool InGreenZone { get { return Value >= Config.GreenMin && Value <= Config.GreenMax; } }
    }
}
