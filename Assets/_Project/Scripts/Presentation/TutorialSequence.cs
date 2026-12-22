namespace MedievalDefense.Presentation
{
    public enum TutorialSignal { ArcherChosen, TowerPurchased, FirstWaveStarted, EnemyDefeated, TowerManaged, TowerUpgraded }
    public enum TutorialDismissal { Action, Dismiss }

    public sealed class TutorialStepDefinition
    {
        public string Id { get; }
        public string Message { get; }
        public string Highlight { get; }
        public TutorialSignal? Completion { get; }
        public TutorialDismissal Dismissal { get; }
        public TutorialStepDefinition(string id, string message, string highlight, TutorialSignal? completion,
            TutorialDismissal dismissal = TutorialDismissal.Action)
        {
            Id = id; Message = message; Highlight = highlight; Completion = completion;
            Dismissal = dismissal;
        }
    }

    public sealed class TutorialSequence
    {
        internal static readonly TutorialStepDefinition SelectPlaced =
            new TutorialStepDefinition("select_placed", "Tap your tower to upgrade it.", null, TutorialSignal.TowerManaged);
        internal static readonly TutorialStepDefinition UpgradeTower =
            new TutorialStepDefinition("upgrade_tower", "Upgrade your tower.", "upgrade", TutorialSignal.TowerUpgraded);

        public static readonly TutorialStepDefinition[] Steps =
        {
            new TutorialStepDefinition("select_archer", "Select an Archer.", "shop:archer", TutorialSignal.ArcherChosen),
            new TutorialStepDefinition("place_tower", "Release near the road to build. Tap or drag from the shop.", null, TutorialSignal.TowerPurchased),
            new TutorialStepDefinition("start_wave", "Start the wave.", "start", TutorialSignal.FirstWaveStarted),
            new TutorialStepDefinition("earn_gold", "Defeat enemies to earn gold.", null, TutorialSignal.EnemyDefeated),
            SelectPlaced,
            UpgradeTower,
            new TutorialStepDefinition("final_guidance", "Protect your castle and defeat every wave.", null, null,
                TutorialDismissal.Dismiss)
        };

        private readonly bool[] observed = new bool[6];
        private int index;
        public TutorialStepDefinition Current => index < Steps.Length ? Steps[index] : null;
        public int Index => index;
        public bool IsFinished => index >= Steps.Length;
        internal bool HasPaidUpgrade => observed[(int)TutorialSignal.TowerUpgraded];
        internal bool CanPromptUpgrade => observed[(int)TutorialSignal.TowerPurchased] && !HasPaidUpgrade;
        public void Observe(TutorialSignal signal)
        {
            observed[(int)signal] = true;
            while (index < Steps.Length && Steps[index].Completion.HasValue &&
                   observed[(int)Steps[index].Completion.Value]) index++;
        }
        public void DismissFinal()
        {
            if (Current != null && Current.Dismissal == TutorialDismissal.Dismiss) index++;
        }
        public void Reset()
        {
            for (int i = 0; i < observed.Length; i++) observed[i] = false;
            index = 0;
        }
    }
}
