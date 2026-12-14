using System;
using System.Collections;
using System.Collections.Generic;
using SlotMachine.Core;
using SlotMachine.Data;
using UnityEngine;
using UnityEngine.UI;

namespace SlotMachine.Runtime
{
    /// <summary>
    /// Controls smooth vertical scrolling, wind-up anticipation, staggered deceleration,
    /// and spring settle bounce for a single masked slot reel column.
    /// </summary>
    public sealed class SlotReelView : MonoBehaviour
    {
        private const int VisibleCellCount = 5;
        private const int CenterCellIndex = 2;
        private const float CellPitch = 100f;
        private const float WindUpOffset = -14f;
        private const float WindUpDuration = 0.08f;
        private const float SettleDuration = 0.42f;
        private const int SettleWrapSteps = 3;

        [Header("Reel References")]
        [SerializeField] private RectTransform _stripContainer;
        [SerializeField] private UnityEngine.UI.Image[] _cellImages = new UnityEngine.UI.Image[VisibleCellCount];

        private readonly SlotSymbolId[] _cellIds = new SlotSymbolId[VisibleCellCount];
        private IReadOnlyList<SymbolDefinition> _symbolCatalog;
        private Dictionary<SlotSymbolId, Sprite> _spriteLookup;
        private float _scrollOffset;
        private int _stripCursor;
        private Coroutine _spinRoutine;
        private bool _isSuspense;

        public bool IsSpinning { get; private set; }
        public SlotSymbolId CurrentCenterSymbol => _cellIds[CenterCellIndex];

        public event Action<bool> Ticked;
        public event Action Stopped;

        public void Initialize(IReadOnlyList<SymbolDefinition> catalog, SlotSymbolId initialSymbol, int startOffset)
        {
            _symbolCatalog = catalog;
            _spriteLookup = new Dictionary<SlotSymbolId, Sprite>(catalog.Count);
            for (int i = 0; i < catalog.Count; i++)
            {
                _spriteLookup[catalog[i].Id] = catalog[i].Sprite;
            }

            _stripCursor = Mathf.Abs(startOffset);
            for (int i = 0; i < VisibleCellCount; i++)
            {
                SlotSymbolId id = i == CenterCellIndex
                    ? initialSymbol
                    : catalog[(i + _stripCursor) % catalog.Count].Id;
                AssignCell(i, id);
            }

            _scrollOffset = 0f;
            ApplyCellPositions(0f);
        }

        public void StartSpin(
            SlotSymbolId targetSymbol,
            float cruiseDuration,
            float scrollSpeed,
            bool suspenseHighlight,
            Action onCompleted)
        {
            if (_spinRoutine != null)
            {
                StopCoroutine(_spinRoutine);
            }

            _isSuspense = suspenseHighlight;
            IsSpinning = true;
            _spinRoutine = StartCoroutine(SpinCoroutine(targetSymbol, cruiseDuration, scrollSpeed, onCompleted));
        }

        public void PlayWinPulse()
        {
            StartCoroutine(PulseCenterCellCoroutine());
        }

        private IEnumerator SpinCoroutine(
            SlotSymbolId targetSymbol,
            float cruiseDuration,
            float scrollSpeed,
            Action onCompleted)
        {
            // 1. Brief upward wind-up before dropping into high-speed spin.
            yield return Ease.Tween(WindUpDuration, u => ApplyCellPositions(WindUpOffset * u), Ease.OutCubic, false);

            // 2. High-speed cruise while cycling through the symbol catalog.
            float elapsed = 0f;
            while (elapsed < cruiseDuration)
            {
                float dt = Time.deltaTime;
                elapsed += dt;
                AdvanceScroll(scrollSpeed * dt, injectTargetOnStep: false, targetSymbol: targetSymbol, stepsLeft: 0);
                yield return null;
            }

            // 3. Decelerate smoothly over an exact number of cell pitches so targetSymbol lands dead-center.
            float remainingToNextBoundary = CellPitch - _scrollOffset;
            float settleDistance = remainingToNextBoundary + (SettleWrapSteps * CellPitch);
            int remainingSteps = SettleWrapSteps + 1;
            float lastCovered = 0f;

            yield return Ease.Tween(SettleDuration, eased =>
            {
                float covered = settleDistance * eased;
                float delta = covered - lastCovered;
                lastCovered = covered;

                if (delta > 0f)
                {
                    int stepped = AdvanceScroll(delta, injectTargetOnStep: true, targetSymbol: targetSymbol, stepsLeft: remainingSteps);
                    remainingSteps -= stepped;
                }
            }, Ease.OutCubic, false);

            // Ensure exact alignment & spring overshoot settle bounce.
            _scrollOffset = 0f;
            AssignCell(CenterCellIndex, targetSymbol);
            ApplyCellPositions(0f);

            yield return Ease.Tween(0.14f, u =>
            {
                float bounce = Mathf.Sin(u * Mathf.PI) * -10f;
                ApplyCellPositions(bounce);
            }, Ease.Linear, false);

            ApplyCellPositions(0f);
            IsSpinning = false;
            _isSuspense = false;
            _spinRoutine = null;

            Stopped?.Invoke();
            onCompleted?.Invoke();
        }

        private int AdvanceScroll(float deltaPixels, bool injectTargetOnStep, SlotSymbolId targetSymbol, int stepsLeft)
        {
            _scrollOffset += deltaPixels;
            int wraps = 0;

            while (_scrollOffset >= CellPitch)
            {
                _scrollOffset -= CellPitch;
                wraps++;

                // Shift cells downward: bottom cell wraps to top.
                for (int i = VisibleCellCount - 1; i > 0; i--)
                {
                    _cellIds[i] = _cellIds[i - 1];
                    _cellImages[i].sprite = _cellImages[i - 1].sprite;
                }

                // A newly wrapped top cell reaches CenterCellIndex after 2 more wraps (when stepsLeft == 3).
                int currentRemaining = stepsLeft - wraps + 1;
                SlotSymbolId nextId = (injectTargetOnStep && currentRemaining == 3)
                    ? targetSymbol
                    : DrawVisualCyclingSymbol();

                AssignCell(0, nextId);
                Ticked?.Invoke(_isSuspense);
            }

            ApplyCellPositions(_scrollOffset);
            return wraps;
        }

        private SlotSymbolId DrawVisualCyclingSymbol()
        {
            _stripCursor = (_stripCursor + 1) % _symbolCatalog.Count;
            return _symbolCatalog[_stripCursor].Id;
        }

        private void AssignCell(int index, SlotSymbolId id)
        {
            _cellIds[index] = id;
            if (_cellImages[index] != null && _spriteLookup.TryGetValue(id, out Sprite sprite))
            {
                _cellImages[index].sprite = sprite;
            }
        }

        private void ApplyCellPositions(float verticalOffset)
        {
            for (int i = 0; i < VisibleCellCount; i++)
            {
                if (_cellImages[i] == null) continue;
                float baseY = (CenterCellIndex - i) * CellPitch;
                Vector2 pos = _cellImages[i].rectTransform.anchoredPosition;
                pos.y = baseY - verticalOffset;
                _cellImages[i].rectTransform.anchoredPosition = pos;
            }
        }

        private IEnumerator PulseCenterCellCoroutine()
        {
            UnityEngine.UI.Image center = _cellImages[CenterCellIndex];
            if (center == null) yield break;

            RectTransform rt = center.rectTransform;
            yield return Ease.Tween(0.28f, u =>
            {
                float s = 1f + Mathf.Sin(u * Mathf.PI) * 0.22f;
                rt.localScale = new Vector3(s, s, 1f);
            }, Ease.OutBack);

            rt.localScale = Vector3.one;
        }

        public void SetCellImagesForSetup(RectTransform stripContainer, UnityEngine.UI.Image[] images)
        {
            _stripContainer = stripContainer;
            _cellImages = images;
        }
    }
}
