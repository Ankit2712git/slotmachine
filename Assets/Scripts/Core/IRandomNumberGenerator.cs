namespace SlotMachine.Core
{
    /// <summary>
    /// Abstraction over random integer generation so gameplay logic stays deterministic in tests
    /// and cryptographically unpredictable in production builds.
    /// </summary>
    public interface IRandomNumberGenerator
    {
        /// <summary>
        /// Returns a uniformly distributed integer in [minInclusive, maxExclusive).
        /// </summary>
        int NextInt(int minInclusive, int maxExclusive);
    }
}
