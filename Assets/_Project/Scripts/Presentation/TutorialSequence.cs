namespace MedievalDefense.Presentation
{
    public enum TutorialSignal { ArcherChosen, TowerPurchased, FirstWaveStarted, EnemyDefeated, TowerManaged, TowerUpgraded }
    public enum TutorialActivation { AfterPrevious, WhenUpgradeAffordable }
    public enum TutorialDismissal { Action, Dismiss }

    public sealed class TutorialStepDefinition
    {
        public string Id { get; }
        public string Message { get; }
        public string Highlight { get; }
        public TutorialSignal? Completion { get; }
        public TutorialActivation Activation { get; }
        public TutorialDismissal Dismissal { get; }
        public TutorialStepDefinition(string id, string message, string highlight, TutorialSignal? completion,
            TutorialActivation activation = TutorialActivation.AfterPrevious,
            TutorialDismissal dismissal = TutorialDismissal.Action)
        {
            Id = id; Message = message; Highlight = highlight; Completion = completion;
            Activation = activation; Dismissal = dismissal;
        }
    }

    public sealed class TutorialSequence
    {
        public static readonly TutorialStepDefinition[] Steps =
        {
            new TutorialStepDefinition("select_archer", "Select an Archer.", "shop:archer", TutorialSignal.ArcherChosen),
            new TutorialStepDefinition("place_tower", "Release near the road to build. Tap or drag from the shop.", null, TutorialSignal.TowerPurchased),
            new TutorialStepDefinition("start_wave", "Start the wave.", "start", TutorialSignal.FirstWaveStarted),
            new TutorialStepDefinition("earn_gold", "Defeat enemies to earn gold.", null, TutorialSignal.EnemyDefeated),
            new TutorialStepDefinition("select_placed", "Tap a placed tower to manage it.", null, TutorialSignal.TowerManaged),
            new TutorialStepDefinition("upgrade_tower", "Upgrade your tower when you have enough gold.", "upgrade",
                TutorialSignal.TowerUpgraded, TutorialActivation.WhenUpgradeAffordable),
            new TutorialStepDefinition("final_guidance", "Protect your castle and defeat every wave.", null, null,
                TutorialActivation.AfterPrevious, TutorialDismissal.Dismiss)
        };

        private readonly bool[] observed = new bool[6];
        private int index;
        public TutorialStepDefinition Current => index < Steps.Length ? Steps[index] : null;
        public int Index => index;
        public bool IsFinished => index >= Steps.Length;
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
