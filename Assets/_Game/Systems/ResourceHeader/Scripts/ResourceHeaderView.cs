using System;
using KingdomRuler.Shared.Text;
using KingdomRuler.Systems.Ledger;
using KingdomRuler.Systems.Popups;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace KingdomRuler.Systems.ResourceHeader
{
    /// <summary>
    /// The resource header (GDD §13): the bar at the top of every screen with the player's four kinds of
    /// resources, and the tooltip that explains the tapped one. Screens call <see cref="Fly"/>,
    /// <see cref="FlyTradeResource"/> or <see cref="FlyCharacteristic"/> when the player receives something,
    /// and <see cref="DropCharacteristic"/> when points are lost.
    /// </summary>
    /// <remarks>
    /// <para>It lives in the Bootstrap scene, so the screens in Main can be given it. Bootstrap exists
    /// before the save and the texts are loaded, so it stays invisible until <see cref="Show"/>.</para>
    ///
    /// <para>Its Canvas sorts above the popups', so it stays bright over the dimmer. While a popup is open
    /// it lets taps through to the dimmer behind it, which closes the popup as anywhere else.</para>
    ///
    /// <para>While a tooltip is open, an invisible catcher covers the screen behind the bar. It takes the tap
    /// that closes the tooltip, so that tap cannot also swipe a law or switch a tab. The items are in front
    /// of it, so tapping another one switches to that one.</para>
    ///
    /// <para>It polls the totals and writes only what changed; the text is asked for only when
    /// <see cref="NumberFormat.DisplayedValue"/> moves, so an idle header formats nothing.</para>
    /// </remarks>
    [RequireComponent(typeof(Canvas), typeof(CanvasGroup))]
    public sealed class ResourceHeaderView : MonoBehaviour
    {
        [Tooltip("The four items. Matched by each one's own Item, so order does not matter.")]
        [SerializeField] private HeaderItemView[] _items;

        [SerializeField] private HeaderTooltipView _tooltip;

        [Tooltip("The invisible, full-screen catcher behind the bar; active while a tooltip is open.")]
        [SerializeField] private Button _outsideTapCatcher;

        [SerializeField] private ResourceFlightsView _flights;

        private Canvas      _canvas;
        private CanvasGroup _group;

        private ResourceHeaderPresenter _presenter;
        private PopupSystem             _popups;
        private bool                    _isShown;
        private HeaderItem?             _shownTooltip;

        [Inject]
        public void Construct(ResourceHeaderPresenter presenter, PopupSystem popups)
        {
            _presenter = presenter;
            _popups    = popups;
        }

        private void Awake()
        {
            _canvas = GetComponent<Canvas>();
            _group  = GetComponent<CanvasGroup>();
            _canvas.enabled = _isShown;
        }

        // The presenter may outlive this view, so its event must be released.
        private void OnDestroy()
        {
            if (_isShown) _presenter.TextsChanged -= InvalidateTexts;
        }

        /// <summary>Appear. Called once, when the save and the texts are loaded.</summary>
        public void Show()
        {
            if (_isShown) return;
            _isShown = true;

            _presenter.TextsChanged += InvalidateTexts;
            foreach (var item in _items) item.Pressed += _presenter.TapItem;
            _outsideTapCatcher.onClick.AddListener(_presenter.CloseTooltip);

            Render();
            _canvas.enabled = true;
        }

        /// <summary>
        /// Gold or crystals the player just received fly to their item, whose number grows as they land. Call
        /// it in the same frame the Ledger got them, or the number jumps up first.
        /// </summary>
        /// <param name="amount">What the Ledger really took. Nothing received flies nothing.</param>
        /// <param name="from">What they fly out of: the button that was tapped.</param>
        /// <param name="showAmount">Show "+13" at the item. False when the source already shows it.</param>
        public void Fly(HeaderItem item, long amount, RectTransform from, bool showAmount)
        {
            if (amount <= 0) return;

            var target = FindItem(item);
            Play(_presenter.StartFlight(item, amount), target.IconSprite, from, target,
                 showAmount ? _presenter.GainText(amount) : null);
        }

        /// <summary>
        /// A trade resource the player just received flies to its counter, which shows
        /// <see cref="ResourceHeaderPresenter.GetStock"/> and so grows together with the header's total.
        /// The counter shows the amount. Call it in the same frame the Ledger got it.
        /// </summary>
        /// <param name="to">The resource's own counter on the screen; the header's item when there is none.</param>
        public void FlyTradeResource(TradeResourceType type, int amount, RectTransform from, IResourceCounter to = null)
        {
            if (amount <= 0) return;

            Play(_presenter.StartFlight(type, amount), IconOf(type), from, to ?? FindItem(HeaderItem.TradeResources),
                 _presenter.GainText(amount));
        }

        /// <summary>
        /// Points a characteristic just gained fly to its counter, which shows
        /// <see cref="ResourceHeaderPresenter.GetCharacteristic"/> and the amount. Call it in the same frame the
        /// Ledger got them.
        /// </summary>
        /// <param name="to">The characteristic's own counter on the screen; the header's item when there is none.</param>
        public void FlyCharacteristic(CharacteristicType type, int points, RectTransform from, IResourceCounter to = null)
        {
            if (points <= 0) return;

            Play(_presenter.StartFlight(type, points), IconOf(type), from, to ?? FindItem(HeaderItem.Characteristics),
                 _presenter.GainText(points));
        }

        /// <summary>
        /// Gold or crystals the player just lost drop from their item, with the amount in red. Not for spending, which is
        /// no loss (GDD §13).
        /// </summary>
        /// <param name="amount">What was really lost, as a positive number. Nothing lost drops nothing.</param>
        public void Drop(HeaderItem item, long amount) => PlayDrop(IconOf(item), amount, FindItem(item), null);

        /// <summary>Units of a trade resource the player just lost drop from its counter, as <see cref="Drop"/>.</summary>
        /// <param name="from">As the target of <see cref="FlyTradeResource"/>.</param>
        public void DropTradeResource(TradeResourceType type, int amount, IResourceCounter from = null) =>
            PlayDrop(IconOf(type), amount, FindItem(HeaderItem.TradeResources), from);

        /// <summary>Points a characteristic just lost drop from its counter, as <see cref="Drop"/>.</summary>
        /// <param name="from">As the target of <see cref="FlyCharacteristic"/>.</param>
        public void DropCharacteristic(CharacteristicType type, int points, IResourceCounter from = null) =>
            PlayDrop(IconOf(type), points, FindItem(HeaderItem.Characteristics), from);

        // ── The icons that fly, for whoever shows the same thing beside its text ──

        public Sprite IconOf(HeaderItem item) => FindItem(item).IconSprite;

        /// <summary>A resource without art of its own borrows its header item's icon; an Image with no sprite is a white box.</summary>
        public Sprite IconOf(TradeResourceType type) => IconOr(_presenter.TradeResourceIcon(type), HeaderItem.TradeResources);

        /// <summary>As for a trade resource.</summary>
        public Sprite IconOf(CharacteristicType type) => IconOr(_presenter.CharacteristicIcon(type), HeaderItem.Characteristics);

        // ── Private ───────────────────────────────────────────────────────────────

        private void PlayDrop(Sprite icon, long amount, HeaderItemView item, IResourceCounter from)
        {
            if (amount <= 0) return;

            _flights.Drop(icon, _presenter.LossText(amount), (from ?? item).IconPosition);
            _presenter.PlayLossSound();
            item.PlayLoss();
        }

        /// <param name="gainText">Shown at the counter with the first landing; null for none.</param>
        private void Play(ResourceFlight flight, Sprite icon, RectTransform from, IResourceCounter to, string gainText)
        {
            // The middle of the rect, not its position: that is the pivot, which may sit on an edge.
            Vector3 start = from.TransformPoint(from.rect.center);
            _flights.Play(icon, flight.IconCount, start, to.IconPosition, landed: () =>
            {
                bool isFirst = !flight.HasStartedLanding;
                if (isFirst && gainText != null) to.ShowGain(gainText);

                _presenter.LandNext(flight);
                to.PlayLanding();

                // The characteristics item counts levels, so points alone would not show on it at all.
                if (isFirst && flight.Item == HeaderItem.Characteristics) FindItem(flight.Item).PlayLanding();
            });
        }

        private Sprite IconOr(Sprite icon, HeaderItem item) => icon != null ? icon : IconOf(item);

        private HeaderItemView FindItem(HeaderItem item) => Array.Find(_items, i => i.Item == item);

        private void Update()
        {
            if (!_isShown) return;

            bool takesTaps = !_popups.IsAnyOpen;
            if (!takesTaps) _presenter.CloseTooltip();
            if (_group.blocksRaycasts != takesTaps) _group.blocksRaycasts = takesTaps;

            Render();
            RenderTooltip();
        }

        private void Render()
        {
            foreach (var item in _items)
            {
                item.CountTo(_presenter.GetTotal(item.Item));

                long displayed = NumberFormat.DisplayedValue(item.Current);
                if (displayed != item.ShownDisplay) item.SetText(displayed, _presenter.Amount(item.Current));
            }
        }

        /// <summary>Open, move or close the tooltip when the presenter's open item changed.</summary>
        private void RenderTooltip()
        {
            var open = _presenter.OpenItem;
            if (open == _shownTooltip) return;
            _shownTooltip = open;

            _outsideTapCatcher.gameObject.SetActive(open != null);
            if (open == null) _tooltip.Close();

            foreach (var item in _items)
            {
                item.SetOpen(item.Item == open);
                if (item.Item == open) _tooltip.Open(item, () => _presenter.GetTooltip(item.Item));
            }
        }

        private void InvalidateTexts()
        {
            foreach (var item in _items) item.InvalidateText();
        }
    }
}
