using System;

namespace MedievalDefense.Presentation
{
    // Kept only in memory and scoped to the destination attempt.
    internal sealed class BattleBonusAuthorization
    {
        internal string LevelId { get; }
        internal string AttemptId { get; } = Guid.NewGuid().ToString("N");
        private bool consumed;

        internal BattleBonusAuthorization(string levelId) => LevelId = levelId;

        internal static int CalculateGold(int authoredGold) => authoredGold / 10;

        internal int Consume(string levelId, string attemptId, int authoredGold)
        {
            if (consumed || levelId != LevelId || attemptId != AttemptId) return 0;
            consumed = true;
            return CalculateGold(authoredGold);
        }
    }
}
