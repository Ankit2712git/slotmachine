using System.Collections.Generic;
using UnityEngine;

namespace SlotMachine.Data
{
    /// <summary>
    /// Immutable tuning configuration for the slot machine economy, paytable, and reel animation feel.
    /// </summary>
    [CreateAssetMenu(menuName = "Slot Machine/Config", fileName = "SlotMachineConfig")]
    public sealed class SlotMachineConfig : ScriptableObject
    {
        [Header("Economy")]
        [SerializeField, Min(0)] private int _startingCredits = 1000;
        [SerializeField, Min(10)] private int _refillAmount = 1000;
        [SerializeField] private int[] _betOptions = { 10, 25, 50, 100, 250 };
        [SerializeField, Min(0)] private int _defaultBetIndex = 2;

        [Header("Bonus Rules")]
        [Tooltip("Payout multiplier applied during Bell-triggered Free Spins.")]
        [SerializeField, Min(1)] private int _freeSpinWinMultiplier = 2;

        [Header("Reel Animation Feel")]
        [Tooltip("Peak downward scroll speed in UI pixels per second.")]
        [SerializeField, Min(300f)] private float _reelScrollSpeed = 2000f;

        [Tooltip("Spin duration for the first reel in seconds.")]
        [SerializeField, Min(0.3f)] private float _baseSpinDuration = 1.05f;

        [Tooltip("Additional spin delay added for each subsequent reel.")]
        [SerializeField, Min(0.15f)] private float _reelStopStagger = 0.50f;

        [Tooltip("Extra suspense duration on the final reel when the first two reels match.")]
        [SerializeField, Min(0f)] private float _suspenseExtraDuration = 0.65f;

        [Header("Symbol Paytable")]
        [SerializeField] private List<SymbolDefinition> _symbols = new List<SymbolDefinition>();

        public int StartingCredits => _startingCredits;
        public int RefillAmount => _refillAmount;
        public IReadOnlyList<int> BetOptions => _betOptions;
        public int DefaultBetIndex => _defaultBetIndex;
        public int FreeSpinWinMultiplier => _freeSpinWinMultiplier;
        public float ReelScrollSpeed => _reelScrollSpeed;
        public float BaseSpinDuration => _baseSpinDuration;
        public float ReelStopStagger => _reelStopStagger;
        public float SuspenseExtraDuration => _suspenseExtraDuration;
        public IReadOnlyList<SymbolDefinition> Symbols => _symbols;

        public SymbolDefinition GetSymbolDefinition(SlotSymbolId id)
        {
            for (int i = 0; i < _symbols.Count; i++)
            {
                if (_symbols[i].Id == id)
                {
                    return _symbols[i];
                }
            }

            return null;
        }

        public SlotMachineRules ToRules()
        {
            var rulesList = new List<SymbolRule>(_symbols.Count);
            for (int i = 0; i < _symbols.Count; i++)
            {
                SymbolDefinition def = _symbols[i];
                rulesList.Add(new SymbolRule(
                    def.Id,
                    def.DisplayName,
                    def.Weight,
                    def.ThreeOfAKindMultiplier,
                    def.BonusFreeSpins));
            }

            if (rulesList.Count == 0)
            {
                return SlotMachineRules.CreateDefault();
            }

            int[] bets = (_betOptions != null && _betOptions.Length > 0)
                ? _betOptions
                : new[] { 10, 25, 50, 100, 250 };

            return new SlotMachineRules(
                reelCount: 3,
                startingCredits: _startingCredits,
                refillCreditsAmount: _refillAmount,
                freeSpinWinMultiplier: _freeSpinWinMultiplier,
                betOptions: bets,
                defaultBetIndex: _defaultBetIndex,
                symbols: rulesList);
        }

        public void SetSymbolsForSetup(List<SymbolDefinition> symbols)
        {
            _symbols = symbols ?? new List<SymbolDefinition>();
        }
    }
}
