using System.Collections.Generic;
using UnityEngine;
using KingdomRuler.Systems.Popups;

namespace KingdomRuler.Modules.Cities.UI
{
    /// <summary>
    /// The cities that can be built in the region, in a scrolling list. Opened by tapping an empty spot; a tap outside
    /// closes it.
    /// </summary>
    /// <remarks>
    /// The choice is a city, by its place in the list. No row can be tapped yet: the first caller is the city window
    /// (<c>docs/plans/cities-plan.md</c>, step 8).
    /// </remarks>
    public sealed class CityListPopup : Popup<CityListPopupData, int>
    {
        [Tooltip("The scrolling content the rows are placed in.")]
        [SerializeField] private RectTransform _content;
        [SerializeField] private CityRowView   _rowPrefab;

        private readonly List<CityRowView> _rows = new();

        protected override void Render(CityListPopupData data)
        {
            while (_rows.Count < data.Cities.Count) _rows.Add(Instantiate(_rowPrefab, _content));
            for (int i = 0; i < data.Cities.Count; i++) _rows[i].Render(data.Cities[i]);
        }
    }
}
