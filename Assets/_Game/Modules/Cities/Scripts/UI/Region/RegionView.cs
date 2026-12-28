using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KingdomRuler.Modules.Cities.UI
{
    /// <summary>
    /// One region of the map: its background, its building spots, and fog while it is locked. The same prefab draws
    /// every region.
    /// </summary>
    /// <remarks>
    /// The art is centred and larger than any usual screen: a phone crops its sides, a short screen its top and bottom.
    /// The spots are children of the same object and measured from its middle, so they stay on the place painted for
    /// them. On a screen even larger than the art, both grow together until the art covers it.
    /// </remarks>
    public sealed class RegionView : MonoBehaviour
    {
        /// <summary>How high a region's art is, in canvas units. Its width follows from the picture's shape.</summary>
        private const float ArtHeight = 2400f;

        [Tooltip("Holds the background, the fog and the spots, anchored to the middle of the screen.")]
        [SerializeField] private RectTransform    _art;
        [SerializeField] private Image            _background;
        [SerializeField] private GameObject       _fog;
        [SerializeField] private BuildingSpotView _spotPrefab;

        private readonly List<BuildingSpotView> _spots = new();

        /// <summary>The player tapped a spot, by its place in the region's list of spots.</summary>
        public event Action<int> SpotPressed;

        /// <summary>How high the art is on this screen, in canvas units. Never less than the screen itself.</summary>
        public float Height => _art.sizeDelta.y * _art.localScale.y;

        public void Render(RegionViewData data)
        {
            _background.sprite  = data.Background;
            _background.enabled = data.Background != null;
            _fog.SetActive(data.IsLocked);
            FitArt();

            while (_spots.Count < data.Spots.Count) AddSpot();
            for (int i = 0; i < _spots.Count; i++)
            {
                bool used = i < data.Spots.Count;
                _spots[i].gameObject.SetActive(used);
                if (used) _spots[i].Render(data.Spots[i]);
            }
        }

        public void PlayBuilt(int spot) => _spots[spot].PlayBuilt();

        public void PlayDemolished(int spot, Sprite city) => _spots[spot].PlayDemolished(city);

        private void AddSpot()
        {
            int place = _spots.Count;
            var spot  = Instantiate(_spotPrefab, _art);
            spot.Pressed += () => SpotPressed?.Invoke(place);
            _spots.Add(spot);
        }

        private void OnRectTransformDimensionsChange() => FitArt();

        private void FitArt()
        {
            var sprite = _background != null ? _background.sprite : null;
            if (sprite == null) return;

            float artWidth = ArtHeight * sprite.rect.width / sprite.rect.height;
            _art.sizeDelta = new Vector2(artWidth, ArtHeight);

            var screen = ((RectTransform)transform).rect;
            _art.localScale = Vector3.one * Mathf.Max(1f, screen.width / artWidth, screen.height / ArtHeight);
        }
    }
}
