using System;
using System.Collections;
using UnityEngine;

namespace SlotMachine.Core
{
    /// <summary>
    /// Lightweight easing curves and coroutine tween helper running on unscaled time by default
    /// so UI animations remain responsive regardless of timeScale.
    /// </summary>
    public static class Ease
    {
        private const float BackOvershoot = 1.70158f;

        public static float Linear(float t) => Mathf.Clamp01(t);

        public static float OutCubic(float t)
        {
            t = Mathf.Clamp01(t);
            float inv = 1f - t;
            return 1f - (inv * inv * inv);
        }

        public static float InCubic(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * t;
        }

        public static float OutBack(float t)
        {
            t = Mathf.Clamp01(t);
            float c3 = BackOvershoot + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + BackOvershoot * u * u;
        }

        public static IEnumerator Tween(float duration, Action<float> apply, Func<float, float> ease, bool unscaled = true)
        {
            if (duration <= 0f)
            {
                apply?.Invoke(1f);
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < duration)
            {
                float dt = unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
                elapsed += dt;
                float normalized = Mathf.Clamp01(elapsed / duration);
                apply?.Invoke(ease(normalized));
                yield return null;
            }

            apply?.Invoke(1f);
        }
    }
}
