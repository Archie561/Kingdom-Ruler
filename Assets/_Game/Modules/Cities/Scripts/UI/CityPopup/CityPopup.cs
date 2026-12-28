using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;
using KingdomRuler.Systems.Popups;
using KingdomRuler.Systems.ResourceHeader;

namespace KingdomRuler.Modules.Cities.UI
{
    /// <summary>
    /// One city before it is built (GDD §9): its picture and description, what it gives, its whole cost with what is
    /// missing, and Build. Each missing part has its price in crystals. Opened from the city list; a tap outside goes
    /// back to the list.
    /// </summary>
    /// <remarks>
    /// <para><b>This window is the confirmation</b>, so nothing opens after Build. The button is off while anything is
    /// missing. A purchase is confirmed, and this window stays open under the question.</para>
    ///
    /// <para>The Presenter that opened it calls <see cref="PlayBought"/> on it: by its numbers alone the window cannot
    /// tell a purchase from a warehouse filling up.</para>
    /// </remarks>
    public sealed class CityPopup : Popup<CityPopupData, CityPopupChoice>
    {
        [SerializeField] private CityPortraitView _portrait;
        [SerializeField] private TextMeshProUGUI  _nameLabel;
        [SerializeField] private TextMeshProUGUI  _descriptionLabel;
        [SerializeField] private TextMeshProUGUI  _populationLabel;
        [SerializeField] private TextMeshProUGUI  _xpLabel;

        [Tooltip("As many as a city may ask for; the unused ones are hidden.")]
        [SerializeField] private RequirementView[] _requirements;
        [SerializeField] private Button            _buildButton;

        private ResourceHeaderView _header;

        [Inject]
        public void Construct(ResourceHeaderView header) => _header = header;

        private void Awake()
        {
            _buildButton.onClick.AddListener(() => Choose(CityPopupChoice.Build));
            foreach (var requirement in _requirements)
                requirement.BuyPressed += item => Choose(new CityPopupChoice(item));
        }

        protected override void Render(CityPopupData data)
        {
            _portrait.Render(data.Illustration, data.Tier);
            _nameLabel.SetText(data.Name);
            _descriptionLabel.SetText(data.Description);
            _populationLabel.SetText(data.PopulationText);
            _xpLabel.SetText(data.XpText);

            for (int i = 0; i < _requirements.Length; i++)
            {
                bool used = i < data.Requirements.Count;
                _requirements[i].gameObject.SetActive(used);
                if (used) _requirements[i].Render(data.Requirements[i]);
            }

            _buildButton.interactable = data.CanBuild;
        }

        /// <summary>
        /// The missing part of a line was bought: it flies to the header. Call it in the same frame the Ledger got it.
        /// </summary>
        /// <remarks>Levels do not fly: they are not points on their way, and the header counts them at once.</remarks>
        public void PlayBought(CostItem item, long amount)
        {
            if (item.Characteristic.HasValue) return;

            var from = Array.Find(_requirements, r => r.Item.Equals(item)).BuyButton;
            if (item.TradeResource is { } type) _header.FlyTradeResource(type, (int)amount, from);
            else                                _header.Fly(HeaderItem.Gold, amount, from, showAmount: true);
        }
    }
}
