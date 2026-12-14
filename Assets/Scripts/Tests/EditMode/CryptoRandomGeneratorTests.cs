using System;
using NUnit.Framework;
using SlotMachine.Core;

namespace SlotMachine.Tests.EditMode
{
    public sealed class CryptoRandomGeneratorTests
    {
        [Test]
        public void NextInt_StaysWithinInclusiveExclusiveBounds()
        {
            using var rng = new CryptoRandomGenerator();
            for (int i = 0; i < 2000; i++)
            {
                int value = rng.NextInt(0, 100);
                Assert.GreaterOrEqual(value, 0);
                Assert.Less(value, 100);
            }
        }

        [Test]
        public void NextInt_CoversAllBucketsUniformly()
        {
            using var rng = new CryptoRandomGenerator();
            int[] counts = new int[4];
            const int samples = 4000;

            for (int i = 0; i < samples; i++)
            {
                counts[rng.NextInt(0, 4)]++;
            }

            // Expected count per bucket is 1000; allow wide statistical margin [800, 1200] to avoid flakiness.
            foreach (int count in counts)
            {
                Assert.Greater(count, 800);
                Assert.Less(count, 1200);
            }
        }

        [Test]
        public void NextInt_InvalidRange_Throws()
        {
            using var rng = new CryptoRandomGenerator();
            Assert.Throws<ArgumentOutOfRangeException>(() => rng.NextInt(5, 5));
            Assert.Throws<ArgumentOutOfRangeException>(() => rng.NextInt(6, 5));
        }
    }
}
