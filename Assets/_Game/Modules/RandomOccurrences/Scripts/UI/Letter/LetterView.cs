using DG.Tweening;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace KingdomRuler.Modules.RandomOccurrences.UI
{
    /// <summary>
    /// The letter on the Kingdom screen, there only while one waits (GDD §10). It drops in when it arrives, and shakes a
    /// little every few seconds so that it is not overlooked. A tap opens it.
    /// </summary>
    /// <remarks>
    /// A view of this module on a screen of Cities: the prefab holds it, and no code there knows of it
    /// (<c>ARCHITECTURE.md</c> §4.6). It has a Canvas of its own, because its shaking would redraw the whole screen.
    /// </remarks>
    [RequireComponent(typeof(Canvas))]
    public sealed class LetterView : MonoBehaviour
    {
        [Tooltip("The picture, anchored to the middle of this object. A child, so that this object stays active and knows " +
                 "whether its screen is shown.")]
        [SerializeField] private RectTransform _letter;
        [SerializeField] private Button        _button;

        [Header("Arriving and leaving")]
        [Tooltip("In canvas units.")]
        [SerializeField] private float _dropHeight     = 160f;
        [SerializeField] private float _arriveDuration = 0.5f;
        [SerializeField] private float _leaveDuration  = 0.2f;

        [Header("While it waits")]
        [Tooltip("Seconds of rest between two shakes.")]
        [SerializeField] private float _restDuration  = 3f;
        [SerializeField] private float _shakeAngle    = 12f;
        [SerializeField] private float _shakeDuration = 0.7f;

        private OccurrencesPresenter _presenter;
        private Sequence             _tween;

        [Inject]
        public void Construct(OccurrencesPresenter presenter) => _presenter = presenter;

        private void Start()
        {
            if (_presenter == null)
            {
                Debug.LogError("[LetterView] No OccurrencesPresenter injected — enter Play mode from the Bootstrap scene, " +
                               "which loads Main and injects its views.", this);
                enabled = false;
                return;
            }

            _button.onClick.AddListener(() => _presenter.OpenLetter().Forget());
            _presenter.LetterChanged += PlayChange;
            _presenter.SetScreenVisible(isActiveAndEnabled);   // OnEnable ran before the injection
            Show();
        }

        private void OnEnable()
        {
            if (_presenter == null) return;
            _presenter.SetScreenVisible(true);
            Show();
        }

        private void OnDisable()
        {
            _tween?.Kill();
            _presenter?.SetScreenVisible(false);
        }

        // The presenter outlives this view, so its event must be released.
        private void OnDestroy()
        {
            if (_presenter != null) _presenter.LetterChanged -= PlayChange;
        }

        /// <summary>As it is now, without an animation: the player has just come to this screen.</summary>
        private void Show()
        {
            _tween?.Kill();
            _letter.gameObject.SetActive(_presenter.IsLetterWaiting);
            Rest();
            if (_presenter.IsLetterWaiting) ShakeNowAndThen();
        }

        private void PlayChange()
        {
            if (!isActiveAndEnabled) return;   // OnEnable shows it

            _tween?.Kill();
            if (_presenter.IsLetterWaiting) PlayArriving();
            else                            PlayLeaving();
        }

        private void PlayArriving()
        {
            Rest();
            _letter.gameObject.SetActive(true);
            _letter.localScale       = Vector3.zero;
            _letter.anchoredPosition = Vector2.up * _dropHeight;

            _tween = DOTween.Sequence()
                .Append(_letter.DOAnchorPosY(0f, _arriveDuration).SetEase(Ease.OutBounce))
                .Join(_letter.DOScale(1f, _arriveDuration * 0.5f).SetEase(Ease.OutQuad))
                .SetUpdate(true)
                .OnComplete(ShakeNowAndThen);
        }

        private void PlayLeaving() =>
            _tween = DOTween.Sequence()
                .Append(_letter.DOScale(0f, _leaveDuration).SetEase(Ease.InQuad))
                .SetUpdate(true)
                .OnComplete(() => _letter.gameObject.SetActive(false));

        private void ShakeNowAndThen() =>
            _tween = DOTween.Sequence()
                .AppendInterval(_restDuration)
                .Append(_letter.DOPunchRotation(Vector3.forward * _shakeAngle, _shakeDuration, 8, 0.6f))
                .SetLoops(-1)
                .SetUpdate(true);

        private void Rest()
        {
            _letter.localScale       = Vector3.one;
            _letter.anchoredPosition = Vector2.zero;
            _letter.localRotation    = Quaternion.identity;
        }
    }
}
