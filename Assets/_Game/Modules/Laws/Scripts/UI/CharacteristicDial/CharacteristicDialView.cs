using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using KingdomRuler.Systems.Ledger;
using KingdomRuler.Systems.ResourceHeader;

namespace KingdomRuler.Modules.Laws.UI
{
    /// <summary>
    /// One characteristic dial: a progress ring, the icon inside it and the level below. Points a law gives
    /// fly to it, and points it takes drop from it.
    /// </summary>
    /// <remarks>
    /// Not a tap target of its own: the whole characteristics panel is one button that opens the
    /// characteristics popup, which is easier to hit on a small screen than one dial.
    /// </remarks>
    public sealed class CharacteristicDialView : MonoBehaviour, IResourceCounter
    {
        [Tooltip("The characteristic this dial shows. Set per instance.")]
        [SerializeField] private CharacteristicType _type;

        [Header("Display")]
        [SerializeField] private Image           _icon;
        [SerializeField] private TextMeshProUGUI _levelLabel;
        [Tooltip("The progress ring: Image type Filled, fillMethod Radial360.")]
        [SerializeField] private Image           _fillBar;
        [Tooltip("The points just gained.")]
        [SerializeField] private AmountLabelView _gainLabel;

        [Header("Animation")]
        [Tooltip("Seconds to slide the ring to a new value within a level.")]
        [SerializeField] private float _barFillDuration = 1.0f;
        [Tooltip("Seconds to top the ring off when a level completes.")]
        [SerializeField] private float _levelUpTopOffDuration = 0.5f;
        [SerializeField] private float _levelUpPunchScale     = 0.5f;
        [SerializeField] private float _levelUpPunchDuration  = 0.5f;
        [Tooltip("How far the dial swells when something lands on it.")]
        [SerializeField] private float _bounceScale    = 0.1f;
        [SerializeField] private float _bounceDuration = 0.2f;

        private LevelFill _fill;
        private Tween     _punchTween;
        private Tween     _bounceTween;

        // Last rendered values, so an unrelated refresh does not rewrite unchanged labels.
        private bool   _hasRendered;
        private Sprite _renderedIcon;
        private int    _renderedLevel;

        public CharacteristicType Type => _type;

        private void Awake() => _fill = new LevelFill(_fillBar, _barFillDuration, _levelUpTopOffDuration);

        private void OnDestroy()
        {
            _fill?.Kill();
            _punchTween?.Kill();
            _bounceTween?.Kill();
        }

        // The ring, not the icon: the icon's slot is hidden while a characteristic has no art.
        public Vector3 IconPosition => _fillBar.transform.TransformPoint(_fillBar.rectTransform.rect.center);

        public void PlayLanding()
        {
            // Completed, not just killed: a landing in the middle of the last bounce must start from full size.
            _bounceTween?.Kill(complete: true);
            _bounceTween = transform
                .DOPunchScale(Vector3.one * _bounceScale, _bounceDuration, 1, 0f)
                .SetUpdate(true);
        }

        public void ShowGain(string text) => _gainLabel.Show(text);

        /// <summary>Draw what changed. Called every frame; a level that went up is celebrated.</summary>
        public void Render(CharacteristicDialViewData data)
        {
            bool firstRender = !_hasRendered;

            if (firstRender || data.Icon != _renderedIcon)
            {
                // An Image without a sprite draws a white box, so hide it instead.
                _icon.sprite  = data.Icon;
                _icon.enabled = data.Icon != null;
            }

            if (firstRender || data.Level != _renderedLevel)
                _levelLabel.SetText(data.Level.ToString());

            _fill.Render(data.Level, data.Progress);
            if (!firstRender && data.Level > _renderedLevel) PlayLevelUp();

            _hasRendered   = true;
            _renderedIcon  = data.Icon;
            _renderedLevel = data.Level;
        }

        private void PlayLevelUp()
        {
            _punchTween?.Kill(complete: true);
            _punchTween = _levelLabel.transform
                .DOPunchScale(Vector3.one * _levelUpPunchScale, _levelUpPunchDuration, 5, 0.1f)
                .SetUpdate(true);
        }
    }
}
