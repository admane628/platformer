namespace NutriRun.Core
{
    /// <summary>Valeurs du GDD (sections 3 et 5). C'est le seul endroit à modifier pour équilibrer.</summary>
    public static class Config
    {
        public const float StartEnergy = 60f;
        public const float DrainFlat = 1.5f;
        public const float DrainHill = 3f;
        public const float ExhaustedBelow = 25f;
        public const float HeavyAbove = 85f;
        public const float GreenMin = 40f;
        public const float GreenMax = 70f;
        public const float ExhaustedSpeed = 0.5f;
        public const float HeavySpeed = 0.6f;

        public const float BalancedGain = 8f;
        public const float WaterGain = 3f;
        public const float WaterSlowDuration = 5f;
        public const float WaterSlowFactor = 0.5f;
        public const float JunkGain = 20f;
        public const float JunkCrash = -12f;
        public const float TrapGain = 12f;
        public const float TrapCrash = -8f;
        public const float CrashDelay = 4f;

        public const int StreakSize = 3;
        public const int StreakGroups = 2;
        public const float StreakWindow = 15f;
        public const float BoostDuration = 10f;
        public const float BoostSpeed = 1.25f;

        public const float WaveDamage = 8f;

        public const float BaseSpeed = 6f;          // mètres (unités) par seconde

        // Offre d'aliments : c'est elle (et non les valeurs du GDD) qui règle la difficulté.
        public const float RowSpacing = 23f;         // distance entre deux rangées : une rangée toutes les 3,8 s au pas normal (réglé par simulation)
        public const float MaxSecondsBetweenBalanced = 8f; // équité du GDD : jamais plus de 8 s sans aliment équilibré, à la vitesse du moment
        public const float RowOneFoodShare = 0.6f;   // part des rangées à 1 aliment ; 2 aliments : 35 % ; 3 aliments : 5 %
        public const float RowTwoFoodShare = 0.35f;
        public const int TutorialRows = 3;           // premières rangées : sans malbouffe, avec au moins 2 groupes
        public const float HillWarning = 5f;         // annonce de la montée, en secondes
        public const float WaveMargin = 30f;         // plus de vague tout près de l'arrivée
    }

    /// <summary>Paramètres d'une zone de la route (GDD, tableau 5.2).</summary>
    public class ZoneConfig
    {
        public string Name;
        public float Length;
        public float HillStart;
        public float HillLength;
        public float BalancedShare;
        public float WaterShare;   // l'eau vient en plus des 65 % d'équilibrés : elle est prise sur la part de malbouffe
        public float JunkShare;
        public float TrapShare;
        public float WaveInterval;
        public string Fact;

        /// <summary>Zone 2, le marché : la zone du prototype.</summary>
        public static ZoneConfig Market()
        {
            return new ZoneConfig
            {
                Name = "Le marché", Length = 500f, HillStart = 380f, HillLength = 60f,
                BalancedShare = 0.65f, WaterShare = 0.05f, JunkShare = 0.30f, TrapShare = 0f, WaveInterval = 12f,
                Fact = "Les fruits et les légumes colorés apportent des vitamines et des fibres variées."
            };
        }
    }
}
