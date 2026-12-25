using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KingdomRuler.Systems.ResourceHeader
{
    /// <summary>One characteristic or one trade resource in the tooltip: icon, name, value and a thin bar.</summary>
    public sealed class HeaderTooltipRowView : MonoBehaviour
    {
        [SerializeField] private Image           _icon;
        [SerializeField] private TextMeshProUGUI _nameLabel;
        [SerializeField] private TextMeshProUGUI _valueLabel;

        [Tooltip("Child of the bar's track, anchored to its left edge; its right anchor is the fill.")]
        [SerializeField] private Image _fill;

        [Header("Colours")]
        [SerializeField] private Color _textColor     = Color.black;
        [SerializeField] private Color _fullTextColor = Color.red;
        [SerializeField] private Color _fillColor     = Color.green;
        [SerializeField] private Color _fullFillColor = Color.red;

        /// <summary>Draw the row. Called several times a second, so it only uses setters that skip an equal value.</summary>
        public void Render(HeaderTooltipRowViewData data)
        {
            // Switched off, not just invisible, so the name moves into the empty slot.
            _icon.sprite = data.Icon;
            _icon.gameObject.SetActive(data.Icon != null);

            // `text`, not SetText: only `text` skips the rebuild when nothing changed.
            _nameLabel.text   = data.Name;
            _valueLabel.text  = data.Value;
            _valueLabel.color = data.IsFull ? _fullTextColor : _textColor;

            _fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(data.Fill), 1f);
            _fill.color = data.IsFull ? _fullFillColor : _fillColor;
        }
    }
}
