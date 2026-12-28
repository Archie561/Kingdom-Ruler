using System;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace KingdomRuler.Systems.ResourceHeader
{
    /// <summary>
    /// The one tooltip the four header items share (GDD §13). It opens under an item, and re-reads what it
    /// shows a few times a second, so its numbers stay live.
    /// </summary>
    /// <remarks>
    /// Its object is inactive while closed. It takes no taps itself: a tap on it closes it, like a tap
    /// anywhere else outside the bar (<see cref="ResourceHeaderView"/>).
    /// </remarks>
    public sealed class HeaderTooltipView : MonoBehaviour
    {
        /// <summary>The same rate as an open popup's.</summary>
        private const float RefreshIntervalSeconds = 0.25f;

        [SerializeField] private CanvasGroup   _group;
        [Tooltip("Anchored to the top right corner of the safe area.")]
        [SerializeField] private RectTransform _panel;
        [SerializeField] private RectTransform _arrow;

        [Header("Contents")]
        [SerializeField] private TextMeshProUGUI _titleLabel;
        [SerializeField] private TextMeshProUGUI _totalLabel;
        [SerializeField] private TextMeshProUGUI _incomeLabel;
        [SerializeField] private TextMeshProUGUI _hintLabel;
        [SerializeField] private GameObject      _characteristicsGrid;
        [SerializeField] private HeaderTooltipRowView[] _characteristicRows;
        [SerializeField] private GameObject      _tradeResourcesGrid;
        [SerializeField] private HeaderTooltipRowView[] _tradeResourceRows;

        [Header("Layout, in canvas units")]
        [Tooltip("Width of the two tooltips that list something.")]
        [SerializeField] private float _wideWidth   = 1010f;
        [Tooltip("Width of the gold and crystals tooltips.")]
        [SerializeField] private float _narrowWidth = 690f;
        [Tooltip("Gap between the panel and the right edge of the screen.")]
        [SerializeField] private float _rightMargin = 35f;
        [Tooltip("The least distance between the arrow and the panel's left edge.")]
        [SerializeField] private float _arrowInset  = 90f;

        [Header("Animation")]
        [SerializeField] private float _openDuration    = 0.18f;
        [SerializeField] private float _closeDuration   = 0.12f;
        [Tooltip("Scale it opens from and closes to, as a fraction of its full size.")]
        [SerializeField] private float _hiddenScale     = 0.85f;

        private Func<HeaderTooltipViewData> _readData;
        private HeaderTooltipRowView[]      _rows;
        private float                       _secondsUntilRefresh;
        private Tween                       _tween;

        private void OnDestroy() => _tween?.Kill();

        /// <summary>Open under <paramref name="item"/>, also when it is already open under another one.</summary>
        /// <param name="readData">Read now and then again and again while open, so it must only read.</param>
        public void Open(HeaderItemView item, Func<HeaderTooltipViewData> readData)
        {
            _readData = readData;
            _rows = item.Item switch
            {
                HeaderItem.Characteristics => _characteristicRows,
                HeaderItem.TradeResources  => _tradeResourceRows,
                _                          => Array.Empty<HeaderTooltipRowView>()
            };
            _characteristicsGrid.SetActive(item.Item == HeaderItem.Characteristics);
            _tradeResourcesGrid.SetActive(item.Item == HeaderItem.TradeResources);

            gameObject.SetActive(true);
            Refresh();
            PlaceUnder(item.transform.position, _rows.Length > 0 ? _wideWidth : _narrowWidth);
            PlayOpen();
        }

        public void Close()
        {
            _tween?.Kill();
            _tween = DOTween.Sequence()
                .Join(_group.DOFade(0f, _closeDuration))
                .Join(_panel.DOScale(_hiddenScale, _closeDuration).SetEase(Ease.InQuad))
                .SetUpdate(true)
                .OnComplete(() => gameObject.SetActive(false));
        }

        private void Update()
        {
            _secondsUntilRefresh -= Time.unscaledDeltaTime;
            if (_secondsUntilRefresh <= 0f) Refresh();
        }

        private void Refresh()
        {
            _secondsUntilRefresh = RefreshIntervalSeconds;
            var data = _readData();

            // `text`, not SetText: only `text` skips the rebuild when nothing changed.
            _titleLabel.text = data.Title;
            _totalLabel.text = data.Total;
            RenderOptional(_incomeLabel, data.Income);
            RenderOptional(_hintLabel,   data.Hint);

            for (int i = 0; i < data.Rows.Count; i++) _rows[i].Render(data.Rows[i]);
        }

        private static void RenderOptional(TextMeshProUGUI label, string text)
        {
            label.gameObject.SetActive(text != null);
            label.text = text;
        }

        /// <summary>
        /// A tooltip ends at the right margin, or further left when it could not reach its item from there, as on the
        /// wide canvas of a tablet. Its pivot is put under the item, so that the arrow points at the item and the
        /// panel grows out of it.
        /// </summary>
        private void PlaceUnder(Vector3 itemPosition, float width)
        {
            var   area      = (RectTransform)_panel.parent;
            float fromRight = area.rect.xMax - _rightMargin - area.InverseTransformPoint(itemPosition).x;
            float pivot     = Mathf.Max(1f - fromRight / width, _arrowInset / width);

            _panel.sizeDelta        = new Vector2(width, _panel.sizeDelta.y);
            _panel.pivot            = new Vector2(pivot, 1f);
            _panel.anchoredPosition = new Vector2(-_rightMargin - fromRight, _panel.anchoredPosition.y);

            _arrow.anchorMin = _arrow.anchorMax = new Vector2(pivot, 1f);
        }

        private void PlayOpen()
        {
            _tween?.Kill();
            _group.alpha      = 0f;
            _panel.localScale = Vector3.one * _hiddenScale;

            _tween = DOTween.Sequence()
                .Join(_group.DOFade(1f, _openDuration))
                .Join(_panel.DOScale(1f, _openDuration).SetEase(Ease.OutBack))
                .SetUpdate(true);
        }
    }
}
