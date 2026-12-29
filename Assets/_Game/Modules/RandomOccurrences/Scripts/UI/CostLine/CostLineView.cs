using TMPro;
using UnityEngine;
using UnityEngine.UI;
using KingdomRuler.Systems.ResourceHeader;

namespace KingdomRuler.Modules.RandomOccurrences.UI
{
    /// <summary>One thing an option of a decision costs: the amount and its icon.</summary>
    public sealed class CostLineView : MonoBehaviour
    {
        [SerializeField] private Image           _icon;
        [SerializeField] private TextMeshProUGUI _label;

        public void Render(CostLineViewData data, Color color, ResourceHeaderView header)
        {
            _icon.sprite = data.TradeResource is { } resource ? header.IconOf(resource) : header.IconOf(HeaderItem.Gold);
            _label.SetText(data.Text);
            _label.color = color;
        }
    }
}
