using System.Collections.Generic;
using NUnit.Framework;
using SlotMachine.Core;
using SlotMachine.Data;
using SlotMachine.Runtime;

namespace SlotMachine.Tests.EditMode
{
    public sealed class SlotMachineEngineTests
    {
        private sealed class SequenceRng : IRandomNumberGenerator
        {
            private readonly Queue<int> _values;

            public SequenceRng(params int[] values)
            {
                _values = new Queue<int>(values);
            }

            public int NextInt(int minInclusive, int maxExclusive)
            {
                return _values.Dequeue();
            }
        }

        [Test]
        public void TryStartSpin_AllThreeMatchingSevens_AwardsJackpotPayout()
        {
            // Default weights: Cherry [0..45], Bell [46..69], Bar [70..87], Seven [88..99]
            var rng = new SequenceRng(95, 90, 99);
            var engine = new SlotMachineEngine(SlotMachineRules.CreateDefault(), rng);

            Assert.IsTrue(engine.TryStartSpin(out SpinOutcome outcome));
            Assert.IsTrue(outcome.IsWin);
            Assert.IsTrue(outcome.IsJackpot);
            Assert.AreEqual(SlotSymbolId.Seven, outcome.WinningSymbol);
            Assert.AreEqual(50, outcome.AppliedMultiplier);
            Assert.AreEqual(50 * 50, outcome.Payout); // default bet 50 * 50x = 2500
            Assert.AreEqual(1000 - 50 + 2500, engine.Balance);

            engine.CompleteSpinPresentation();
            Assert.IsFalse(engine.IsSpinning);
            Assert.IsTrue(engine.CanGambleLastWin);
        }

        [Test]
        public void TryStartSpin_OnlyTwoMatchingSymbols_DoesNotWin()
        {
            // Two Sevens + one Cherry must NOT win under strict 3-of-a-kind rules.
            var rng = new SequenceRng(95, 95, 10);
            var engine = new SlotMachineEngine(SlotMachineRules.CreateDefault(), rng);

            Assert.IsTrue(engine.TryStartSpin(out SpinOutcome outcome));
            Assert.IsFalse(outcome.IsWin);
            Assert.IsTrue(outcome.HasAnticipation);
            Assert.AreEqual(0, outcome.Payout);
            Assert.AreEqual(950, engine.Balance);
        }

        [Test]
        public void TryStartSpin_ThreeBells_AwardsPayoutAndDoubledFreeSpins()
        {
            // First spin: three Bells (roll 50 each) -> 10x payout + 3 free spins.
            // Second spin (Free Spin): three Cherries (roll 10 each) -> 5x * 2x = 10x payout, no bet deducted.
            var rng = new SequenceRng(50, 55, 60, 10, 10, 10);
            var engine = new SlotMachineEngine(SlotMachineRules.CreateDefault(), rng);

            Assert.IsTrue(engine.TryStartSpin(out SpinOutcome bellSpin));
            Assert.IsTrue(bellSpin.IsWin);
            Assert.AreEqual(3, bellSpin.AwardedFreeSpins);
            Assert.AreEqual(3, engine.FreeSpinsRemaining);
            Assert.AreEqual(1000 - 50 + 500, engine.Balance);
            engine.CompleteSpinPresentation();

            Assert.IsTrue(engine.TryStartSpin(out SpinOutcome freeSpin));
            Assert.IsTrue(freeSpin.WasFreeSpin);
            Assert.IsTrue(freeSpin.IsWin);
            Assert.AreEqual(10, freeSpin.AppliedMultiplier);
            Assert.AreEqual(500, freeSpin.Payout);
            Assert.AreEqual(2, engine.FreeSpinsRemaining);
            Assert.AreEqual(1450 + 500, engine.Balance);
        }

        [Test]
        public void TryStartSpin_InsufficientBalance_BlocksSpinAndFlagsRefill()
        {
            var rules = new SlotMachineRules(
                reelCount: 3,
                startingCredits: 5,
                refillCreditsAmount: 1000,
                freeSpinWinMultiplier: 2,
                betOptions: new[] { 10, 50 },
                defaultBetIndex: 0,
                symbols: SlotMachineRules.CreateDefault().Symbols);

            var engine = new SlotMachineEngine(rules, new SeededRandomGenerator(1));
            Assert.IsFalse(engine.CanSpin());
            Assert.IsTrue(engine.NeedsRefill());
            Assert.IsFalse(engine.TryStartSpin(out _));

            engine.RefillCredits();
            Assert.AreEqual(1005, engine.Balance);
            Assert.IsTrue(engine.CanSpin());
        }

        [Test]
        public void TryGambleDoubleUp_WinDoublesAndLossForfeitsLastWin()
        {
            // Win 250 on Cherries (5x * 50 = 250), then gamble win (roll 1) -> +250 more.
            var rngWin = new SequenceRng(10, 10, 10, 1);
            var engineWin = new SlotMachineEngine(SlotMachineRules.CreateDefault(), rngWin);
            engineWin.TryStartSpin(out _);
            engineWin.CompleteSpinPresentation();

            Assert.IsTrue(engineWin.TryGambleDoubleUp(out bool won, out int finalWin));
            Assert.IsTrue(won);
            Assert.AreEqual(500, finalWin);
            Assert.AreEqual(1000 - 50 + 500, engineWin.Balance);
            Assert.IsFalse(engineWin.CanGambleLastWin);

            // Win 250 on Cherries, then gamble loss (roll 0) -> loses the 250 win.
            var rngLoss = new SequenceRng(10, 10, 10, 0);
            var engineLoss = new SlotMachineEngine(SlotMachineRules.CreateDefault(), rngLoss);
            engineLoss.TryStartSpin(out _);
            engineLoss.CompleteSpinPresentation();

            Assert.IsTrue(engineLoss.TryGambleDoubleUp(out bool wonLoss, out int finalLoss));
            Assert.IsFalse(wonLoss);
            Assert.AreEqual(0, finalLoss);
            Assert.AreEqual(950, engineLoss.Balance);
        }

        [Test]
        public void CalculateBaseRtp_IsPositiveAndBelow100Percent()
        {
            var engine = new SlotMachineEngine(SlotMachineRules.CreateDefault(), new SeededRandomGenerator(7));
            double rtp = engine.CalculateBaseRtpPercentage();
            Assert.Greater(rtp, 70.0);
            Assert.Less(rtp, 100.0);
        }
    }
}
