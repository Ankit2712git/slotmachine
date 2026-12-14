using System;

namespace SlotMachine.Core
{
    /// <summary>
    /// Deterministic seeded RNG for EditMode unit tests and reproducible spin verification.
    /// </summary>
    public sealed class SeededRandomGenerator : IRandomNumberGenerator
    {
        private readonly Random _random;

        public SeededRandomGenerator(int seed)
        {
            _random = new Random(seed);
        }

        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (minInclusive >= maxExclusive)
            {
                throw new ArgumentOutOfRangeException(nameof(maxExclusive), "maxExclusive must be greater than minInclusive.");
            }

            return _random.Next(minInclusive, maxExclusive);
        }
    }
}
