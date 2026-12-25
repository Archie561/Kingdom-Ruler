using System;
using DG.Tweening;
using KingdomRuler.Shared.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KingdomRuler.Systems.ResourceHeader
{
    /// <summary>
    /// One header item: its icon, with its number under it. A change counts up or down to the new number
    /// instead of jumping. A tap on it opens or closes its tooltip.
    /// </summary>
    public sealed class HeaderItemView : MonoBehaviour, IResourceCounter
    {
        [Tooltip("Which of the four items this shows. Set per instance.")]
        [SerializeField] private HeaderItem _item;
        [SerializeField] private Image           _icon;
        [SerializeField] private TextMeshProUGUI _numberLabel;
        [Tooltip("What the item just gained, shown under it.")]
        [SerializeField] private AmountLabelView _gainLabel;
        [Tooltip("Covers the whole item, over a raycast-target background.")]
        [SerializeField] private Button _button;

        [Header("Face")]
        [SerializeField] private Image _face;
        [SerializeField] private Color _faceColor     = Color.gray;
        [Tooltip("While this item's tooltip is open.")]
        [SerializeField] private Color _openFaceColor = Color.white;

        [Header("Animation")]
        [Tooltip("Seconds to count to a new number.")]
        [SerializeField] private float _countDuration  = 0.4f;
        [Tooltip("How far the icon swells when something lands on it.")]
        [SerializeField] private float _bounceScale    = 0.2f;
        [SerializeField] private float _bounceDuration = 0.2f;
        [Tooltip("The icon's tint at the start of the shake for a loss.")]
        [SerializeField] private Color _lossColor     = new(1f, 0.35f, 0.3f, 1f);
        [Tooltip("How far the icon shakes sideways, in canvas units.")]
        [SerializeField] private float _shakeDistance = 10f;
        [SerializeField] private float _shakeDuration = 0.5f;

        private bool  _hasTarget;
        private long  _target;
        private Tween _countTween;
        private Tween _iconTween;

        public HeaderItem Item         => _item;
        public Sprite     IconSprite   => _icon.sprite;
        public Vector3    IconPosition => _icon.transform.position;

        public event Action<HeaderItem> Pressed;

        /// <summary>The number to write now: on its way to the last <see cref="CountTo"/>, then exactly it.</summary>
        public long Current { get; private set; }

        /// <summary>The displayed value on the label; the header refreshes the text when it differs.</summary>
        public long ShownDisplay { get; private set; } = long.MinValue;

        private void Awake() => _button.onClick.AddListener(() => Pressed?.Invoke(_item));

        private void OnDestroy()
        {
            _countTween?.Kill();
            _iconTween?.Kill();
        }

        /// <summary>Whether this item's tooltip is open, which its face shows.</summary>
        public void SetOpen(bool isOpen) => _face.color = isOpen ? _openFaceColor : _faceColor;

        /// <summary>Head for <paramref name="total"/>. Called every frame; does nothing until the total changes.</summary>
        /// <remarks>
        /// The first total, and a change too small to be seen in an abbreviated number, are taken at once.
        /// The second matters: a large warehouse gains a unit several times a second, and starting a tween
        /// for each would keep an idle screen busy for nothing.
        /// </remarks>
        public void CountTo(long total)
        {
            if (_hasTarget && total == _target) return;

            bool isVisible = _hasTarget && NumberFormat.DisplayedValue(total) != NumberFormat.DisplayedValue(Current);
            _hasTarget = true;
            _target    = total;

            _countTween?.Kill();
            if (!isVisible)
            {
                Current = total;
                return;
            }

            // Not a tween of the number itself: a float would lose digits of a large balance. Rounded, not cut
            // off: a sum of levels often grows by 1, which would otherwise show only when the tween ends.
            long from = Current;
            _countTween = DOVirtual
                .Float(0f, 1f, _countDuration, t => Current = from + (long)Math.Round((total - from) * (double)t))
                .SetEase(Ease.OutQuad)
                .SetUpdate(true)
                .OnComplete(() => Current = total);
        }

        public void SetText(long displayedValue, string text)
        {
            ShownDisplay = displayedValue;
            _numberLabel.SetText(text);
        }

        public void PlayLanding()
        {
            // Completed, not just killed: the next animation must start from the icon's normal look.
            _iconTween?.Kill(complete: true);
            _iconTween = _icon.transform
                .DOPunchScale(Vector3.one * _bounceScale, _bounceDuration, 1, 0f)
                .SetUpdate(true);
        }

        /// <summary>Something this item counts was lost: the icon shakes, red at first.</summary>
        public void PlayLoss()
        {
            _iconTween?.Kill(complete: true);
            _icon.color = _lossColor;
            _iconTween = DOTween.Sequence()
                .Append(_icon.rectTransform.DOPunchAnchorPos(Vector2.right * _shakeDistance, _shakeDuration, 8, 0.5f))
                .Join(_icon.DOColor(Color.white, _shakeDuration).SetEase(Ease.InQuad))
                .SetUpdate(true);
        }

        public void ShowGain(string text) => _gainLabel.Show(text);

        /// <summary>Forget the text on the label, so the next frame asks for it again (a language change).</summary>
        public void InvalidateText() => ShownDisplay = long.MinValue;
    }
}
