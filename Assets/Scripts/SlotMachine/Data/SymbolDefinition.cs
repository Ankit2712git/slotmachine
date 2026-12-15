using System;
using UnityEngine;

namespace SlotMachine.Data
{
    /// <summary>
    /// Visual and economic definition of a single slot symbol.
    /// </summary>
    [Serializable]
    public sealed class SymbolDefinition
    {
        [SerializeField] private SlotSymbolId _id;
        [SerializeField] private string _displayName = "Symbol";
        [SerializeField] private Sprite _sprite;

        [Tooltip("Relative probability weight on each reel stop.")]
        [SerializeField, Min(1)] private int _weight = 10;

        [Tooltip("Payout multiplier applied to current bet when all 3 reels match this symbol.")]
        [SerializeField, Min(1)] private int _threeOfAKindMultiplier = 5;

        [Tooltip("Bonus free spins awarded when all 3 reels match this symbol.")]
        [SerializeField, Min(0)] private int _bonusFreeSpins;

        [SerializeField] private Color _accentColor = Color.white;

        public SlotSymbolId Id => _id;
        public string DisplayName => _displayName;
        public Sprite Sprite => _sprite;
        public int Weight => _weight;
        public int ThreeOfAKindMultiplier => _threeOfAKindMultiplier;
        public int BonusFreeSpins => _bonusFreeSpins;
        public Color AccentColor => _accentColor;

        public SymbolDefinition() { }

        public SymbolDefinition(
            SlotSymbolId id,
            string displayName,
            Sprite sprite,
            int weight,
            int threeOfAKindMultiplier,
            int bonusFreeSpins,
            Color accentColor)
        {
            _id = id;
            _displayName = displayName;
            _sprite = sprite;
            _weight = weight;
            _threeOfAKindMultiplier = threeOfAKindMultiplier;
            _bonusFreeSpins = bonusFreeSpins;
            _accentColor = accentColor;
        }
    }
}
