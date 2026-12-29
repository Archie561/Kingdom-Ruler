using DG.Tweening;
using UnityEngine;
using VContainer;

namespace KingdomRuler.Modules.RandomOccurrences.UI
{
    /// <summary>The badge on the Kingdom tab while a letter waits, so that it is noticed from every screen (GDD §13).</summary>
    /// <remarks>
    /// Placed on the tab in the nav bar's prefab, as <see cref="LetterView"/> is on the Kingdom screen. So Navigation needs no
    /// presenter for it, and no event has to cross from one module to the other (<c>ARCHITECTURE.md</c> §4.6).
    /// </remarks>
    public sealed class LetterBadgeView : MonoBehaviour
    {
        [Tooltip("The picture, a child that is switched on and off.")]
        [SerializeField] private Transform _badge;
        [SerializeField] private float     _showDuration = 0.35f;
        [SerializeField] private float     _hideDuration = 0.15f;

        private OccurrencesPresenter _presenter;
        private Tween                _tween;

        [Inject]
        public void Construct(OccurrencesPresenter presenter) => _presenter = presenter;

        private void Start()
        {
            // The nav bar says already what is wrong when nothing was injected.
            if (_presenter == null)
            {
                _badge.gameObject.SetActive(false);
                return;
            }

            _presenter.LetterChanged += PlayChange;
            _badge.gameObject.SetActive(_presenter.IsLetterWaiting);
        }

        private void OnDestroy()
        {
            _tween?.Kill();
            if (_presenter != null) _presenter.LetterChanged -= PlayChange;
        }

        private void PlayChange()
        {
            _tween?.Kill();
            if (_presenter.IsLetterWaiting)
            {
                _badge.gameObject.SetActive(true);
                _badge.localScale = Vector3.zero;
                _tween = _badge.DOScale(1f, _showDuration).SetEase(Ease.OutBack).SetUpdate(true);
            }
            else
            {
                _tween = _badge.DOScale(0f, _hideDuration).SetEase(Ease.InQuad).SetUpdate(true)
                    .OnComplete(() => _badge.gameObject.SetActive(false));
            }
        }
    }
}
