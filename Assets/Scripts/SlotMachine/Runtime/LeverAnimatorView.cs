using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace SlotMachine.Runtime
{
    /// <summary>
    /// Controls the slot machine lever visuals (Animator + up/down sprite swap) and click interaction.
    /// </summary>
    public sealed class LeverAnimatorView : MonoBehaviour
    {
        private static readonly int PullTriggerHash = Animator.StringToHash("Pull");

        [Header("References")]
        [SerializeField] private UnityEngine.UI.Button _leverButton;
        [SerializeField] private UnityEngine.UI.Image _leverImage;
        [SerializeField] private Animator _animator;
        [SerializeField] private Sprite _leverUpSprite;
        [SerializeField] private Sprite _leverDownSprite;

        [Header("Timing")]
        [SerializeField, Min(0.1f)] private float _holdDownDuration = 0.28f;

        private Coroutine _pullRoutine;

        public event Action LeverPulled;

        private void OnEnable()
        {
            if (_leverButton != null)
            {
                _leverButton.onClick.AddListener(HandleClicked);
            }
        }

        private void OnDisable()
        {
            if (_leverButton != null)
            {
                _leverButton.onClick.RemoveListener(HandleClicked);
            }
        }

        public void SetInteractable(bool interactable)
        {
            if (_leverButton != null)
            {
                _leverButton.interactable = interactable;
            }
        }

        public void PlayPullAnimation()
        {
            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                _animator.SetTrigger(PullTriggerHash);
            }

            if (_pullRoutine != null)
            {
                StopCoroutine(_pullRoutine);
            }

            _pullRoutine = StartCoroutine(SwapSpritesCoroutine());
        }

        private void HandleClicked()
        {
            LeverPulled?.Invoke();
        }

        private IEnumerator SwapSpritesCoroutine()
        {
            if (_leverImage != null && _leverDownSprite != null)
            {
                _leverImage.sprite = _leverDownSprite;
            }

            yield return new WaitForSeconds(_holdDownDuration);

            if (_leverImage != null && _leverUpSprite != null)
            {
                _leverImage.sprite = _leverUpSprite;
            }

            _pullRoutine = null;
        }

        public void ConfigureForSetup(
            UnityEngine.UI.Button button,
            UnityEngine.UI.Image image,
            Animator animator,
            Sprite upSprite,
            Sprite downSprite)
        {
            _leverButton = button;
            _leverImage = image;
            _animator = animator;
            _leverUpSprite = upSprite;
            _leverDownSprite = downSprite;
        }
    }
}
