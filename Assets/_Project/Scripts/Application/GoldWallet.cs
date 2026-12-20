using System;
using System.Collections.Generic;

namespace MedievalDefense.Application
{
    public sealed class GoldWallet
    {
        private readonly HashSet<string> transactions = new HashSet<string>();
        public int StartingGold { get; }
        public int Current { get; private set; }
        public int StartingBonusGold { get; }
        public long TotalEarned { get; private set; }
        public long TotalSpent { get; private set; }
        public event Action<int> Changed;

        public GoldWallet(int startingGold, int startingBonusGold = 0)
        {
            if (startingGold < 0) throw new ArgumentOutOfRangeException(nameof(startingGold));
            if (startingBonusGold < 0 || startingBonusGold > int.MaxValue - startingGold)
                throw new ArgumentOutOfRangeException(nameof(startingBonusGold));
            StartingGold = startingGold;
            StartingBonusGold = startingBonusGold;
            Current = startingGold + startingBonusGold;
        }

        public bool HasTransaction(string key) => key != null && transactions.Contains(key);
        public bool CanCredit(int amount) => amount >= 0 && Current <= int.MaxValue - amount;
        public bool CanSpend(int amount) => amount >= 0 && Current >= amount;

        public bool TrySpend(int amount, string key)
        {
            if (!ValidKey(key) || transactions.Contains(key) || !CanSpend(amount)) return false;
            transactions.Add(key);
            Current -= amount; TotalSpent += amount;
            if (amount != 0) Changed?.Invoke(Current);
            return true;
        }

        public bool TryCredit(int amount, string key)
        {
            if (!ValidKey(key) || transactions.Contains(key) || !CanCredit(amount)) return false;
            transactions.Add(key);
            Current += amount; TotalEarned += amount;
            if (amount != 0) Changed?.Invoke(Current);
            return true;
        }

        private static bool ValidKey(string key) => !string.IsNullOrWhiteSpace(key);
    }
}
