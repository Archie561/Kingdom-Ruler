using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace KingdomRuler.Modules.Cities.UI
{
    /// <summary>
    /// The column of dots at the edge of the map: one per region, in map order from the top, with the shown one
    /// highlighted. It only tells where the player is; it is not a control.
    /// </summary>
    public sealed class RegionDotsView : MonoBehaviour
    {
        [Tooltip("The first dot. The others are copies of it.")]
        [SerializeField] private Image  _dot;
        [SerializeField] private Sprite _shownSprite;
        [SerializeField] private Sprite _otherSprite;

        [Header("Animation of a region that opened")]
        [SerializeField] private float _punchScale    = 1f;
        [SerializeField] private float _punchDuration = 0.8f;

        private readonly List<Image> _dots = new();

        private Tween _punch;

        private void OnDisable() => _punch?.Kill(complete: true);

        public void Render(int count, int shown)
        {
            if (_dots.Count == 0) _dots.Add(_dot);
            while (_dots.Count < count) _dots.Add(Instantiate(_dot, transform));

            for (int i = 0; i < _dots.Count; i++) _dots[i].sprite = i == shown ? _shownSprite : _otherSprite;
        }

        /// <summary>A region just opened: its dot pulses, to show where it is.</summary>
        public void PlayUnlocked(int region)
        {
            _punch?.Kill(complete: true);
            _punch = _dots[region].transform.DOPunchScale(Vector3.one * _punchScale, _punchDuration, 4, 0.5f).SetUpdate(true);
        }
    }
}
