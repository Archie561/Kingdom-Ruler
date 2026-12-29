using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using KingdomRuler.Systems.ResourceHeader;

namespace KingdomRuler.Modules.RandomOccurrences.UI
{
    /// <summary>
    /// One answer to a decision: a wide button with its text on the left and its cost on the right. Switched off, with the
    /// cost in red and a line that says why, while the player cannot pay all of it.
    /// </summary>
    public sealed class DecisionOptionView : MonoBehaviour
    {
        /// <summary>How many different things there is room to ask for. <c>OccurrencesContentTests</c> keeps every option within it.</summary>
        public const int CostLineCount = 3;

        [SerializeField] private Button          _button;
        [SerializeField] private TextMeshProUGUI _label;

        [Header("What it costs")]
        [SerializeField] private CostLineView[] _costs;
        [SerializeField] private GameObject     _freeLabel;
        [Tooltip("Says why the button is off.")]
        [SerializeField] private GameObject     _notEnoughLabel;

        [Header("Colors")]
        [SerializeField] private Color _textColor        = new(0.227f, 0.141f, 0.094f, 1f);
        [SerializeField] private Color _disabledColor    = new(0.48f, 0.40f, 0.31f, 1f);
        [SerializeField] private Color _missingCostColor = new(0.60f, 0.17f, 0.13f, 1f);

        public event Action Pressed;

        private void Awake() => _button.onClick.AddListener(() => Pressed?.Invoke());

        public void Render(DecisionOptionViewData data, ResourceHeaderView header)
        {
            _button.interactable = data.CanAfford;
            _notEnoughLabel.SetActive(!data.CanAfford);
            _label.SetText(data.Text);
            _label.color = data.CanAfford ? _textColor : _disabledColor;

            _freeLabel.SetActive(data.Costs.Count == 0);
            for (int i = 0; i < _costs.Length; i++)
            {
                bool used = i < data.Costs.Count;
                _costs[i].gameObject.SetActive(used);
                if (used) _costs[i].Render(data.Costs[i], data.CanAfford ? _textColor : _missingCostColor, header);
            }
        }
    }
}
