using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace KingdomRuler.Modules.Cities.UI
{
    /// <summary>
    /// One building spot on the map: the city that stands there, or the marker of an empty spot. The whole spot can be
    /// tapped, not only the picture on it.
    /// </summary>
    public sealed class BuildingSpotView : MonoBehaviour
    {
        [SerializeField] private Image      _cityIcon;
        [SerializeField] private GameObject _emptyMarker;
        [Tooltip("On the root, over an invisible raycast-target image as large as the spot.")]
        [SerializeField] private Button     _button;

        [Header("Animation of a new and of a demolished city (seconds)")]
        [Tooltip("Before it starts, so that the windows over the map have closed.")]
        [SerializeField] private float _riseDelay    = 0.25f;
        [SerializeField] private float _riseDuration = 0.5f;
        [SerializeField] private float _fallDuration = 0.35f;

        private BuildingSpotViewData _data;
        private Tween                _tween;

        public event Action Pressed;

        private void Awake() => _button.onClick.AddListener(() => Pressed?.Invoke());

        // A tab switch or a swipe mid-animation must not leave a half-grown or a demolished city behind.
        private void OnDisable() => Render(_data);

        /// <summary>Draw the spot as it is. Ends any animation on it.</summary>
        public void Render(BuildingSpotViewData data)
        {
            _data = data;
            _tween?.Kill();
            _cityIcon.transform.localScale    = Vector3.one;
            _emptyMarker.transform.localScale = Vector3.one;

            ((RectTransform)transform).anchoredPosition = data.Position;

            _emptyMarker.SetActive(!data.HasCity);

            // An Image without a sprite draws a white box, so hide it instead.
            _cityIcon.sprite  = data.CityIcon;
            _cityIcon.enabled = data.CityIcon != null;
        }

        /// <summary>The city on this spot was just built: it rises from the ground.</summary>
        public void PlayBuilt()
        {
            _cityIcon.transform.localScale = Vector3.zero;
            _tween = _cityIcon.transform.DOScale(1f, _riseDuration).SetDelay(_riseDelay).SetEase(Ease.OutBack).SetUpdate(true);
        }

        /// <summary>
        /// The city on this spot was just demolished: it is shown once more, sinks into the ground, and the marker of
        /// the empty spot takes its place.
        /// </summary>
        /// <param name="city">The picture of the city that stood here; the spot itself is drawn as empty already.</param>
        public void PlayDemolished(Sprite city)
        {
            _cityIcon.sprite  = city;
            _cityIcon.enabled = city != null;
            _emptyMarker.transform.localScale = Vector3.zero;

            _tween = DOTween.Sequence()
                .AppendInterval(_riseDelay)
                .Append(_cityIcon.transform.DOScale(0f, _fallDuration).SetEase(Ease.InBack))
                .Append(_emptyMarker.transform.DOScale(1f, _fallDuration).SetEase(Ease.OutBack))
                .SetUpdate(true)
                .OnComplete(() => Render(_data));
        }
    }
}
