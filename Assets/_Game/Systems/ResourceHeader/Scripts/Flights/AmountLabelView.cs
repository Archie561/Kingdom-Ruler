using DG.Tweening;
using TMPro;
using UnityEngine;

namespace KingdomRuler.Systems.ResourceHeader
{
    /// <summary>
    /// The amount a counter just gained ("+13"), appearing next to it for a moment. Sits on the counter
    /// itself; its object is inactive while nothing is shown.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class AmountLabelView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup     _group;
        [SerializeField] private TextMeshProUGUI _label;

        [Header("Animation")]
        [Tooltip("Scale it pops in from.")]
        [SerializeField] private float _hiddenScale  = 0.6f;
        [SerializeField] private float _showDuration = 0.18f;
        [SerializeField] private float _holdDuration = 0.8f;
        [SerializeField] private float _hideDuration = 0.3f;

        private Tween _tween;

        // Its screen may be switched off half-way; the label must not be there when it comes back.
        private void OnDisable()
        {
            _tween?.Kill();
            _group.alpha = 0f;
        }

        public void Show(string text)
        {
            _tween?.Kill();
            gameObject.SetActive(true);

            _label.SetText(text);
            _group.alpha         = 0f;
            transform.localScale = Vector3.one * _hiddenScale;

            _tween = DOTween.Sequence()
                .Append(_group.DOFade(1f, _showDuration))
                .Join(transform.DOScale(1f, _showDuration).SetEase(Ease.OutBack))
                .AppendInterval(_holdDuration)
                .Append(_group.DOFade(0f, _hideDuration))
                .SetUpdate(true)
                .OnComplete(() => gameObject.SetActive(false));
        }
    }
}
