using System;
using System.Collections.Generic;

namespace KingdomRuler.Systems.ResourceHeader
{
    /// <summary>What the tooltip shows for one header item, already localized.</summary>
    /// <remarks>Numbers are written in full here: the header above it already shows them abbreviated.</remarks>
    public readonly struct HeaderTooltipViewData
    {
        public readonly string Title;

        /// <summary>The item's total, beside the title: "Total level 14", "480 / 700", "12,480".</summary>
        public readonly string Total;

        /// <summary>One line per characteristic or trade resource. Empty for gold and crystals.</summary>
        public readonly IReadOnlyList<HeaderTooltipRowViewData> Rows;

        /// <summary>The income line. Null for every item but gold.</summary>
        public readonly string Income;

        /// <summary>What the resource is for or where it comes from. Null when the rows say enough.</summary>
        public readonly string Hint;

        public HeaderTooltipViewData(string title, string total, IReadOnlyList<HeaderTooltipRowViewData> rows = null,
                                     string income = null, string hint = null)
        {
            Title  = title;
            Total  = total;
            Rows   = rows ?? Array.Empty<HeaderTooltipRowViewData>();
            Income = income;
            Hint   = hint;
        }
    }
}
