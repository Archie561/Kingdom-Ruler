using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;

namespace KingdomRuler.Modules.Cities.UI
{
    /// <summary>
    /// The map: regions one above the other, moved by swipes that snap to one region at a time (GDD §9). Up for the
    /// next region, down for the previous one.
    /// </summary>
    /// <remarks>
    /// <para><b>Two regions are enough for any number of them</b>: the one shown, and the neighbour the drag uncovers.
    /// They change places when a swipe is committed. At rest the neighbour is switched off, so an idle map costs
    /// nothing.</para>
    ///
    /// <para><b>The pictures are stacked edge to edge</b>, a picture's height apart rather than a screen's. They are
    /// higher than most screens, so regions one screen apart would overlap.</para>
    ///
    /// <para><see cref="Swiped"/> fires the moment the finger lets go: the region changes at once, and the map only
    /// catches up with it.</para>
    ///
    /// <para>The object itself carries an invisible Image, because a drag needs something to hit. A drag that starts on
    /// a child comes here too, and the EventSystem then never counts it as a tap on that child.</para>
    /// </remarks>
    public sealed class MapView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private RegionView _shown;
        [SerializeField] private RegionView _neighbour;

        // Distances are in canvas units; pointer deltas are converted in OnDrag.
        [Header("Swipe")]
        [Tooltip("A drag this long changes the region however slow it was. A fraction of the screen's height.")]
        [Range(0.05f, 1f)]
        [SerializeField] private float _longDragFraction = 0.2f;

        [Tooltip("A shorter drag changes the region too when it was at least this fast, in canvas units per second.")]
        [SerializeField] private float _flickSpeed = 800f;

        [Tooltip("No drag shorter than this changes the region, however fast. In canvas units.")]
        [SerializeField] private float _flickMinDistance = 60f;

        [Tooltip("How much of the drag the map follows where there is no further region.")]
        [Range(0f, 1f)]
        [SerializeField] private float _edgeGive = 0.15f;

        [Header("Animation")]
        [SerializeField] private float _settleDuration = 0.35f;

        private RegionViewData? _previous;
        private RegionViewData? _next;

        // How far the shown region is above its place. Above 0 the next region is in view, below 0 the previous one.
        private float _offset;
        private int   _drawnNeighbour;   // the step to the region _neighbour draws; 0 for none

        private int?  _dragPointer;      // a second finger must not move the map as well
        private float _grabbedAt;
        private float _dragged;
        private float _dragStartTime;

        private Tween _settleTween;

        /// <summary>The player moved to another region: 1 for the next, -1 for the previous one.</summary>
        public event Action<int> Swiped;

        /// <summary>The player tapped a spot of the shown region.</summary>
        public event Action<int> SpotPressed;

        /// <summary>Half of each picture, because they are placed by their middles.</summary>
        private float Distance => (_shown.Height + _neighbour.Height) / 2f;

        private void Awake()
        {
            ForwardTaps(_shown);
            ForwardTaps(_neighbour);
        }

        // The screen can be hidden mid-swipe (a tab switch); never come back between two regions.
        private void OnDisable()
        {
            _settleTween?.Kill();
            _dragPointer = null;
            _offset      = 0f;
            Place();
        }

        /// <summary>Null for a neighbour that does not exist: the shown region is the first or the last one.</summary>
        public void Show(RegionViewData shown, RegionViewData? previous, RegionViewData? next)
        {
            _previous = previous;
            _next     = next;

            _shown.Render(shown);
            _drawnNeighbour = 0;   // its data may be new too
            Place();
        }

        /// <summary>A city was just built on a spot of the shown region.</summary>
        public void PlayBuilt(int spot) => _shown.PlayBuilt(spot);

        /// <summary>A city was just demolished on a spot of the shown region.</summary>
        public void PlayDemolished(int spot, Sprite city) => _shown.PlayDemolished(spot, city);

        // ── Drag gesture ──────────────────────────────────────────────────────────

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (_dragPointer.HasValue) return;

            _settleTween?.Kill();
            _dragPointer   = eventData.pointerId;
            _grabbedAt     = HasNeighbour(Math.Sign(_offset)) ? _offset : _offset / Mathf.Max(0.01f, _edgeGive);
            _dragged       = 0f;
            _dragStartTime = Time.unscaledTime;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _dragPointer) return;

            _dragged += eventData.delta.y / GetComponentInParent<Canvas>().rootCanvas.scaleFactor;

            float offset = _grabbedAt + _dragged;
            _offset = HasNeighbour(Math.Sign(offset)) ? Mathf.Clamp(offset, -Distance, Distance) : offset * _edgeGive;
            Place();
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _dragPointer) return;
            _dragPointer = null;

            float length  = Mathf.Abs(_dragged);
            float seconds = Time.unscaledTime - _dragStartTime;
            bool  isLong  = length >= ((RectTransform)transform).rect.height * _longDragFraction;
            bool  isFlick = length >= _flickMinDistance && length >= _flickSpeed * seconds;

            int step = Math.Sign(_dragged);
            if ((isLong || isFlick) && HasNeighbour(step)) MoveTo(step);
            else Settle();
        }

        // ── Private ───────────────────────────────────────────────────────────────

        /// <summary>
        /// Both regions are on screen while the map settles, and the two change places, so which one is shown is
        /// decided at the tap.
        /// </summary>
        private void ForwardTaps(RegionView region) =>
            region.SpotPressed += spot => { if (region == _shown) SpotPressed?.Invoke(spot); };

        private bool HasNeighbour(int step) => step > 0 ? _next.HasValue : step < 0 && _previous.HasValue;

        private void MoveTo(int step)
        {
            // The neighbour becomes the shown region where it already is. The clamp matters only for a swipe that
            // caught the map still arriving from the last one: there is no third region to fill the screen with.
            _offset = Mathf.Clamp(_offset - step * Distance, -Distance, Distance);
            (_shown, _neighbour) = (_neighbour, _shown);

            Settle();
            Swiped?.Invoke(step);
        }

        private void Settle()
        {
            _settleTween?.Kill();
            _settleTween = DOTween.To(() => _offset, MoveMap, 0f, _settleDuration).SetEase(Ease.OutCubic).SetUpdate(true);
        }

        private void MoveMap(float offset)
        {
            _offset = offset;
            Place();
        }

        private void Place()
        {
            int step = Math.Sign(_offset);
            var data = step > 0 ? _next : step < 0 ? _previous : null;

            _neighbour.gameObject.SetActive(data.HasValue);
            if (data.HasValue && step != _drawnNeighbour) _neighbour.Render(data.Value);
            _drawnNeighbour = step;

            ((RectTransform)_shown.transform).anchoredPosition     = new Vector2(0f, _offset);
            ((RectTransform)_neighbour.transform).anchoredPosition = new Vector2(0f, _offset - step * Distance);
        }
    }
}
