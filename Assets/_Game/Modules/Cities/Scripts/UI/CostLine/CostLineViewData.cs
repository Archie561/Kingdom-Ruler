using UnityEngine;

namespace KingdomRuler.Modules.Cities.UI
{
    /// <summary>One thing a city asks for, already localized: "Gold: 3,500", "Wood: 45" or "Medicine: level 3".</summary>
    public readonly struct CostLineViewData
    {
        /// <summary>Null for gold, and while art is outstanding; the view hides the slot.</summary>
        public readonly Sprite Icon;

        public readonly string Text;

        public CostLineViewData(Sprite icon, string text)
        {
            Icon = icon;
            Text = text;
        }
    }
}
