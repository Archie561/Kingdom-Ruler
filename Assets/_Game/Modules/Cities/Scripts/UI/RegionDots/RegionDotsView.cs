using System.Collections.Generic;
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

        private readonly List<Image> _dots = new();

        public void Render(int count, int shown)
        {
            if (_dots.Count == 0) _dots.Add(_dot);
            while (_dots.Count < count) _dots.Add(Instantiate(_dot, transform));

            for (int i = 0; i < _dots.Count; i++) _dots[i].sprite = i == shown ? _shownSprite : _otherSprite;
        }
    }
}
