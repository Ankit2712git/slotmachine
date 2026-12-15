using System.Collections.Generic;

namespace SlotMachine.Data
{
    /// <summary>
    /// Immutable snapshot describing the RNG result and payout calculation for a single spin.
    /// </summary>
    public sealed class SpinOutcome
    {
        public IReadOnlyList<SlotSymbolId> ReelResults { get; }
        public bool IsWin { get; }
        public bool IsJackpot { get; }
        public bool HasAnticipation { get; }
        public SlotSymbolId? WinningSymbol { get; }
        public int BetAmount { get; }
        public int AppliedMultiplier { get; }
        public int Payout { get; }
        public int AwardedFreeSpins { get; }
        public bool WasFreeSpin { get; }
        public int BalanceAfterSpin { get; }

        public SpinOutcome(
            IReadOnlyList<SlotSymbolId> reelResults,
            bool isWin,
            bool isJackpot,
            bool hasAnticipation,
            SlotSymbolId? winningSymbol,
            int betAmount,
            int appliedMultiplier,
            int payout,
            int awardedFreeSpins,
            bool wasFreeSpin,
            int balanceAfterSpin)
        {
            ReelResults = reelResults;
            IsWin = isWin;
            IsJackpot = isJackpot;
            HasAnticipation = hasAnticipation;
            WinningSymbol = winningSymbol;
            BetAmount = betAmount;
            AppliedMultiplier = appliedMultiplier;
            Payout = payout;
            AwardedFreeSpins = awardedFreeSpins;
            WasFreeSpin = wasFreeSpin;
            BalanceAfterSpin = balanceAfterSpin;
        }
    }
}
