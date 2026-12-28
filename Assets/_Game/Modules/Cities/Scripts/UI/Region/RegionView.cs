using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace KingdomRuler.Modules.Cities.UI
{
    /// <summary>One region of the map: its background and its building spots. The same prefab draws every region.</summary>
    /// <remarks>
    /// The background is as wide as the screen and centred, so a shorter screen crops its top and bottom. The spots are
    /// children of the same object and measured from its middle, so they stay on the place painted for them. On a
    /// screen taller than the art, both grow together until the art covers it.
    /// </remarks>
    public sealed class RegionView : MonoBehaviour
    {
        [Tooltip("Holds the background and the spots, anchored to the middle of the screen.")]
        [SerializeField] private RectTransform    _art;
        [SerializeField] private Image            _background;
        [SerializeField] private BuildingSpotView _spotPrefab;

        private readonly List<BuildingSpotView> _spots = new();

        public void Render(RegionViewData data)
        {
            _background.sprite  = data.Background;
            _background.enabled = data.Background != null;
            FitArt();

            while (_spots.Count < data.Spots.Count) _spots.Add(Instantiate(_spotPrefab, _art));
            for (int i = 0; i < _spots.Count; i++)
            {
                bool used = i < data.Spots.Count;
                _spots[i].gameObject.SetActive(used);
                if (used) _spots[i].Render(data.Spots[i]);
            }
        }

        private void OnRectTransformDimensionsChange() => FitArt();

        private void FitArt()
        {
            var sprite = _background != null ? _background.sprite : null;
            if (sprite == null) return;

            // The canvas is always as wide as the art, whatever the phone (CanvasScaler matches the width).
            float width  = _art.sizeDelta.x;
            float height = width * sprite.rect.height / sprite.rect.width;
            _art.sizeDelta = new Vector2(width, height);

            float screenHeight = ((RectTransform)transform).rect.height;
            _art.localScale = Vector3.one * Mathf.Max(1f, screenHeight / height);
        }
    }
}
