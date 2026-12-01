namespace NutriRun.Core
{
    /// <summary>Sujet d'une fiche « Le saviez-vous ? » (GDD, tableau 3.11).</summary>
    public enum FactTopic { None, Fruit, Vegetable, Cereal, Protein, Dairy, Water, JunkFat, JunkSugar }

    public static class FoodFacts
    {
        public const int TopicCount = 9;

        /// <summary>Sujet de la fiche d'un aliment ; None pour un aliment sans fiche (piège).</summary>
        public static FactTopic TopicOf(FoodInfo food)
        {
            switch (food.Kind)
            {
                case FoodKind.Water: return FactTopic.Water;
                case FoodKind.Balanced:
                    switch (food.Group)
                    {
                        case FoodGroup.Fruit: return FactTopic.Fruit;
                        case FoodGroup.Vegetable: return FactTopic.Vegetable;
                        case FoodGroup.Cereal: return FactTopic.Cereal;
                        case FoodGroup.Protein: return FactTopic.Protein;
                        case FoodGroup.Dairy: return FactTopic.Dairy;
                    }
                    return FactTopic.None;
                case FoodKind.Junk:
                    // burger et frites : gras et salé ; soda et bonbons : sucre
                    switch (food.Id)
                    {
                        case "soda": case "bonbons": case "donut": case "glace": case "pain_au_chocolat": return FactTopic.JunkSugar;
                        default: return FactTopic.JunkFat;
                    }
            }
            return FactTopic.None;
        }

        public static string Text(FactTopic topic)
        {
            switch (topic)
            {
                case FactTopic.Fruit: return "Les fruits apportent des vitamines et des fibres.";
                case FactTopic.Vegetable: return "Les légumes colorés apportent des vitamines variées.";
                case FactTopic.Cereal: return "Les céréales complètes donnent une énergie qui dure.";
                case FactTopic.Protein: return "Les protéines aident le corps à se construire et à se réparer.";
                case FactTopic.Dairy: return "Les produits laitiers apportent du calcium.";
                case FactTopic.Water: return "L’eau hydrate sans apporter de sucre.";
                case FactTopic.JunkFat: return "Très gras et très salé : énergie rapide, fatigue ensuite.";
                case FactTopic.JunkSugar: return "Beaucoup de sucre d’un coup : un pic, puis une chute.";
                default: return "";
            }
        }
    }
}
