using System;
using UnityEngine;

namespace SlotMachine.Audio
{
    /// <summary>
    /// Plays synthesized retro arcade sound effects with subtle pitch variation and mute state.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class SlotAudioController : MonoBehaviour
    {
        [Header("Audio Clips")]
        [SerializeField] private AudioClip _leverPullClip;
        [SerializeField] private AudioClip _reelTickClip;
        [SerializeField] private AudioClip _reelStopClip;
        [SerializeField] private AudioClip _winChimeClip;
        [SerializeField] private AudioClip _jackpotFanfareClip;
        [SerializeField] private AudioClip _bonusTriggerClip;
        [SerializeField] private AudioClip _uiClickClip;
        [SerializeField] private AudioClip _loseThudClip;

        [Header("Tuning")]
        [SerializeField, Range(0f, 1f)] private float _masterVolume = 0.85f;

        private AudioSource _sfxSource;
        private bool _isMuted;
        private float _lastTickTime;

        public bool IsMuted => _isMuted;

        public event Action<bool> MuteChanged;

        private void Awake()
        {
            _sfxSource = GetComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;
        }

        public void ToggleMute()
        {
            SetMuted(!_isMuted);
        }

        public void SetMuted(bool muted)
        {
            _isMuted = muted;
            MuteChanged?.Invoke(_isMuted);
        }

        public void PlayLeverPull() => PlayOneShot(_leverPullClip, 0.9f, 1f);

        public void PlayReelTick(bool suspenseActive = false)
        {
            // Throttle ticks slightly so 3 spinning reels create a crisp rhythmic cadence without clipping.
            if (Time.unscaledTime - _lastTickTime < 0.045f) return;
            _lastTickTime = Time.unscaledTime;

            float basePitch = suspenseActive ? 1.18f : 1.0f;
            float jitter = UnityEngine.Random.Range(-0.07f, 0.07f);
            PlayOneShot(_reelTickClip, 0.35f, basePitch + jitter);
        }

        public void PlayReelStop(int reelIndex)
        {
            float pitch = 0.95f + (reelIndex * 0.08f);
            PlayOneShot(_reelStopClip, 0.8f, pitch);
        }

        public void PlayWin(bool isJackpot, bool awardedFreeSpins)
        {
            if (isJackpot)
            {
                PlayOneShot(_jackpotFanfareClip, 1.0f, 1f);
            }
            else if (awardedFreeSpins)
            {
                PlayOneShot(_bonusTriggerClip, 0.95f, 1f);
            }
            else
            {
                PlayOneShot(_winChimeClip, 0.9f, 1f);
            }
        }

        public void PlayUiClick() => PlayOneShot(_uiClickClip, 0.65f, UnityEngine.Random.Range(0.96f, 1.04f));

        public void PlayLoseThud() => PlayOneShot(_loseThudClip, 0.7f, 1f);

        private void PlayOneShot(AudioClip clip, float volumeScale, float pitch)
        {
            if (_isMuted || clip == null || _sfxSource == null) return;
            _sfxSource.pitch = pitch;
            _sfxSource.PlayOneShot(clip, _masterVolume * volumeScale);
        }
    }
}
