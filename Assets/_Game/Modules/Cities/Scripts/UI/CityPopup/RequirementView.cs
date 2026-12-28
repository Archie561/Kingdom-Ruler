using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KingdomRuler.Modules.Cities.UI
{
    /// <summary>
    /// One line of the city window's cost: what is asked for, and either a check mark, or what is missing with a button
    /// that buys it for crystals.
    /// </summary>
    public sealed class RequirementView : MonoBehaviour
    {
        [SerializeField] private CostLineView    _line;
        [SerializeField] private GameObject      _metMark;
        [Tooltip("Under the line, in a layout group with it, so the line is centered while nothing is missing.")]
        [SerializeField] private TextMeshProUGUI _missingLabel;
        [SerializeField] private Button          _buyButton;
        [SerializeField] private TextMeshProUGUI _priceLabel;

        public CostItem Item { get; private set; }

        /// <summary>What was bought flies out of it.</summary>
        public RectTransform BuyButton => (RectTransform)_buyButton.transform;

        public event Action<CostItem> BuyPressed;

        private void Awake() => _buyButton.onClick.AddListener(() => BuyPressed?.Invoke(Item));

        public void Render(RequirementViewData data)
        {
            Item = data.Item;
            _line.Render(data.Line);
            _metMark.SetActive(data.IsMet);

            _missingLabel.gameObject.SetActive(!data.IsMet);
            if (!data.IsMet) _missingLabel.SetText(data.MissingText);

            _buyButton.gameObject.SetActive(data.PriceText != null);
            if (data.PriceText != null) _priceLabel.SetText(data.PriceText);
        }
    }
}
