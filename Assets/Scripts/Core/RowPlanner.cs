using System.Collections.Generic;
using UnityEngine;

namespace NutriRun.Core
{
    public struct PlannedFood
    {
        public int Lane;
        public FoodInfo Food;
    }

    /// <summary>Choisit les aliments de chaque rangée, avec la règle d'équité du GDD.</summary>
    public class RowPlanner
    {
        public const int Lanes = 3;

        readonly System.Random rng;
        readonly ZoneConfig zone;
        // temps réel (secondes de partie) où Noa a atteint la dernière rangée équilibrée, et rangées équilibrées encore devant elle
        float lastBalancedTime;
        readonly Queue<float> balancedAhead = new Queue<float>();
        float lastBalancedPlanned = -1f;

        public RowPlanner(ZoneConfig zone, int seed)
        {
            this.zone = zone;
            rng = new System.Random(seed);
        }

        readonly int[] lanes = { 0, 1, 2 };
        int rowIndex;

        /// <summary>À appeler à chaque pas de jeu : note à quel instant réel Noa atteint chaque rangée équilibrée.</summary>
        public void Observe(float playerDistance, float now)
        {
            while (balancedAhead.Count > 0 && balancedAhead.Peek() <= playerDistance)
            {
                balancedAhead.Dequeue();
                lastBalancedTime = now;
            }
        }

        /// <summary>Planification à vitesse constante, Noa 17 u avant la rangée (sans suivi du temps réel) : pour les tests de répartition.</summary>
        public List<PlannedFood> NextRow(float distance, float speed)
        {
            float player = distance - 17f;
            return NextRow(distance, player, player / speed, speed);
        }

        /// <summary>
        /// Aliments de la rangée située à cette distance. playerDistance et now : position et temps de partie actuels ;
        /// slowestSpeed : vitesse la plus basse plausible de Noa d'ici à cette rangée (GameRun.SlowestSpeedTo).
        /// Équité du GDD : la rangée suivante ne doit jamais être atteinte plus de 8 s (réelles) après la dernière rangée équilibrée.
        /// </summary>
        public List<PlannedFood> NextRow(float distance, float playerDistance, float now, float slowestSpeed)
        {
            bool tutorial = rowIndex < Config.TutorialRows;
            rowIndex++;

            double r = rng.NextDouble();
            int count = r < Config.RowOneFoodShare ? 1 : (r < Config.RowOneFoodShare + Config.RowTwoFoodShare ? 2 : 3);
            if (tutorial) count = 2;
            for (int i = lanes.Length - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                int tmp = lanes[i]; lanes[i] = lanes[j]; lanes[j] = tmp;
            }

            float v = Mathf.Max(slowestSpeed, 0.5f);
            float reachNext = now + (distance + Config.RowSpacing - playerDistance) / v;
            float since = balancedAhead.Count > 0 ? now + (lastBalancedPlanned - playerDistance) / v : lastBalancedTime;
            bool forced = reachNext - since > Config.MaxSecondsBetweenBalanced;
            var row = new List<PlannedFood>(count);
            bool hasSafe = false, hasBalanced = false;
            FoodGroup firstGroup = FoodGroup.None;
            for (int i = 0; i < count; i++)
            {
                FoodInfo food;
                if (tutorial) food = PickBalancedOtherThan(firstGroup);
                else if (i == 0 && forced) food = Pick(FoodKind.Balanced);
                else food = PickAny();
                // trois voies occupées : il reste toujours au moins un bon choix
                if (!tutorial && i == Lanes - 1 && !hasSafe) food = Pick(FoodKind.Balanced);
                if (i == 0) firstGroup = food.Group;
                if (food.Kind == FoodKind.Balanced) hasBalanced = true;
                if (food.Kind == FoodKind.Balanced || food.Kind == FoodKind.Water) hasSafe = true;
                PlannedFood planned; planned.Lane = lanes[i]; planned.Food = food;
                row.Add(planned);
            }
            if (hasBalanced) { balancedAhead.Enqueue(distance); lastBalancedPlanned = distance; }
            return row;
        }

        /// <summary>Aliment équilibré d'un autre groupe que celui donné (None : n'importe lequel).</summary>
        FoodInfo PickBalancedOtherThan(FoodGroup excluded)
        {
            FoodInfo food;
            do { food = Pick(FoodKind.Balanced); } while (excluded != FoodGroup.None && food.Group == excluded);
            return food;
        }

        FoodInfo PickAny()
        {
            double r = rng.NextDouble();
            if (r < zone.BalancedShare) return Pick(FoodKind.Balanced);
            if (r < zone.BalancedShare + zone.WaterShare) return Pick(FoodKind.Water);
            if (r < zone.BalancedShare + zone.WaterShare + zone.JunkShare) return Pick(FoodKind.Junk);
            return Pick(zone.TrapShare > 0f ? FoodKind.Trap : FoodKind.Junk);
        }

        FoodInfo Pick(FoodKind kind)
        {
            FoodInfo[] list = FoodCatalog.OfKind(kind);
            return list[rng.Next(list.Length)];
        }
    }
}
