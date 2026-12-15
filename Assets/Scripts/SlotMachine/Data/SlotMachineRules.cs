using System;
using System.Collections.Generic;

namespace SlotMachine.Data
{
    /// <summary>
    /// Pure C# representation of a single symbol's payout and RNG weight.
    /// Decouples SlotMachineEngine from UnityEngine.Object so rules are unit-testable without the Editor.
    /// </summary>
    public sealed class SymbolRule
    {
        public SlotSymbolId Id { get; }
        public string DisplayName { get; }
        public int Weight { get; }
        public int ThreeOfAKindMultiplier { get; }
        public int BonusFreeSpins { get; }

        public SymbolRule(
            SlotSymbolId id,
            string displayName,
            int weight,
            int threeOfAKindMultiplier,
            int bonusFreeSpins)
        {
            if (weight <= 0) throw new ArgumentOutOfRangeException(nameof(weight), "Weight must be positive.");
            if (threeOfAKindMultiplier <= 0) throw new ArgumentOutOfRangeException(nameof(threeOfAKindMultiplier), "Multiplier must be positive.");
            if (bonusFreeSpins < 0) throw new ArgumentOutOfRangeException(nameof(bonusFreeSpins), "Bonus free spins cannot be negative.");

            Id = id;
            DisplayName = string.IsNullOrWhiteSpace(displayName) ? id.ToString() : displayName;
            Weight = weight;
            ThreeOfAKindMultiplier = threeOfAKindMultiplier;
            BonusFreeSpins = bonusFreeSpins;
        }
    }

    /// <summary>
    /// Immutable ruleset consumed by SlotMachineEngine.
    /// </summary>
    public sealed class SlotMachineRules
    {
        public int ReelCount { get; }
        public int StartingCredits { get; }
        public int RefillCreditsAmount { get; }
        public int FreeSpinWinMultiplier { get; }
        public IReadOnlyList<int> BetOptions { get; }
        public int DefaultBetIndex { get; }
        public IReadOnlyList<SymbolRule> Symbols { get; }

        public SlotMachineRules(
            int reelCount,
            int startingCredits,
            int refillCreditsAmount,
            int freeSpinWinMultiplier,
            IReadOnlyList<int> betOptions,
            int defaultBetIndex,
            IReadOnlyList<SymbolRule> symbols)
        {
            if (reelCount < 2) throw new ArgumentOutOfRangeException(nameof(reelCount), "Reel count must be at least 2.");
            if (startingCredits < 0) throw new ArgumentOutOfRangeException(nameof(startingCredits));
            if (refillCreditsAmount <= 0) throw new ArgumentOutOfRangeException(nameof(refillCreditsAmount));
            if (freeSpinWinMultiplier < 1) throw new ArgumentOutOfRangeException(nameof(freeSpinWinMultiplier));
            if (betOptions == null || betOptions.Count == 0) throw new ArgumentException("At least one bet option is required.", nameof(betOptions));
            if (symbols == null || symbols.Count == 0) throw new ArgumentException("At least one symbol rule is required.", nameof(symbols));

            ReelCount = reelCount;
            StartingCredits = startingCredits;
            RefillCreditsAmount = refillCreditsAmount;
            FreeSpinWinMultiplier = freeSpinWinMultiplier;
            BetOptions = betOptions;
            DefaultBetIndex = Math.Clamp(defaultBetIndex, 0, betOptions.Count - 1);
            Symbols = symbols;
        }

        public static SlotMachineRules CreateDefault()
        {
            return new SlotMachineRules(
                reelCount: 3,
                startingCredits: 1000,
                refillCreditsAmount: 1000,
                freeSpinWinMultiplier: 2,
                betOptions: new[] { 10, 25, 50, 100, 250 },
                defaultBetIndex: 2,
                symbols: new[]
                {
                    new SymbolRule(SlotSymbolId.Cherry, "Cherry", 46, 5, 0),
                    new SymbolRule(SlotSymbolId.Bell, "Golden Bell", 24, 10, 3),
                    new SymbolRule(SlotSymbolId.Bar, "Triple BAR", 18, 20, 0),
                    new SymbolRule(SlotSymbolId.Seven, "Lucky 7", 12, 50, 0)
                });
        }
    }
}
