using System;
using SlotMachine.Runtime;
using TMPro;
using UnityEngine;

namespace SlotMachine.UI
{
    /// <summary>
    /// Reusable YES / NO confirmation popup built with the provided popup.png and Yes_No_Btn.png assets.
    /// </summary>
    public sealed class PromptModalView : MonoBehaviour
    {
        [SerializeField] private SlotMachineController _controller;
        [SerializeField] private GameObject _root;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _bodyText;
        [SerializeField] private UnityEngine.UI.Button _yesButton;
        [SerializeField] private UnityEngine.UI.Button _noButton;

        private Action _onYes;
        private Action _onNo;

        private void Awake()
        {
            if (_root != null) _root.SetActive(false);
        }

        private void OnEnable()
        {
            _yesButton?.onClick.AddListener(HandleYes);
            _noButton?.onClick.AddListener(HandleNo);
        }

        private void OnDisable()
        {
            _yesButton?.onClick.RemoveListener(HandleYes);
            _noButton?.onClick.RemoveListener(HandleNo);
        }

        public void Show(string title, string body, Action onYes, Action onNo = null)
        {
            _onYes = onYes;
            _onNo = onNo;

            if (_titleText != null) _titleText.text = title;
            if (_bodyText != null) _bodyText.text = body;
            if (_root != null) _root.SetActive(true);
            _controller?.SetModalOpen(true);
        }

        private void HandleYes()
        {
            Action callback = _onYes;
            Hide();
            callback?.Invoke();
        }

        private void HandleNo()
        {
            _controller?.AudioController?.PlayUiClick();
            Action callback = _onNo;
            Hide();
            callback?.Invoke();
        }

        private void Hide()
        {
            _onYes = null;
            _onNo = null;
            if (_root != null) _root.SetActive(false);
            _controller?.SetModalOpen(false);
        }

        public void ConfigureForSetup(
            SlotMachineController controller,
            GameObject root,
            TMP_Text titleText,
            TMP_Text bodyText,
            UnityEngine.UI.Button yesBtn,
            UnityEngine.UI.Button noBtn)
        {
            _controller = controller;
            _root = root;
            _titleText = titleText;
            _bodyText = bodyText;
            _yesButton = yesBtn;
            _noButton = noBtn;
        }
    }
}
