using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace KingdomRuler.Modules.Cities.UI
{
    /// <summary>
    /// The Kingdom screen, the game's home (GDD §9): the map over the whole screen with a dot for each region at its
    /// edge, the kingdom's level and population in the top corner, and a plate with the region's name, population and
    /// bonus at the bottom.
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public sealed class KingdomScreenView : MonoBehaviour
    {
        [Header("Map")]
        [SerializeField] private MapView        _map;
        [SerializeField] private RegionDotsView _dots;

        [Header("Banner")]
        [SerializeField] private AnnouncementView _announcements;

        [Header("Kingdom")]
        [SerializeField] private Transform       _levelBadge;
        [SerializeField] private TextMeshProUGUI _levelLabel;
        [Tooltip("Image type Filled, fillMethod Horizontal, with a sprite — without one Unity draws a full bar.")]
        [SerializeField] private Image           _levelFill;
        [SerializeField] private TextMeshProUGUI _populationLabel;

        [Header("Region plate")]
        [SerializeField] private TextMeshProUGUI _regionNameLabel;
        [Tooltip("Shown instead of the percentage and the bar while the region is locked.")]
        [SerializeField] private GameObject      _lockIcon;
        [SerializeField] private TextMeshProUGUI _percentLabel;
        [Tooltip("Shown beside the percentage while the region is at 100%.")]
        [SerializeField] private GameObject      _perfectBadge;
        [SerializeField] private GameObject      _percentBar;
        [Tooltip("Image type Filled, fillMethod Horizontal, with a sprite — without one Unity draws a full bar.")]
        [SerializeField] private Image           _percentFill;
        [Tooltip("A child of the bar. Its anchors are moved to the percentage that opens the next region.")]
        [SerializeField] private RectTransform   _percentMark;
        [SerializeField] private TextMeshProUGUI _goalLabel;
        [SerializeField] private TextMeshProUGUI _bonusLabel;

        [Header("Counting after a build or a demolish")]
        [Tooltip("Seconds before the numbers move, so that the windows over the map have closed.")]
        [SerializeField] private float _countDelay    = 0.25f;
        [SerializeField] private float _countDuration = 0.8f;
        [Tooltip("How far a badge swells at a new level or a perfect region.")]
        [SerializeField] private float _punchScale    = 0.4f;
        [SerializeField] private float _punchDuration = 0.5f;

        private CitiesPresenter _presenter;

        // The numbers on the labels and bars now.
        private KingdomViewData _kingdom;
        private float           _percent;
        private Tween           _countTween;
        private Tween           _levelPunch;
        private Tween           _perfectPunch;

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

            _map.Swiped               += _presenter.Move;
            _map.SpotPressed          += _presenter.OpenSpot;
            _announcements.Shown      += Celebrate;
            _presenter.StateChanged   += Refresh;
            _presenter.CityBuilt      += ShowBuilt;
            _presenter.CityDemolished += ShowDemolished;
            _presenter.Announced      += _announcements.Announce;
            Refresh();
        }

        // A tab switch mid-count must not leave a number behind that is not true.
        private void OnDisable()
        {
            _countTween?.Kill(complete: true);
            _levelPunch?.Kill(complete: true);
            _perfectPunch?.Kill(complete: true);
        }

        // The presenter outlives this view, so its events must be released.
        private void OnDestroy()
        {
            if (_presenter == null) return;
            _presenter.StateChanged   -= Refresh;
            _presenter.CityBuilt      -= ShowBuilt;
            _presenter.CityDemolished -= ShowDemolished;
            _presenter.Announced      -= _announcements.Announce;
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
            _perfectBadge.SetActive(region.IsPerfect);
            DrawPercent(region.Percent);

            _percentMark.gameObject.SetActive(region.MarkPercent > 0);
            float mark = region.MarkPercent / 100f;
            _percentMark.anchorMin = new Vector2(mark, _percentMark.anchorMin.y);
            _percentMark.anchorMax = new Vector2(mark, _percentMark.anchorMax.y);
        }

        // ── A city was built or demolished ────────────────────────────────────────

        private void ShowBuilt(int spot)
        {
            RefreshCounting();
            _map.PlayBuilt(spot);
        }

        private void ShowDemolished(int spot, Sprite city)
        {
            RefreshCounting();
            _map.PlayDemolished(spot, city);
        }

        /// <summary>Everything is drawn as it is now, and the numbers count there from what they were.</summary>
        private void RefreshCounting()
        {
            var   kingdomBefore = _kingdom;
            float percentBefore = _percent;

            Refresh();
            Count(kingdomBefore, _kingdom, percentBefore, _percent);
        }

        private void Count(KingdomViewData fromKingdom, KingdomViewData toKingdom, float fromPercent, float toPercent)
        {
            DrawKingdom(fromKingdom);
            DrawPercent(fromPercent);

            _countTween = DOVirtual
                .Float(0f, 1f, _countDuration, t =>
                {
                    int levelBefore = (int)_kingdom.LevelProgress;
                    DrawKingdom(new KingdomViewData(
                        fromKingdom.LevelProgress + (toKingdom.LevelProgress - fromKingdom.LevelProgress) * t,
                        fromKingdom.Population + (long)((toKingdom.Population - fromKingdom.Population) * (double)t)));
                    DrawPercent(Mathf.Lerp(fromPercent, toPercent, t));
                    if ((int)_kingdom.LevelProgress > levelBefore) Punch(ref _levelPunch, _levelBadge);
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

        private void Celebrate(AnnouncementKind kind)
        {
            _presenter.PlayAnnounced(kind);
            if (kind == AnnouncementKind.RegionPerfect)  Punch(ref _perfectPunch, _perfectBadge.transform);
            if (kind == AnnouncementKind.RegionUnlocked) _dots.PlayUnlocked(_presenter.FurthestRegionIndex);
        }

        private void Punch(ref Tween tween, Transform badge)
        {
            tween?.Kill(complete: true);
            tween = badge.DOPunchScale(Vector3.one * _punchScale, _punchDuration, 6, 0.4f).SetUpdate(true);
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

        /// <summary>With everything on the plate that follows from it.</summary>
        private void DrawPercent(float percent)
        {
            _percent = percent;
            _percentLabel.SetText((int)percent + "%");
            _percentFill.fillAmount = percent / 100f;
            _bonusLabel.SetText(_presenter.RegionBonusText((int)percent));
        }
    }
}
