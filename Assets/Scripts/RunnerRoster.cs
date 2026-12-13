namespace RelicStack
{
    public enum ActiveAbility { Brace, Dash, Surge, Pull }

    public sealed class RunnerDef
    {
        public string Id;
        public string Name;
        public string Role;
        public string Passive;                       // shown on the runner card
        public float WeightPenaltyMultiplier = 1f;   // below 1 = tolerates heavy stacks
        public float SpeedBonus;                     // added to base speed
        public float CloseCallComboMultiplier = 1f;  // Moss = 2
        public float MagnetRadiusMultiplier = 1f;    // Vex = 1.5 (Unity side)
        public ActiveAbility Active;
        public float ActiveCooldown;
        public int UnlockCost;                       // 0 = unlocked from the start
    }

    public static class RunnerRoster
    {
        public static readonly RunnerDef[] All =
        {
            new RunnerDef
            {
                Id = "wren", Name = "Wren", Role = "Scout",
                Passive = "Light Feet: +6% speed; heavy stacks hurt 20% more.",
                SpeedBonus = 0.06f, WeightPenaltyMultiplier = 1.2f,
                Active = ActiveAbility.Dash, ActiveCooldown = 25f, UnlockCost = 0,
            },
            new RunnerDef
            {
                Id = "rook", Name = "Rook", Role = "Brawler",
                Passive = "Iron Back: stack weight hurts 40% less.",
                WeightPenaltyMultiplier = 0.6f,
                Active = ActiveAbility.Brace, ActiveCooldown = 30f, UnlockCost = 2000,
            },
            new RunnerDef
            {
                Id = "moss", Name = "Moss", Role = "Rhythm",
                Passive = "Rhythm: close calls give double combo.",
                CloseCallComboMultiplier = 2f,
                Active = ActiveAbility.Surge, ActiveCooldown = 40f, UnlockCost = 5000,
            },
            new RunnerDef
            {
                Id = "vex", Name = "Vex", Role = "Relic Hunter",
                Passive = "Keen Eye: magnet range +50%.",
                MagnetRadiusMultiplier = 1.5f,
                Active = ActiveAbility.Pull, ActiveCooldown = 35f, UnlockCost = 10000,
            },
        };

        public static RunnerDef Get(string id)
        {
            foreach (RunnerDef r in All)
            {
                if (r.Id == id) return r;
            }
            return All[0];
        }
    }
}
