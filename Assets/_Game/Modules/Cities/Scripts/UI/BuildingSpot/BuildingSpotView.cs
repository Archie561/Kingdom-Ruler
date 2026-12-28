using UnityEngine;
using UnityEngine.UI;

namespace KingdomRuler.Modules.Cities.UI
{
    /// <summary>One building spot on the map: the city that stands there, or the marker of an empty spot.</summary>
    public sealed class BuildingSpotView : MonoBehaviour
    {
        [SerializeField] private Image      _cityIcon;
        [SerializeField] private GameObject _emptyMarker;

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
