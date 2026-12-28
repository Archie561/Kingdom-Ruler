using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KingdomRuler.Modules.Cities.UI
{
    /// <summary>
    /// One city of the list: its picture in a frame of its tier, name, tier as stars, population, XP and cost. A city
    /// that stands already is dimmed and marked "Built".
    /// </summary>
    public sealed class CityRowView : MonoBehaviour
    {
        /// <summary>How many things a city may ask for at most. <c>CitiesContentTests</c> checks every city.</summary>
        public const int CostLineCount = 6;

        [SerializeField] private Image           _illustration;
        [SerializeField] private TextMeshProUGUI _nameLabel;
        [SerializeField] private TextMeshProUGUI _populationLabel;
        [SerializeField] private TextMeshProUGUI _xpLabel;

        [Header("Tier")]
        [SerializeField] private Image        _frame;
        [Tooltip("The frame's color for a cheap, a medium and an expensive city.")]
        [SerializeField] private Color[]      _frameColors = { Color.gray, Color.white, Color.yellow };
        [Tooltip("As many are shown as the tier's number.")]
        [SerializeField] private GameObject[] _stars;

        [Header("Cost")]
        [SerializeField] private CostLineView[] _costLines;

        [Header("Already standing")]
        [SerializeField] private GameObject  _builtMark;
        [Tooltip("Everything on the row except the mark.")]
        [SerializeField] private CanvasGroup _content;
        [Range(0f, 1f)]
        [SerializeField] private float       _builtAlpha = 0.45f;

        public void Render(CityRowViewData data)
        {
            // An Image without a sprite draws a white box, so hide it instead.
            _illustration.sprite  = data.Illustration;
            _illustration.enabled = data.Illustration != null;

            _nameLabel.SetText(data.Name);
            _populationLabel.SetText(data.PopulationText);
            _xpLabel.SetText(data.XpText);

            int tier = (int)data.Tier;
            _frame.color = _frameColors[tier - 1];
            for (int i = 0; i < _stars.Length; i++) _stars[i].SetActive(i < tier);

            for (int i = 0; i < _costLines.Length; i++)
            {
                bool used = i < data.Cost.Count;
                _costLines[i].gameObject.SetActive(used);
                if (used) _costLines[i].Render(data.Cost[i]);
            }

            _builtMark.SetActive(data.IsBuilt);
            _content.alpha = data.IsBuilt ? _builtAlpha : 1f;
        }
    }
}
