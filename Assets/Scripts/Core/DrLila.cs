namespace NutriRun.Core
{
    /// <summary>Messages de Dr Lila (GDD, section 6) : ils expliquent la cause sans culpabiliser.</summary>
    public static class DrLila
    {
        public const string Intro = "Garde ta jauge dans le vert : glisse vers le haut ou le bas pour choisir.";
        public const string Crash = "Le sucre rapide donne un pic d’énergie, puis une chute.";
        public const string Exhausted = "Tu n’as pas mangé depuis longtemps : ton corps manque de carburant.";
        public const string Heavy = "Trop d’un coup : l’énergie en excès te ralentit.";
        public const string Trap = "Regarde bien l’étiquette : « naturel » ne veut pas dire peu sucré.";
        public const string WaveHit = "Une alimentation variée aide ton corps à se défendre.";
        public const string Streak = "Bien joué : variété et régularité, c’est ça l’équilibre !";

        public static string Advice(DefeatCause cause)
        {
            switch (cause)
            {
                case DefeatCause.Hill: return "Arrive au pied de la montée dans le vert : mange équilibré juste avant.";
                case DefeatCause.JunkChain: return "La malbouffe en série donne des pics puis des chutes. Alterne avec de vrais repas.";
                default: return "Mange régulièrement : un aliment équilibré toutes les quelques secondes.";
            }
        }

        public static string CauseLabel(DefeatCause cause)
        {
            switch (cause)
            {
                case DefeatCause.Hill: return "Montée trop difficile";
                case DefeatCause.JunkChain: return "Enchaînement de malbouffe";
                default: return "Énergie trop basse";
            }
        }
    }
}
