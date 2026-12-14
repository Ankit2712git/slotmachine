using System;
using SlotMachine.Core;
using SlotMachine.Data;
using SlotMachine.Runtime;
using TMPro;
using UnityEngine;

namespace SlotMachine.UI
{
    /// <summary>
    /// Displays symbol payouts, probabilities, theoretical RTP, and session stats inside the popup modal.
    /// </summary>
    public sealed class PaytableModalView : MonoBehaviour
    {
        [SerializeField] private SlotMachineController _controller;
        [SerializeField] private GameObject _root;
        [SerializeField] private UnityEngine.UI.Button _closeButton;
        [SerializeField] private UnityEngine.UI.Image[] _symbolIcons = new UnityEngine.UI.Image[4];
        [SerializeField] private TMP_Text[] _symbolLabels = new TMP_Text[4];
        [SerializeField] private TMP_Text _footerStatsText;

        private void Awake()
        {
            if (_root != null) _root.SetActive(false);
        }

        private void OnEnable()
        {
            _closeButton?.onClick.AddListener(Close);
        }

        private void OnDisable()
        {
            _closeButton?.onClick.RemoveListener(Close);
        }

        public void Open(SlotMachineConfig config, SlotMachineEngine engine)
        {
            if (_root == null || config == null) return;

            int totalWeight = 0;
            for (int i = 0; i < config.Symbols.Count; i++)
            {
                totalWeight += config.Symbols[i].Weight;
            }

            // Display highest-paying symbol first for clear visual hierarchy.
            int count = Mathf.Min(_symbolIcons.Length, config.Symbols.Count);
            for (int i = 0; i < count; i++)
            {
                SymbolDefinition def = config.Symbols[config.Symbols.Count - 1 - i];
                if (_symbolIcons[i] != null) _symbolIcons[i].sprite = def.Sprite;

                if (_symbolLabels[i] != null)
                {
                    double singlePct = totalWeight > 0 ? (def.Weight * 100.0 / totalWeight) : 0.0;
                    string bonus = def.BonusFreeSpins > 0 ? $"  +  {def.BonusFreeSpins} Free Spins (2x)" : string.Empty;
                    _symbolLabels[i].text = $"{def.DisplayName.ToUpperInvariant()}   |   3x Match = {def.ThreeOfAKindMultiplier}x Bet{bonus}   ({singlePct:F0}% reel weight)";
                    _symbolLabels[i].color = def.Id == SlotSymbolId.Seven ? Palette.AccentGold : Palette.TextPrimary;
                }
            }

            if (_footerStatsText != null && engine != null)
            {
                double rtp = engine.CalculateBaseRtpPercentage();
                _footerStatsText.text =
                    $"WIN RULE: All 3 center reels must match.   Base RTP: {rtp:F1}% (+ Free Spins Bonus)\n" +
                    $"SESSION: Spins {engine.TotalSpins}  |  Wins {engine.TotalWins}  |  Best Win {engine.BiggestWin:N0} G  |  Net {engine.NetProfit:+#,##0;-#,##0;0} G";
            }

            _root.SetActive(true);
            _controller?.SetModalOpen(true);
        }

        public void Close()
        {
            _controller?.AudioController?.PlayUiClick();
            if (_root != null) _root.SetActive(false);
            _controller?.SetModalOpen(false);
        }

        public void ConfigureForSetup(
            SlotMachineController controller,
            GameObject root,
            UnityEngine.UI.Button closeBtn,
            UnityEngine.UI.Image[] icons,
            TMP_Text[] labels,
            TMP_Text footerStats)
        {
            _controller = controller;
            _root = root;
            _closeButton = closeBtn;
            _symbolIcons = icons;
            _symbolLabels = labels;
            _footerStatsText = footerStats;
        }
    }
}
