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
        float lastBalancedAt;

        public RowPlanner(ZoneConfig zone, int seed)
        {
            this.zone = zone;
            rng = new System.Random(seed);
        }

        readonly int[] lanes = { 0, 1, 2 };
        int rowIndex;

        /// <summary>Aliments de la rangée située à cette distance ; speed est la vitesse de Noa (u/s) au moment de la planification.</summary>
        public List<PlannedFood> NextRow(float distance, float speed)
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

            // la rangée suivante serait atteinte plus de 8 s après le dernier aliment équilibré : celle-ci en porte un
            float seconds = (distance + Config.RowSpacing - lastBalancedAt) / Mathf.Max(speed, 0.5f);
            bool forced = seconds > Config.MaxSecondsBetweenBalanced;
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
            if (hasBalanced) lastBalancedAt = distance;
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
