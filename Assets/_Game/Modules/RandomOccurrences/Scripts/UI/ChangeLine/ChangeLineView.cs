using TMPro;
using UnityEngine;
using UnityEngine.UI;
using KingdomRuler.Systems.ResourceHeader;

namespace KingdomRuler.Modules.RandomOccurrences.UI
{
    /// <summary>One line of what a letter gave or took, and its flight to the header or its drop from it.</summary>
    public sealed class ChangeLineView : MonoBehaviour
    {
        [SerializeField] private Image           _icon;
        [SerializeField] private TextMeshProUGUI _label;
        [SerializeField] private Color           _gainColor = new(0.18f, 0.42f, 0.17f, 1f);
        [SerializeField] private Color           _lossColor = new(0.60f, 0.17f, 0.13f, 1f);

        private ChangeLineViewData _data;

        public void Render(ChangeLineViewData data, ResourceHeaderView header)
        {
            _data = data;

            _icon.sprite = data.TradeResource is { } resource        ? header.IconOf(resource)
                         : data.Characteristic is { } characteristic ? header.IconOf(characteristic)
                         :                                             header.IconOf(HeaderItem.Gold);
            _label.SetText(data.Text);
            _label.color = data.IsGain ? _gainColor : _lossColor;
        }

        /// <summary>A gain flies from this line to the header, a loss drops from it. Call it in the same frame the Ledger changed.</summary>
        public void Play(ResourceHeaderView header)
        {
            var from = _icon.rectTransform;

            // Each call does nothing for an amount of the other sign, or of 0.
            if (_data.TradeResource is { } resource)
            {
                header.FlyTradeResource(resource, (int)_data.Amount, from);
                header.DropTradeResource(resource, (int)-_data.Amount);
            }
            else if (_data.Characteristic is { } characteristic)
            {
                header.FlyCharacteristic(characteristic, (int)_data.Amount, from);
                header.DropCharacteristic(characteristic, (int)-_data.Amount);
            }
            else
            {
                header.Fly(HeaderItem.Gold, _data.Amount, from, showAmount: true);
                header.Drop(HeaderItem.Gold, -_data.Amount);
            }
        }
    }
}
