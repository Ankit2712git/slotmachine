using System.Collections;
using SlotMachine.Core;
using SlotMachine.Data;
using TMPro;
using UnityEngine;

namespace SlotMachine.UI
{
    /// <summary>
    /// Handles payline flash, suspense rim highlight, floating win banner popups, and particle bursts.
    /// </summary>
    public sealed class WinEffectsView : MonoBehaviour
    {
        [SerializeField] private UnityEngine.UI.Image _paylineHighlight;
        [SerializeField] private UnityEngine.UI.Image _suspenseGlow;
        [SerializeField] private TMP_Text _floatingWinText;
        [SerializeField] private ParticleSystem _winSparkles;

        private Coroutine _floatingRoutine;

        private void Awake()
        {
            ClearHighlights();
        }

        public void SetSuspenseGlow(bool active)
        {
            if (_suspenseGlow != null)
            {
                _suspenseGlow.gameObject.SetActive(active);
            }
        }

        public void ShowWin(SpinOutcome outcome)
        {
            if (outcome == null || !outcome.IsWin) return;

            Color tint = outcome.IsJackpot ? Palette.AccentGold : Palette.WinEmerald;
            ActivatePayline(tint);
            PlaySparkles(outcome.IsJackpot ? 45 : 24);
            ShowFloatingBanner(outcome.IsJackpot ? $"JACKPOT!\n+{outcome.Payout:N0} G" : $"+{outcome.Payout:N0} G", tint);
        }

        public void ShowGambleWin(int totalWin)
        {
            ActivatePayline(Palette.WinEmerald);
            PlaySparkles(28);
            ShowFloatingBanner($"2x DOUBLED!\n+{totalWin:N0} G", Palette.WinEmerald);
        }

        public void ClearHighlights()
        {
            if (_paylineHighlight != null) _paylineHighlight.gameObject.SetActive(false);
            if (_suspenseGlow != null) _suspenseGlow.gameObject.SetActive(false);
            if (_floatingWinText != null) _floatingWinText.gameObject.SetActive(false);
        }

        private void ActivatePayline(Color color)
        {
            if (_paylineHighlight == null) return;
            _paylineHighlight.color = new Color(color.r, color.g, color.b, 0.85f);
            _paylineHighlight.gameObject.SetActive(true);
        }

        private void PlaySparkles(int burstCount)
        {
            if (_winSparkles == null) return;
            _winSparkles.Emit(burstCount);
        }

        private void ShowFloatingBanner(string text, Color color)
        {
            if (_floatingWinText == null) return;
            if (_floatingRoutine != null) StopCoroutine(_floatingRoutine);
            _floatingRoutine = StartCoroutine(AnimateFloatingBannerCoroutine(text, color));
        }

        private IEnumerator AnimateFloatingBannerCoroutine(string text, Color color)
        {
            _floatingWinText.text = text;
            _floatingWinText.color = color;
            _floatingWinText.gameObject.SetActive(true);

            RectTransform rt = _floatingWinText.rectTransform;
            Vector2 basePos = Vector2.zero;
            rt.anchoredPosition = basePos;

            yield return Ease.Tween(0.28f, u =>
            {
                float s = Mathf.Lerp(0.4f, 1.0f, u);
                rt.localScale = new Vector3(s, s, 1f);
            }, Ease.OutBack);

            yield return new WaitForSecondsRealtime(0.95f);

            yield return Ease.Tween(0.25f, u =>
            {
                rt.anchoredPosition = basePos + new Vector2(0f, 36f * u);
                Color c = color;
                c.a = 1f - u;
                _floatingWinText.color = c;
            }, Ease.OutCubic);

            _floatingWinText.gameObject.SetActive(false);
            rt.anchoredPosition = basePos;
            rt.localScale = Vector3.one;
            _floatingRoutine = null;
        }

        public void ConfigureForSetup(
            UnityEngine.UI.Image paylineHighlight,
            UnityEngine.UI.Image suspenseGlow,
            TMP_Text floatingWinText,
            ParticleSystem winSparkles)
        {
            _paylineHighlight = paylineHighlight;
            _suspenseGlow = suspenseGlow;
            _floatingWinText = floatingWinText;
            _winSparkles = winSparkles;
        }
    }
}
