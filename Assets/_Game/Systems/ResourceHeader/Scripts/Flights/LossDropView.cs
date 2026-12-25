using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KingdomRuler.Systems.ResourceHeader
{
    /// <summary>A lost resource: its icon with the red amount ("−12") pops up on its counter, falls and fades.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class LossDropView : MonoBehaviour
    {
        [SerializeField] private CanvasGroup     _group;
        [SerializeField] private Image           _icon;
        [SerializeField] private TextMeshProUGUI _label;

        [Header("Animation")]
        [Tooltip("Scale it pops in from.")]
        [SerializeField] private float _hiddenScale  = 0.6f;
        [SerializeField] private float _showDuration = 0.15f;
        [Tooltip("Seconds it stays at the counter, long enough to read the number.")]
        [SerializeField] private float _holdDuration = 0.35f;
        [SerializeField] private float _fallDuration = 0.6f;
        [Tooltip("In canvas units.")]
        [SerializeField] private float _fallDistance = 160f;

        /// <param name="from">In the parent's local space.</param>
        /// <param name="finished">Called once it has faded.</param>
        public void Play(Sprite sprite, string text, Vector3 from, Action finished)
        {
            _icon.sprite = sprite;
            _label.SetText(text);
            _group.alpha            = 1f;
            transform.localPosition = from;
            transform.localScale    = Vector3.one * _hiddenScale;
            gameObject.SetActive(true);

            DOTween.Sequence()
                .Append(transform.DOScale(1f, _showDuration).SetEase(Ease.OutBack))
                .AppendInterval(_holdDuration)
                .Append(transform.DOLocalMoveY(from.y - _fallDistance, _fallDuration).SetEase(Ease.InQuad))
                .Join(_group.DOFade(0f, _fallDuration).SetEase(Ease.InQuad))
                .SetUpdate(true)
                .SetLink(gameObject)
                .OnComplete(() =>
                {
                    gameObject.SetActive(false);
                    finished();
                });
        }
    }
}
