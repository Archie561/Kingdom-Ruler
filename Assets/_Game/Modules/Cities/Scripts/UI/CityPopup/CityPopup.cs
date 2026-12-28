using TMPro;
using UnityEngine;
using UnityEngine.UI;
using KingdomRuler.Systems.Popups;

namespace KingdomRuler.Modules.Cities.UI
{
    /// <summary>
    /// One city before it is built (GDD §9): its picture and description, what it gives, its whole cost with what is
    /// missing, and Build. Opened from the city list; a tap outside goes back to the list.
    /// </summary>
    /// <remarks>
    /// <b>This window is the confirmation</b>, so nothing opens after Build. The button is off while anything is
    /// missing.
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

        private void Awake() => _buildButton.onClick.AddListener(() => Choose(CityPopupChoice.Build));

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
    }
}
