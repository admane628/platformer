using System.Collections.Generic;

namespace NutriRun.Core
{
    /// <summary>
    /// Série : 3 aliments équilibrés d'affilée, d'au moins 2 groupes, en 15 s.
    /// L'eau est neutre ; la malbouffe et les pièges cassent la série.
    /// </summary>
    public class StreakSystem
    {
        struct Entry { public float Time; public FoodGroup Group; }

        readonly List<Entry> recent = new List<Entry>();

        public int Completed { get; private set; }
        /// <summary>Plus longue suite d'aliments équilibrés sans malbouffe (l'eau est neutre) : « plus longue série » du GDD.</summary>
        public int LongestChain { get; private set; }
        int chain;

        public int CountAt(float now)
        {
            for (int i = recent.Count - 1; i >= 0; i--)
                if (now - recent[i].Time > Config.StreakWindow) recent.RemoveAt(i);
            return recent.Count;
        }

        /// <summary>Enregistre un aliment mangé ; renvoie true quand l'élan et le bouclier se déclenchent.</summary>
        public bool Register(FoodInfo food, float now)
        {
            if (food.Kind == FoodKind.Water) return false;
            if (food.Kind != FoodKind.Balanced)
            {
                recent.Clear();
                chain = 0;
                return false;
            }

            chain++;
            if (chain > LongestChain) LongestChain = chain;

            CountAt(now);
            Entry entry; entry.Time = now; entry.Group = food.Group;
            recent.Add(entry);

            // on garde les 3 derniers : trois fruits puis un légume doivent pouvoir réussir
            while (recent.Count > Config.StreakSize) recent.RemoveAt(0);

            if (recent.Count < Config.StreakSize || DistinctGroups() < Config.StreakGroups) return false;
            recent.Clear();
            Completed++;
            return true;
        }

        int DistinctGroups()
        {
            int mask = 0, count = 0;
            foreach (Entry e in recent)
            {
                int bit = 1 << (int)e.Group;
                if ((mask & bit) == 0) { mask |= bit; count++; }
            }
            return count;
        }
    }
}
