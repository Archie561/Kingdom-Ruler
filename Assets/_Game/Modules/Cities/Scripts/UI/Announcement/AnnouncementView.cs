using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KingdomRuler.Modules.Cities.UI
{
    /// <summary>
    /// The banner over the map for a new kingdom level, an unlocked region and a perfect one. One city can bring several
    /// of them, so they wait for each other.
    /// </summary>
    /// <remarks>
    /// On its own Canvas, because it animates over parts that do not. It takes no taps, so the map can be used under it.
    /// </remarks>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class AnnouncementView : MonoBehaviour
    {
        [SerializeField] private RectTransform   _panel;
        [SerializeField] private Image           _icon;
        [SerializeField] private TextMeshProUGUI _label;

        [Header("Icons")]
        [SerializeField] private Sprite _levelIcon;
        [SerializeField] private Sprite _unlockedIcon;
        [SerializeField] private Sprite _perfectIcon;

        [Header("Animation (seconds)")]
        [Tooltip("Before the first banner, so that the city has risen and the numbers have counted up.")]
        [SerializeField] private float _delay        = 1f;
        [SerializeField] private float _showDuration = 0.3f;
        [SerializeField] private float _holdDuration = 1.8f;
        [SerializeField] private float _hideDuration = 0.3f;

        private readonly Queue<AnnouncementViewData> _waiting = new();

        private CanvasGroup _group;
        private Sequence    _sequence;

        /// <summary>A banner appears now, which may be a while after it was announced.</summary>
        public event Action<AnnouncementKind> Shown;

        private void Awake()
        {
            _group       = GetComponent<CanvasGroup>();
            _group.alpha = 0f;
        }

        // A banner the player walked away from is dropped: it would celebrate something long past.
        private void OnDisable()
        {
            _sequence?.Kill();
            _sequence = null;
            _waiting.Clear();
            _group.alpha = 0f;
        }

        public void Announce(AnnouncementViewData announcement)
        {
            _waiting.Enqueue(announcement);
            if (_sequence == null) PlayNext(_delay);
        }

        private void PlayNext(float delay)
        {
            _sequence = null;
            if (_waiting.Count == 0) return;

            var next = _waiting.Dequeue();
            _sequence = DOTween.Sequence()
                .AppendInterval(delay)
                .AppendCallback(() => Appear(next))
                .Append(_panel.DOScale(1f, _showDuration).SetEase(Ease.OutBack))
                .AppendInterval(_holdDuration)
                .Append(_group.DOFade(0f, _hideDuration))
                .SetUpdate(true)
                .OnComplete(() => PlayNext(0f));
        }

        private void Appear(AnnouncementViewData announcement)
        {
            _icon.sprite = announcement.Kind switch
            {
                AnnouncementKind.KingdomLevel   => _levelIcon,
                AnnouncementKind.RegionUnlocked => _unlockedIcon,
                _                               => _perfectIcon
            };
            _label.SetText(announcement.Text);
            _panel.localScale = Vector3.one * 0.6f;
            _group.alpha      = 1f;
            Shown?.Invoke(announcement.Kind);
        }
    }
}
