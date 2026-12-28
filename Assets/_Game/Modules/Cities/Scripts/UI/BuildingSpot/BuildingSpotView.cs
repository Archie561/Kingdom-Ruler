using System;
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

        public event Action Pressed;

        private void Awake() => _button.onClick.AddListener(() => Pressed?.Invoke());

        public void Render(BuildingSpotViewData data)
        {
            ((RectTransform)transform).anchoredPosition = data.Position;

            _emptyMarker.SetActive(!data.HasCity);

            // An Image without a sprite draws a white box, so hide it instead.
            _cityIcon.sprite  = data.CityIcon;
            _cityIcon.enabled = data.CityIcon != null;
        }
    }
}
