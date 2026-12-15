using System.Collections;
using SlotMachine.Core;
using SlotMachine.Data;
using SlotMachine.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SlotMachine.UI
{
    /// <summary>
    /// Drives the main HUD: animated credit counter, bet controls, free-spins badge,
    /// status banner, Double-Up button, and modal triggers.
    /// </summary>
    public sealed class SlotHudView : MonoBehaviour
    {
        [Header("Controller & Modals")]
        [SerializeField] private SlotMachineController _controller;
        [SerializeField] private PaytableModalView _paytableModal;
        [SerializeField] private PromptModalView _promptModal;
        [SerializeField] private WinEffectsView _winEffects;

        [Header("Readouts")]
        [SerializeField] private TMP_Text _balanceText;
        [SerializeField] private TMP_Text _betText;
        [SerializeField] private TMP_Text _statusBannerText;
        [SerializeField] private TMP_Text _freeSpinsBadgeText;
        [SerializeField] private GameObject _freeSpinsBadgeRoot;
        [SerializeField] private TMP_Text _soundButtonLabel;

        [Header("Buttons")]
        [SerializeField] private UnityEngine.UI.Button _spinButton;
        [SerializeField] private UnityEngine.UI.Button _betDecreaseButton;
        [SerializeField] private UnityEngine.UI.Button _betIncreaseButton;
        [SerializeField] private UnityEngine.UI.Button _maxBetButton;
        [SerializeField] private UnityEngine.UI.Button _doubleUpButton;
        [SerializeField] private UnityEngine.UI.Button _paytableButton;
        [SerializeField] private UnityEngine.UI.Button _soundToggleButton;
        [SerializeField] private UnityEngine.UI.Button _resetButton;

        private int _displayedBalance;
        private Coroutine _balanceTween;
        private bool _isEngineWired;

        private void Start()
        {
            if (_controller == null || _controller.Engine == null) return;

            WireEngine(true);
            SlotMachineEngine engine = _controller.Engine;
            _displayedBalance = engine.Balance;
            UpdateBalanceLabel(_displayedBalance);
            UpdateBetLabel(engine.CurrentBet);
            UpdateFreeSpinsBadge(engine.FreeSpinsRemaining);
            SetStatusBanner("PULL LEVER OR PRESS SPIN", Palette.TextPrimary);
            SetDoubleUpVisible(false);
            UpdateSoundLabel(_controller.AudioController != null && _controller.AudioController.IsMuted);
            RefreshInteractables();
        }

        private void OnEnable()
        {
            WireButtons(true);
            WireEngine(true);
        }

        private void OnDisable()
        {
            WireButtons(false);
            WireEngine(false);
        }

        private void WireButtons(bool subscribe)
        {
            if (subscribe)
            {
                _spinButton?.onClick.AddListener(HandleSpinClicked);
                _betDecreaseButton?.onClick.AddListener(HandleBetDecrease);
                _betIncreaseButton?.onClick.AddListener(HandleBetIncrease);
                _maxBetButton?.onClick.AddListener(HandleMaxBet);
                _doubleUpButton?.onClick.AddListener(HandleDoubleUpClicked);
                _paytableButton?.onClick.AddListener(HandlePaytableClicked);
                _soundToggleButton?.onClick.AddListener(HandleSoundToggle);
                _resetButton?.onClick.AddListener(HandleResetClicked);
            }
            else
            {
                _spinButton?.onClick.RemoveListener(HandleSpinClicked);
                _betDecreaseButton?.onClick.RemoveListener(HandleBetDecrease);
                _betIncreaseButton?.onClick.RemoveListener(HandleBetIncrease);
                _maxBetButton?.onClick.RemoveListener(HandleMaxBet);
                _doubleUpButton?.onClick.RemoveListener(HandleDoubleUpClicked);
                _paytableButton?.onClick.RemoveListener(HandlePaytableClicked);
                _soundToggleButton?.onClick.RemoveListener(HandleSoundToggle);
                _resetButton?.onClick.RemoveListener(HandleResetClicked);
            }
        }

        private void WireEngine(bool subscribe)
        {
            if (_controller == null) return;

            if (subscribe)
            {
                if (_isEngineWired || _controller.Engine == null) return;
                _isEngineWired = true;

                _controller.SpinStarted += HandleSpinStarted;
                _controller.SpinCompleted += HandleSpinCompleted;
                _controller.SuspenseChanged += HandleSuspenseChanged;
                _controller.RefillPromptRequested += ShowRefillPrompt;

                _controller.Engine.BalanceChanged += HandleBalanceChanged;
                _controller.Engine.BetChanged += UpdateBetLabel;
                _controller.Engine.FreeSpinsChanged += UpdateFreeSpinsBadge;
                _controller.Engine.GambleResolved += HandleGambleResolved;

                if (_controller.AudioController != null)
                {
                    _controller.AudioController.MuteChanged += UpdateSoundLabel;
                }
            }
            else
            {
                if (!_isEngineWired) return;
                _isEngineWired = false;

                _controller.SpinStarted -= HandleSpinStarted;
                _controller.SpinCompleted -= HandleSpinCompleted;
                _controller.SuspenseChanged -= HandleSuspenseChanged;
                _controller.RefillPromptRequested -= ShowRefillPrompt;

                if (_controller.Engine != null)
                {
                    _controller.Engine.BalanceChanged -= HandleBalanceChanged;
                    _controller.Engine.BetChanged -= UpdateBetLabel;
                    _controller.Engine.FreeSpinsChanged -= UpdateFreeSpinsBadge;
                    _controller.Engine.GambleResolved -= HandleGambleResolved;
                }

                if (_controller.AudioController != null)
                {
                    _controller.AudioController.MuteChanged -= UpdateSoundLabel;
                }
            }
        }

        private void HandleSpinClicked() => _controller.RequestSpin();
        private void HandleBetDecrease() => _controller.DecreaseBet();
        private void HandleBetIncrease() => _controller.IncreaseBet();
        private void HandleMaxBet() => _controller.SelectMaxBet();

        private void HandlePaytableClicked()
        {
            _controller.AudioController?.PlayUiClick();
            _paytableModal?.Open(_controller.Config, _controller.Engine);
        }

        private void HandleSoundToggle()
        {
            _controller.AudioController?.ToggleMute();
            _controller.AudioController?.PlayUiClick();
        }

        private void HandleDoubleUpClicked()
        {
            if (_controller.Engine == null || !_controller.Engine.CanGambleLastWin || _promptModal == null) return;

            _controller.AudioController?.PlayUiClick();
            int winAmount = _controller.Engine.LastWinAmount;
            _promptModal.Show(
                "DOUBLE OR NOTHING",
                $"Risk {winAmount:N0} G for a 50/50 shot at {winAmount * 2:N0} G?",
                onYes: () => _controller.Engine.TryGambleDoubleUp(out _, out _),
                onNo: () =>
                {
                    _controller.AudioController?.PlayUiClick();
                    SetDoubleUpVisible(false);
                    SetStatusBanner($"COLLECTED +{winAmount:N0} G", Palette.WinEmerald);
                });
        }

        private void HandleResetClicked()
        {
            _controller.AudioController?.PlayUiClick();
            _promptModal?.Show(
                "RESET SESSION",
                "Reset credits to 1,000 G and clear current session stats?",
                onYes: () =>
                {
                    _controller.AudioController?.PlayUiClick();
                    _controller.Engine?.ResetSession();
                    _winEffects?.ClearHighlights();
                    SetDoubleUpVisible(false);
                    SetStatusBanner("SESSION RESET - GOOD LUCK!", Palette.AccentGold);
                    RefreshInteractables();
                });
        }

        private void ShowRefillPrompt()
        {
            _promptModal?.Show(
                "OUT OF CREDITS",
                $"Refill {_controller.Config.RefillAmount:N0} G to keep spinning?",
                onYes: () =>
                {
                    _controller.AudioController?.PlayWin(false, true);
                    _controller.Engine?.RefillCredits();
                    SetStatusBanner($"+{_controller.Config.RefillAmount:N0} G REFILLED!", Palette.WinEmerald);
                    RefreshInteractables();
                });
        }

        private void HandleSpinStarted(SpinOutcome outcome)
        {
            _winEffects?.ClearHighlights();
            SetDoubleUpVisible(false);
            RefreshInteractables();

            string msg = outcome.WasFreeSpin
                ? $"FREE SPIN ({_controller.Config.FreeSpinWinMultiplier}x WIN MULTIPLIER)..."
                : "SPINNING...";
            SetStatusBanner(msg, outcome.WasFreeSpin ? Palette.BonusCyan : Palette.TextPrimary);
        }

        private void HandleSuspenseChanged(bool active)
        {
            _winEffects?.SetSuspenseGlow(active);
            if (active)
            {
                SetStatusBanner("TWO MATCH! ONE MORE FOR THE WIN...", Palette.AccentGold);
            }
        }

        private void HandleSpinCompleted(SpinOutcome outcome)
        {
            RefreshInteractables();

            if (outcome.IsWin)
            {
                _winEffects?.ShowWin(outcome);
                SetDoubleUpVisible(_controller.Engine != null && _controller.Engine.CanGambleLastWin);

                string prefix = outcome.IsJackpot ? "JACKPOT! " : (outcome.AwardedFreeSpins > 0 ? "BONUS WIN! " : "WINNER! ");
                string bonusSuffix = outcome.AwardedFreeSpins > 0 ? $" +{outcome.AwardedFreeSpins} FREE SPINS" : string.Empty;
                Color color = outcome.IsJackpot ? Palette.AccentGold : Palette.WinEmerald;
                SetStatusBanner($"{prefix}+{outcome.Payout:N0} G{bonusSuffix}", color);
                return;
            }

            SetDoubleUpVisible(false);
            if (_controller.Engine != null && _controller.Engine.NeedsRefill())
            {
                SetStatusBanner("NO CREDITS LEFT - CLICK SPIN TO REFILL", Palette.JackpotCrimson);
            }
            else
            {
                SetStatusBanner("TRY AGAIN!", Palette.TextPrimary);
            }
        }

        private void HandleGambleResolved(bool won, int finalWin, int newBalance)
        {
            SetDoubleUpVisible(false);
            RefreshInteractables();

            if (won)
            {
                _controller.AudioController?.PlayWin(false, false);
                _winEffects?.ShowGambleWin(finalWin);
                SetStatusBanner($"DOUBLED! +{finalWin:N0} G", Palette.WinEmerald);
            }
            else
            {
                _controller.AudioController?.PlayLoseThud();
                _winEffects?.ClearHighlights();
                SetStatusBanner("GAMBLE LOST - SPIN AGAIN!", Palette.JackpotCrimson);
            }
        }

        private void HandleBalanceChanged(int targetBalance)
        {
            if (_balanceTween != null) StopCoroutine(_balanceTween);
            int start = _displayedBalance;
            _balanceTween = StartCoroutine(TweenBalanceCoroutine(start, targetBalance));
        }

        private IEnumerator TweenBalanceCoroutine(int from, int to)
        {
            yield return Ease.Tween(0.35f, u =>
            {
                _displayedBalance = Mathf.RoundToInt(Mathf.Lerp(from, to, u));
                UpdateBalanceLabel(_displayedBalance);
            }, Ease.OutCubic);

            _displayedBalance = to;
            UpdateBalanceLabel(to);
            _balanceTween = null;
        }

        private void UpdateBalanceLabel(int value)
        {
            if (_balanceText != null) _balanceText.text = $"{value:N0} G";
        }

        private void UpdateBetLabel(int bet)
        {
            if (_betText != null) _betText.text = $"{bet:N0} G";
        }

        private void UpdateFreeSpinsBadge(int remaining)
        {
            if (_freeSpinsBadgeRoot != null) _freeSpinsBadgeRoot.SetActive(remaining > 0);
            if (_freeSpinsBadgeText != null) _freeSpinsBadgeText.text = $"FREE SPINS: {remaining} (2x)";
        }

        private void UpdateSoundLabel(bool muted)
        {
            if (_soundButtonLabel != null) _soundButtonLabel.text = muted ? "SFX: OFF" : "SFX: ON";
        }

        private void SetStatusBanner(string message, Color color)
        {
            if (_statusBannerText == null) return;
            _statusBannerText.text = message;
            _statusBannerText.color = color;
        }

        private void SetDoubleUpVisible(bool visible)
        {
            if (_doubleUpButton != null) _doubleUpButton.gameObject.SetActive(visible);
        }

        private void RefreshInteractables()
        {
            SlotMachineEngine engine = _controller != null ? _controller.Engine : null;
            bool spinning = engine != null && engine.IsSpinning;
            bool freeSpins = engine != null && engine.FreeSpinsRemaining > 0;

            if (_spinButton != null) _spinButton.interactable = !spinning;
            if (_betDecreaseButton != null) _betDecreaseButton.interactable = !spinning && !freeSpins;
            if (_betIncreaseButton != null) _betIncreaseButton.interactable = !spinning && !freeSpins;
            if (_maxBetButton != null) _maxBetButton.interactable = !spinning && !freeSpins;
            if (_resetButton != null) _resetButton.interactable = !spinning;
        }

        public void ConfigureForSetup(
            SlotMachineController controller,
            PaytableModalView paytable,
            PromptModalView prompt,
            WinEffectsView winEffects,
            TMP_Text balanceText,
            TMP_Text betText,
            TMP_Text statusText,
            TMP_Text freeSpinsText,
            GameObject freeSpinsRoot,
            TMP_Text soundLabel,
            UnityEngine.UI.Button spinBtn,
            UnityEngine.UI.Button betDecBtn,
            UnityEngine.UI.Button betIncBtn,
            UnityEngine.UI.Button maxBetBtn,
            UnityEngine.UI.Button doubleUpBtn,
            UnityEngine.UI.Button paytableBtn,
            UnityEngine.UI.Button soundBtn,
            UnityEngine.UI.Button resetBtn)
        {
            _controller = controller;
            _paytableModal = paytable;
            _promptModal = prompt;
            _winEffects = winEffects;
            _balanceText = balanceText;
            _betText = betText;
            _statusBannerText = statusText;
            _freeSpinsBadgeText = freeSpinsText;
            _freeSpinsBadgeRoot = freeSpinsRoot;
            _soundButtonLabel = soundLabel;
            _spinButton = spinBtn;
            _betDecreaseButton = betDecBtn;
            _betIncreaseButton = betIncBtn;
            _maxBetButton = maxBetBtn;
            _doubleUpButton = doubleUpBtn;
            _paytableButton = paytableBtn;
            _soundToggleButton = soundBtn;
            _resetButton = resetBtn;
        }
    }
}
