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

        [Header("Animation of a new city")]
        [Tooltip("Seconds before it rises, so that the windows over the map have closed.")]
        [SerializeField] private float _riseDelay    = 0.25f;
        [SerializeField] private float _riseDuration = 0.5f;

        private Tween _riseTween;

        public event Action Pressed;

        private void Awake() => _button.onClick.AddListener(() => Pressed?.Invoke());

        // A tab switch or a swipe mid-animation must not leave a half-grown city behind.
        private void OnDisable()
        {
            _riseTween?.Kill();
            _cityIcon.transform.localScale = Vector3.one;
        }

        public void Render(BuildingSpotViewData data)
        {
            ((RectTransform)transform).anchoredPosition = data.Position;

            _emptyMarker.SetActive(!data.HasCity);

            // An Image without a sprite draws a white box, so hide it instead.
            _cityIcon.sprite  = data.CityIcon;
            _cityIcon.enabled = data.CityIcon != null;
        }

        /// <summary>The city on this spot was just built: it rises from the ground.</summary>
        public void PlayBuilt()
        {
            _riseTween?.Kill();
            _cityIcon.transform.localScale = Vector3.zero;
            _riseTween = _cityIcon.transform.DOScale(1f, _riseDuration).SetDelay(_riseDelay).SetEase(Ease.OutBack).SetUpdate(true);
        }
    }
}
