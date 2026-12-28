using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace KingdomRuler.Modules.Cities.UI
{
    /// <summary>
    /// The Kingdom screen, the game's home (GDD §9): the map over the whole screen with a dot for each region at its
    /// edge, the kingdom's level and population in the top corner, and a plate with the region's name and population at
    /// the bottom.
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public sealed class KingdomScreenView : MonoBehaviour
    {
        [Header("Map")]
        [SerializeField] private MapView        _map;
        [SerializeField] private RegionDotsView _dots;

        [Header("Kingdom")]
        [SerializeField] private TextMeshProUGUI _levelLabel;
        [Tooltip("Image type Filled, fillMethod Horizontal, with a sprite — without one Unity draws a full bar.")]
        [SerializeField] private Image           _levelFill;
        [SerializeField] private TextMeshProUGUI _populationLabel;

        [Header("Region plate")]
        [SerializeField] private TextMeshProUGUI _regionNameLabel;
        [Tooltip("Shown instead of the percentage and the bar while the region is locked.")]
        [SerializeField] private GameObject      _lockIcon;
        [SerializeField] private TextMeshProUGUI _percentLabel;
        [SerializeField] private GameObject      _percentBar;
        [Tooltip("Image type Filled, fillMethod Horizontal, with a sprite — without one Unity draws a full bar.")]
        [SerializeField] private Image           _percentFill;
        [Tooltip("A child of the bar. Its anchors are moved to the percentage that opens the next region.")]
        [SerializeField] private RectTransform   _percentMark;
        [SerializeField] private TextMeshProUGUI _goalLabel;

        private CitiesPresenter _presenter;

        [Inject]
        public void Construct(CitiesPresenter presenter) => _presenter = presenter;

        private void Start()
        {
            if (_presenter == null)
            {
                Debug.LogError("[KingdomScreenView] No CitiesPresenter injected — enter Play mode from the " +
                               "Bootstrap scene, which loads Main and injects its views.", this);
                enabled = false;
                return;
            }

            _map.Swiped             += _presenter.Move;
            _map.SpotPressed        += _presenter.OpenCityList;
            _presenter.StateChanged += Refresh;
            Refresh();
        }

        // The presenter outlives this view, so its events must be released.
        private void OnDestroy()
        {
            if (_presenter != null) _presenter.StateChanged -= Refresh;
        }

        private void Refresh()
        {
            var kingdom = _presenter.GetKingdom();
            _levelLabel.SetText(kingdom.Level.ToString());
            _levelFill.fillAmount = kingdom.LevelFill;
            _populationLabel.SetText(kingdom.PopulationText);

            var shown = _presenter.GetRegion(0);
            if (shown == null) return;

            _map.Show(shown.Value, previous: _presenter.GetRegion(-1), next: _presenter.GetRegion(1));
            _dots.Render(_presenter.RegionCount, _presenter.ShownRegionIndex);
            RefreshPlate(shown.Value);
        }

        private void RefreshPlate(RegionViewData region)
        {
            _regionNameLabel.SetText(region.Name);
            _goalLabel.SetText(region.GoalText);

            _lockIcon.SetActive(region.IsLocked);
            _percentLabel.gameObject.SetActive(!region.IsLocked);
            _percentBar.SetActive(!region.IsLocked);
            _percentLabel.SetText(region.Percent + "%");
            _percentFill.fillAmount = region.Percent / 100f;

            _percentMark.gameObject.SetActive(region.MarkPercent > 0);
            float mark = region.MarkPercent / 100f;
            _percentMark.anchorMin = new Vector2(mark, _percentMark.anchorMin.y);
            _percentMark.anchorMax = new Vector2(mark, _percentMark.anchorMax.y);
        }
    }
}
