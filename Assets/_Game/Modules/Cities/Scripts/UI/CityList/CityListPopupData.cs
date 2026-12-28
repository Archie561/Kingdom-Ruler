using System.Collections.Generic;

namespace KingdomRuler.Modules.Cities.UI
{
    /// <summary>What <see cref="CityListPopup"/> draws: every city of the region on screen, cheapest first.</summary>
    public readonly struct CityListPopupData
    {
        public readonly IReadOnlyList<CityRowViewData> Cities;

        public CityListPopupData(IReadOnlyList<CityRowViewData> cities) => Cities = cities;
    }
}
