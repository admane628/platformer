using System.Collections.Generic;

namespace NutriRun.Core
{
    public enum FoodKind { Balanced, Water, Junk, Trap }
    public enum FoodGroup { None, Fruit, Vegetable, Cereal, Protein, Dairy }

    /// <summary>Un aliment. L'identifiant est le nom du fichier image dans Resources/Sprites.</summary>
    public class FoodInfo
    {
        public readonly string Id;
        public readonly string Label;
        public readonly FoodKind Kind;
        public readonly FoodGroup Group;

        public FoodInfo(string id, string label, FoodKind kind, FoodGroup group = FoodGroup.None)
        {
            Id = id; Label = label; Kind = kind; Group = group;
        }

        public float Immediate
        {
            get
            {
                switch (Kind)
                {
                    case FoodKind.Balanced: return Config.BalancedGain;
                    case FoodKind.Water: return Config.WaterGain;
                    case FoodKind.Junk: return Config.JunkGain;
                    default: return Config.TrapGain;
                }
            }
        }

        public float Delayed
        {
            get
            {
                switch (Kind)
                {
                    case FoodKind.Junk: return Config.JunkCrash;
                    case FoodKind.Trap: return Config.TrapCrash;
                    default: return 0f;
                }
            }
        }
    }

    public static class FoodCatalog
    {
        static readonly FoodInfo[] all =
        {
            new FoodInfo("pomme", "Pomme", FoodKind.Balanced, FoodGroup.Fruit),
            new FoodInfo("banane", "Banane", FoodKind.Balanced, FoodGroup.Fruit),
            new FoodInfo("carottes", "Carottes", FoodKind.Balanced, FoodGroup.Vegetable),
            new FoodInfo("salade", "Salade", FoodKind.Balanced, FoodGroup.Vegetable),
            new FoodInfo("tomates", "Tomate", FoodKind.Balanced, FoodGroup.Vegetable),
            new FoodInfo("riz", "Riz", FoodKind.Balanced, FoodGroup.Cereal),
            new FoodInfo("pates", "Pâtes", FoodKind.Balanced, FoodGroup.Cereal),
            new FoodInfo("steak", "Steak", FoodKind.Balanced, FoodGroup.Protein),
            new FoodInfo("lait", "Lait", FoodKind.Balanced, FoodGroup.Dairy),
            new FoodInfo("eau", "Eau", FoodKind.Water),
            new FoodInfo("burger", "Burger", FoodKind.Junk),
            new FoodInfo("chips", "Chips", FoodKind.Junk),
            new FoodInfo("donut", "Donut", FoodKind.Junk),
            new FoodInfo("frites", "Frites", FoodKind.Junk),
            new FoodInfo("glace", "Glace", FoodKind.Junk),
            new FoodInfo("hot_dog", "Hot-dog", FoodKind.Junk),
            new FoodInfo("soda", "Soda", FoodKind.Junk),
            new FoodInfo("bonbons", "Bonbons", FoodKind.Junk),
            new FoodInfo("tacos", "Tacos", FoodKind.Junk),
            new FoodInfo("pain_au_chocolat", "Pain au chocolat", FoodKind.Junk),
        };

        public static IReadOnlyList<FoodInfo> All { get { return all; } }

        public static FoodInfo Find(string id)
        {
            foreach (FoodInfo f in all) if (f.Id == id) return f;
            return null;
        }

        static readonly FoodInfo[][] byKind = BuildByKind();

        static FoodInfo[][] BuildByKind()
        {
            var table = new FoodInfo[System.Enum.GetValues(typeof(FoodKind)).Length][];
            for (int k = 0; k < table.Length; k++)
            {
                var list = new List<FoodInfo>();
                foreach (FoodInfo f in all) if ((int)f.Kind == k) list.Add(f);
                table[k] = list.ToArray();
            }
            return table;
        }

        /// <summary>Aliments d'un type (tableau partagé, à ne pas modifier).</summary>
        public static FoodInfo[] OfKind(FoodKind kind) { return byKind[(int)kind]; }

        static readonly FoodInfo[][] byGroup = BuildByGroup();

        static FoodInfo[][] BuildByGroup()
        {
            var table = new FoodInfo[System.Enum.GetValues(typeof(FoodGroup)).Length][];
            for (int g = 0; g < table.Length; g++)
            {
                var list = new List<FoodInfo>();
                foreach (FoodInfo f in all) if (f.Kind == FoodKind.Balanced && (int)f.Group == g) list.Add(f);
                table[g] = list.ToArray();
            }
            return table;
        }

        /// <summary>Aliments équilibrés d'un groupe (tableau partagé, à ne pas modifier).</summary>
        public static FoodInfo[] OfGroup(FoodGroup group) { return byGroup[(int)group]; }
    }
}
