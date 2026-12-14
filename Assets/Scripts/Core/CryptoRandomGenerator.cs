using System;
using System.Security.Cryptography;

namespace SlotMachine.Core
{
    /// <summary>
    /// Cryptographically backed RNG using rejection sampling to eliminate modulo bias.
    /// Compatible with Unity IL2CPP and WebGL (.NET Standard 2.1).
    /// </summary>
    public sealed class CryptoRandomGenerator : IRandomNumberGenerator, IDisposable
    {
        private readonly RandomNumberGenerator _rng = RandomNumberGenerator.Create();
        private readonly byte[] _buffer = new byte[4];

        public int NextInt(int minInclusive, int maxExclusive)
        {
            if (minInclusive >= maxExclusive)
            {
                throw new ArgumentOutOfRangeException(nameof(maxExclusive), "maxExclusive must be greater than minInclusive.");
            }

            uint range = (uint)(maxExclusive - minInclusive);
            if (range == 1u)
            {
                return minInclusive;
            }

            // Rejection threshold prevents modulo bias when range does not divide 2^32 evenly.
            uint limit = uint.MaxValue - (uint.MaxValue % range);
            uint sample;
            do
            {
                _rng.GetBytes(_buffer);
                sample = BitConverter.ToUInt32(_buffer, 0);
            } while (sample >= limit);

            return (int)(minInclusive + (sample % range));
        }

        public void Dispose()
        {
            _rng.Dispose();
        }
    }
}
