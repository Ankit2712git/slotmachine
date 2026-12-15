using System;
using System.Collections.Generic;
using SlotMachine.Core;
using SlotMachine.Data;

namespace SlotMachine.Runtime
{
    /// <summary>
    /// Pure C# slot machine domain engine.
    /// Zero UnityEngine coupling so RNG sampling, winning rules, payouts, and bonus states
    /// can be deterministically verified in EditMode unit tests.
    /// </summary>
    public sealed class SlotMachineEngine
    {
        private readonly SlotMachineRules _rules;
        private readonly IRandomNumberGenerator _rng;
        private readonly Dictionary<SlotSymbolId, SymbolRule> _ruleLookup;
        private readonly int _totalWeight;

        private int _betIndex;
        private SpinOutcome _pendingOutcome;

        public int Balance { get; private set; }
        public int CurrentBet => _rules.BetOptions[_betIndex];
        public int MinimumBet { get; }
        public int FreeSpinsRemaining { get; private set; }
        public int LastWinAmount { get; private set; }
        public bool CanGambleLastWin { get; private set; }
        public bool IsSpinning { get; private set; }

        public int TotalSpins { get; private set; }
        public int TotalWins { get; private set; }
        public int BiggestWin { get; private set; }
        public int NetProfit => Balance - _rules.StartingCredits;

        public event Action<int> BalanceChanged;
        public event Action<int> BetChanged;
        public event Action<int> FreeSpinsChanged;
        public event Action<SpinOutcome> SpinStarted;
        public event Action<SpinOutcome> SpinCompleted;
        public event Action<bool, int, int> GambleResolved;

        public SlotMachineEngine(SlotMachineRules rules, IRandomNumberGenerator rng)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _rng = rng ?? throw new ArgumentNullException(nameof(rng));

            _ruleLookup = new Dictionary<SlotSymbolId, SymbolRule>(_rules.Symbols.Count);
            int weightSum = 0;
            for (int i = 0; i < _rules.Symbols.Count; i++)
            {
                SymbolRule symbol = _rules.Symbols[i];
                _ruleLookup[symbol.Id] = symbol;
                weightSum += symbol.Weight;
            }

            _totalWeight = weightSum;
            Balance = _rules.StartingCredits;
            _betIndex = _rules.DefaultBetIndex;

            int minBet = _rules.BetOptions[0];
            for (int i = 1; i < _rules.BetOptions.Count; i++)
            {
                if (_rules.BetOptions[i] < minBet) minBet = _rules.BetOptions[i];
            }
            MinimumBet = minBet;
        }

        public bool CanSpin()
        {
            if (IsSpinning) return false;
            return FreeSpinsRemaining > 0 || Balance >= CurrentBet;
        }

        public bool NeedsRefill()
        {
            return !IsSpinning && FreeSpinsRemaining <= 0 && Balance < MinimumBet;
        }

        public bool CycleBet(int delta)
        {
            if (IsSpinning || FreeSpinsRemaining > 0 || _rules.BetOptions.Count <= 1)
            {
                return false;
            }

            int count = _rules.BetOptions.Count;
            int nextIndex = (_betIndex + delta) % count;
            if (nextIndex < 0) nextIndex += count;

            if (nextIndex == _betIndex) return false;

            _betIndex = nextIndex;
            BetChanged?.Invoke(CurrentBet);
            return true;
        }

        public bool SetMaxBet()
        {
            if (IsSpinning || FreeSpinsRemaining > 0) return false;

            int bestIndex = _betIndex;
            int bestBet = CurrentBet;
            for (int i = 0; i < _rules.BetOptions.Count; i++)
            {
                int candidate = _rules.BetOptions[i];
                if (candidate <= Balance && candidate > bestBet)
                {
                    bestBet = candidate;
                    bestIndex = i;
                }
            }

            if (bestIndex == _betIndex) return false;
            _betIndex = bestIndex;
            BetChanged?.Invoke(CurrentBet);
            return true;
        }

        public bool TryStartSpin(out SpinOutcome outcome)
        {
            outcome = null;
            if (!CanSpin()) return false;

            bool isFreeSpin = FreeSpinsRemaining > 0;
            int bet = CurrentBet;

            if (isFreeSpin)
            {
                FreeSpinsRemaining--;
                FreeSpinsChanged?.Invoke(FreeSpinsRemaining);
            }
            else
            {
                Balance -= bet;
            }

            CanGambleLastWin = false;
            LastWinAmount = 0;
            IsSpinning = true;
            TotalSpins++;

            // Each reel stops independently via unbiased weighted RNG sampling.
            var results = new SlotSymbolId[_rules.ReelCount];
            for (int i = 0; i < _rules.ReelCount; i++)
            {
                results[i] = DrawWeightedSymbol();
            }

            bool allMatch = AreAllReelsMatching(results);
            bool hasAnticipation = results.Length >= 2 && results[0] == results[1];

            int payout = 0;
            int appliedMultiplier = 0;
            int awardedFreeSpins = 0;
            bool isJackpot = false;
            SlotSymbolId? winningSymbol = null;

            if (allMatch)
            {
                SlotSymbolId winId = results[0];
                SymbolRule winRule = _ruleLookup[winId];
                int spinMultiplier = isFreeSpin ? _rules.FreeSpinWinMultiplier : 1;

                winningSymbol = winId;
                appliedMultiplier = winRule.ThreeOfAKindMultiplier * spinMultiplier;
                payout = bet * appliedMultiplier;
                awardedFreeSpins = winRule.BonusFreeSpins;
                isJackpot = winId == SlotSymbolId.Seven;

                Balance += payout;
                FreeSpinsRemaining += awardedFreeSpins;
                TotalWins++;
                LastWinAmount = payout;
                CanGambleLastWin = true;
                if (payout > BiggestWin) BiggestWin = payout;
            }

            outcome = new SpinOutcome(
                results,
                allMatch,
                isJackpot,
                hasAnticipation,
                winningSymbol,
                bet,
                appliedMultiplier,
                payout,
                awardedFreeSpins,
                isFreeSpin,
                Balance);

            _pendingOutcome = outcome;

            // Emit bet deduction immediately; payout balance & free spins apply visually on spin completion
            // unless we want BalanceChanged to represent pre-win balance during spin.
            // Let's keep engine authoritative: notify balance after deduction, then notify full outcome on SpinCompleted.
            if (!isFreeSpin)
            {
                BalanceChanged?.Invoke(Balance - payout);
            }

            SpinStarted?.Invoke(outcome);
            return true;
        }

        public void CompleteSpinPresentation()
        {
            if (!IsSpinning) return;

            IsSpinning = false;
            SpinOutcome completed = _pendingOutcome;
            _pendingOutcome = null;

            if (completed != null)
            {
                if (completed.IsWin)
                {
                    BalanceChanged?.Invoke(Balance);
                    if (completed.AwardedFreeSpins > 0)
                    {
                        FreeSpinsChanged?.Invoke(FreeSpinsRemaining);
                    }
                }

                SpinCompleted?.Invoke(completed);
            }
        }

        /// <summary>
        /// 50/50 Double-or-Nothing bonus mini-game on the latest win.
        /// </summary>
        public bool TryGambleDoubleUp(out bool won, out int finalWinAmount)
        {
            won = false;
            finalWinAmount = 0;

            if (IsSpinning || !CanGambleLastWin || LastWinAmount <= 0)
            {
                return false;
            }

            CanGambleLastWin = false;
            int stakedWin = LastWinAmount;

            // Fair 50/50 coin flip via IRandomNumberGenerator.
            won = _rng.NextInt(0, 2) == 1;
            if (won)
            {
                Balance += stakedWin;
                LastWinAmount = stakedWin * 2;
                finalWinAmount = LastWinAmount;
                if (LastWinAmount > BiggestWin) BiggestWin = LastWinAmount;
            }
            else
            {
                Balance = Math.Max(0, Balance - stakedWin);
                LastWinAmount = 0;
                finalWinAmount = 0;
            }

            BalanceChanged?.Invoke(Balance);
            GambleResolved?.Invoke(won, finalWinAmount, Balance);
            return true;
        }

        public void RefillCredits()
        {
            if (IsSpinning) return;
            Balance += _rules.RefillCreditsAmount;
            BalanceChanged?.Invoke(Balance);
        }

        public void ResetSession()
        {
            if (IsSpinning) return;

            Balance = _rules.StartingCredits;
            _betIndex = _rules.DefaultBetIndex;
            FreeSpinsRemaining = 0;
            LastWinAmount = 0;
            CanGambleLastWin = false;
            TotalSpins = 0;
            TotalWins = 0;
            BiggestWin = 0;

            BalanceChanged?.Invoke(Balance);
            BetChanged?.Invoke(CurrentBet);
            FreeSpinsChanged?.Invoke(FreeSpinsRemaining);
        }

        /// <summary>
        /// Computes exact base Return-To-Player (RTP) percentage across 3 independent reels
        /// excluding free-spin bonus value.
        /// </summary>
        public double CalculateBaseRtpPercentage()
        {
            double rtp = 0.0;
            for (int i = 0; i < _rules.Symbols.Count; i++)
            {
                SymbolRule s = _rules.Symbols[i];
                double p = (double)s.Weight / _totalWeight;
                double pAllMatch = Math.Pow(p, _rules.ReelCount);
                rtp += pAllMatch * s.ThreeOfAKindMultiplier;
            }

            return rtp * 100.0;
        }

        private SlotSymbolId DrawWeightedSymbol()
        {
            int roll = _rng.NextInt(0, _totalWeight);
            int cumulative = 0;

            for (int i = 0; i < _rules.Symbols.Count; i++)
            {
                cumulative += _rules.Symbols[i].Weight;
                if (roll < cumulative)
                {
                    return _rules.Symbols[i].Id;
                }
            }

            return _rules.Symbols[_rules.Symbols.Count - 1].Id;
        }

        private static bool AreAllReelsMatching(SlotSymbolId[] results)
        {
            SlotSymbolId first = results[0];
            for (int i = 1; i < results.Length; i++)
            {
                if (results[i] != first)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
