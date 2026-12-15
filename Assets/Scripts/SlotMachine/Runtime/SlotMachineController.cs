using System;
using SlotMachine.Audio;
using SlotMachine.Core;
using SlotMachine.Data;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SlotMachine.Runtime
{
    /// <summary>
    /// Thin MonoBehaviour orchestrator bridging SlotMachineEngine, the 3 SlotReelViews,
    /// LeverAnimatorView, Audio, and keyboard shortcuts.
    /// </summary>
    public sealed class SlotMachineController : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private SlotMachineConfig _config;

        [Header("Scene Components")]
        [SerializeField] private SlotReelView[] _reels = new SlotReelView[3];
        [SerializeField] private LeverAnimatorView _leverView;
        [SerializeField] private SlotAudioController _audioController;

        private CryptoRandomGenerator _rng;
        private SlotMachineEngine _engine;
        private Action[] _reelStoppedHandlers;
        private int _reelsRemaining;
        private bool _isModalOpen;

        public SlotMachineEngine Engine => _engine;
        public SlotMachineConfig Config => _config;
        public SlotAudioController AudioController => _audioController;

        public event Action<SpinOutcome> SpinStarted;
        public event Action<SpinOutcome> SpinCompleted;
        public event Action<int> ReelStopped;
        public event Action<bool> SuspenseChanged;
        public event Action RefillPromptRequested;

        private void Awake()
        {
            if (_config == null)
            {
                Debug.LogError($"{nameof(SlotMachineController)} on {name} is missing {nameof(SlotMachineConfig)}.", this);
                enabled = false;
                return;
            }

            _rng = new CryptoRandomGenerator();
            _engine = new SlotMachineEngine(_config.ToRules(), _rng);

            for (int i = 0; i < _reels.Length; i++)
            {
                if (_reels[i] == null) continue;
                SlotSymbolId startSymbol = _config.Symbols[(i + 3) % _config.Symbols.Count].Id;
                _reels[i].Initialize(_config.Symbols, startSymbol, i * 2);
            }
        }

        private void OnEnable()
        {
            if (_leverView != null)
            {
                _leverView.LeverPulled += RequestSpin;
            }

            _reelStoppedHandlers = new Action[_reels.Length];
            for (int i = 0; i < _reels.Length; i++)
            {
                if (_reels[i] == null) continue;
                int index = i;
                _reelStoppedHandlers[i] = () => HandleSingleReelStopped(index);
                _reels[i].Ticked += HandleReelTicked;
                _reels[i].Stopped += _reelStoppedHandlers[i];
            }
        }

        private void OnDisable()
        {
            if (_leverView != null)
            {
                _leverView.LeverPulled -= RequestSpin;
            }

            for (int i = 0; i < _reels.Length; i++)
            {
                if (_reels[i] == null) continue;
                _reels[i].Ticked -= HandleReelTicked;
                if (_reelStoppedHandlers != null && i < _reelStoppedHandlers.Length && _reelStoppedHandlers[i] != null)
                {
                    _reels[i].Stopped -= _reelStoppedHandlers[i];
                }
            }
        }

        private void OnDestroy()
        {
            _rng?.Dispose();
        }

        private void Update()
        {
            if (_isModalOpen || _engine == null) return;

            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
            {
                RequestSpin();
            }
        }

        public void SetModalOpen(bool isOpen)
        {
            _isModalOpen = isOpen;
            if (_leverView != null)
            {
                _leverView.SetInteractable(!_isModalOpen && _engine != null && !_engine.IsSpinning);
            }
        }

        public void RequestSpin()
        {
            if (_engine == null || _engine.IsSpinning || _isModalOpen) return;

            if (_engine.NeedsRefill())
            {
                _audioController?.PlayUiClick();
                RefillPromptRequested?.Invoke();
                return;
            }

            if (!_engine.TryStartSpin(out SpinOutcome outcome))
            {
                _audioController?.PlayLoseThud();
                return;
            }

            _audioController?.PlayLeverPull();
            _leverView?.PlayPullAnimation();
            _leverView?.SetInteractable(false);

            _reelsRemaining = _reels.Length;
            SpinStarted?.Invoke(outcome);

            for (int i = 0; i < _reels.Length; i++)
            {
                float duration = _config.BaseSpinDuration + (i * _config.ReelStopStagger);
                bool suspenseOnFinal = outcome.HasAnticipation && i == _reels.Length - 1;
                if (suspenseOnFinal)
                {
                    duration += _config.SuspenseExtraDuration;
                }

                _reels[i].StartSpin(
                    outcome.ReelResults[i],
                    duration,
                    _config.ReelScrollSpeed,
                    suspenseOnFinal,
                    () => OnReelFinished(outcome));
            }
        }

        public void DecreaseBet()
        {
            if (_engine != null && _engine.CycleBet(-1))
            {
                _audioController?.PlayUiClick();
            }
        }

        public void IncreaseBet()
        {
            if (_engine != null && _engine.CycleBet(1))
            {
                _audioController?.PlayUiClick();
            }
        }

        public void SelectMaxBet()
        {
            if (_engine != null && _engine.SetMaxBet())
            {
                _audioController?.PlayUiClick();
            }
        }

        private void HandleReelTicked(bool suspense)
        {
            _audioController?.PlayReelTick(suspense);
        }

        private void HandleSingleReelStopped(int reelIndex)
        {
            _audioController?.PlayReelStop(reelIndex);
            ReelStopped?.Invoke(reelIndex);

            // Trigger anticipation glow right as reel 2 stops if reel 1 & 2 match.
            if (reelIndex == 1 && _reels.Length >= 3
                && _reels[0].CurrentCenterSymbol == _reels[1].CurrentCenterSymbol)
            {
                SuspenseChanged?.Invoke(true);
            }
        }

        private void OnReelFinished(SpinOutcome outcome)
        {
            _reelsRemaining--;
            if (_reelsRemaining > 0) return;

            SuspenseChanged?.Invoke(false);
            _engine.CompleteSpinPresentation();
            _leverView?.SetInteractable(!_isModalOpen);

            if (outcome.IsWin)
            {
                for (int i = 0; i < _reels.Length; i++)
                {
                    _reels[i].PlayWinPulse();
                }

                _audioController?.PlayWin(outcome.IsJackpot, outcome.AwardedFreeSpins > 0);
            }

            SpinCompleted?.Invoke(outcome);
        }

        public void ConfigureForSetup(SlotMachineConfig config, SlotReelView[] reels, LeverAnimatorView lever, SlotAudioController audio)
        {
            _config = config;
            _reels = reels;
            _leverView = lever;
            _audioController = audio;
        }
    }
}
