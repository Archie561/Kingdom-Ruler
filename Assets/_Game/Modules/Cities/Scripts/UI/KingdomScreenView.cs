using DG.Tweening;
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

        [Header("Counting up after a build")]
        [Tooltip("Seconds before the numbers move, so that the windows over the map have closed.")]
        [SerializeField] private float _countDelay    = 0.25f;
        [SerializeField] private float _countDuration = 0.8f;

        private CitiesPresenter _presenter;

        // The numbers on the labels and bars now.
        private KingdomViewData _kingdom;
        private float           _percent;
        private Tween           _countTween;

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
            _presenter.CityBuilt    += ShowBuilt;
            Refresh();
        }

        // A tab switch mid-count must not leave a number behind that is not true.
        private void OnDisable() => _countTween?.Kill(complete: true);

        // The presenter outlives this view, so its events must be released.
        private void OnDestroy()
        {
            if (_presenter == null) return;
            _presenter.StateChanged -= Refresh;
            _presenter.CityBuilt    -= ShowBuilt;
        }

        private void Refresh()
        {
            _countTween?.Kill();
            DrawKingdom(_presenter.GetKingdom());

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
            DrawPercent(region.Percent);

            _percentMark.gameObject.SetActive(region.MarkPercent > 0);
            float mark = region.MarkPercent / 100f;
            _percentMark.anchorMin = new Vector2(mark, _percentMark.anchorMin.y);
            _percentMark.anchorMax = new Vector2(mark, _percentMark.anchorMax.y);
        }

        // ── A city was built ──────────────────────────────────────────────────────

        /// <summary>Everything is drawn as it is now; then the city rises, and the numbers count up from what they were.</summary>
        private void ShowBuilt(int spot)
        {
            var   kingdomBefore = _kingdom;
            float percentBefore = _percent;

            Refresh();
            _map.PlayBuilt(spot);
            CountUp(kingdomBefore, _kingdom, percentBefore, _percent);
        }

        private void CountUp(KingdomViewData fromKingdom, KingdomViewData toKingdom, float fromPercent, float toPercent)
        {
            DrawKingdom(fromKingdom);
            DrawPercent(fromPercent);

            _countTween = DOVirtual
                .Float(0f, 1f, _countDuration, t =>
                {
                    DrawKingdom(new KingdomViewData(
                        fromKingdom.LevelProgress + (toKingdom.LevelProgress - fromKingdom.LevelProgress) * t,
                        fromKingdom.Population + (long)((toKingdom.Population - fromKingdom.Population) * (double)t)));
                    DrawPercent(Mathf.Lerp(fromPercent, toPercent, t));
                })
                .SetDelay(_countDelay)
                .SetEase(Ease.OutQuad)
                .SetUpdate(true)
                // Exactly the real numbers at the end, whatever rounding happened on the way.
                .OnComplete(() =>
                {
                    DrawKingdom(toKingdom);
                    DrawPercent(toPercent);
                });
        }

        // ── Numbers ───────────────────────────────────────────────────────────────

        private void DrawKingdom(KingdomViewData kingdom)
        {
            _kingdom = kingdom;

            int level = (int)kingdom.LevelProgress;
            _levelLabel.SetText(level.ToString());
            _levelFill.fillAmount = (float)(kingdom.LevelProgress - level);
            _populationLabel.SetText(_presenter.Amount(kingdom.Population));
        }

        private void DrawPercent(float percent)
        {
            _percent = percent;
            _percentLabel.SetText((int)percent + "%");
            _percentFill.fillAmount = percent / 100f;
        }
    }
}
