using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KingdomRuler.Modules.Cities.UI
{
    /// <summary>
    /// One city of the list: its picture, name, population, XP and cost. A tap anywhere on it opens the city. One that
    /// stands already is dimmed, marked "Built", and cannot be tapped.
    /// </summary>
    public sealed class CityRowView : MonoBehaviour
    {
        /// <summary>How many things a city may ask for at most. <c>CitiesContentTests</c> checks every city.</summary>
        public const int CostLineCount = 6;

        [Tooltip("On the root, over the row's own background.")]
        [SerializeField] private Button           _button;
        [SerializeField] private CityPortraitView _portrait;
        [SerializeField] private TextMeshProUGUI  _nameLabel;
        [SerializeField] private TextMeshProUGUI  _populationLabel;
        [SerializeField] private TextMeshProUGUI  _xpLabel;

        [Header("Cost")]
        [SerializeField] private CostLineView[] _costLines;

        [Header("Already standing")]
        [SerializeField] private GameObject  _builtMark;
        [Tooltip("Everything on the row except the mark.")]
        [SerializeField] private CanvasGroup _content;
        [Range(0f, 1f)]
        [SerializeField] private float       _builtAlpha = 0.45f;

        public event Action Pressed;

        private void Awake() => _button.onClick.AddListener(() => Pressed?.Invoke());

        public void Render(CityRowViewData data)
        {
            _portrait.Render(data.Illustration, data.Tier);
            _nameLabel.SetText(data.Name);
            _populationLabel.SetText(data.PopulationText);
            _xpLabel.SetText(data.XpText);

            for (int i = 0; i < _costLines.Length; i++)
            {
                bool used = i < data.Cost.Count;
                _costLines[i].gameObject.SetActive(used);
                if (used) _costLines[i].Render(data.Cost[i]);
            }

            _button.interactable = !data.IsBuilt;
            _builtMark.SetActive(data.IsBuilt);
            _content.alpha = data.IsBuilt ? _builtAlpha : 1f;
        }
    }
}
