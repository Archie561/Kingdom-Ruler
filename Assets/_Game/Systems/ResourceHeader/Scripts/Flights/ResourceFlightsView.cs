using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace KingdomRuler.Systems.ResourceHeader
{
    /// <summary>
    /// The layer above everything on which received resources fly to their counter and lost ones drop from it
    /// (GDD §13).
    /// </summary>
    /// <remarks>
    /// It lives in the header, not on the screen the resources come from. A tab switch or a closing popup
    /// therefore cannot cut a flight off and leave its amount held back.
    /// </remarks>
    [RequireComponent(typeof(Canvas))]
    public sealed class ResourceFlightsView : MonoBehaviour
    {
        [Tooltip("An inactive child; every flying icon is a copy of it.")]
        [SerializeField] private Image _iconTemplate;
        [Tooltip("An inactive child; every dropping loss is a copy of it.")]
        [SerializeField] private LossDropView _lossTemplate;

        [Header("Leaving the source")]
        [Tooltip("How far the icons spread out first, in canvas units.")]
        [SerializeField] private float _spread         = 70f;
        [SerializeField] private float _spreadDuration = 0.2f;

        [Header("Flying")]
        [SerializeField] private float _flyDuration = 0.45f;
        [Tooltip("Seconds between two icons.")]
        [SerializeField] private float _stagger     = 0.06f;

        private readonly Stack<Image>        _idleIcons  = new();
        private readonly Stack<LossDropView> _idleLosses = new();

        /// <summary>Drop a lost amount from a world position.</summary>
        public void Drop(Sprite sprite, string text, Vector3 from)
        {
            var loss = _idleLosses.Count > 0 ? _idleLosses.Pop() : Instantiate(_lossTemplate, transform);
            loss.Play(sprite, text, transform.InverseTransformPoint(from), finished: () => _idleLosses.Push(loss));
        }

        /// <summary>Fly <paramref name="count"/> icons between two world positions.</summary>
        /// <param name="landed">Called once per icon, as it arrives.</param>
        public void Play(Sprite sprite, int count, Vector3 from, Vector3 to, Action landed)
        {
            // In the layer's own units, so that the spread looks the same at every resolution.
            Vector3 start = transform.InverseTransformPoint(from);
            Vector3 end   = transform.InverseTransformPoint(to);

            for (int i = 0; i < count; i++)
            {
                var icon = _idleIcons.Count > 0 ? _idleIcons.Pop() : Instantiate(_iconTemplate, transform);
                var rect = icon.rectTransform;

                icon.sprite        = sprite;
                rect.localPosition = start;
                rect.localScale    = Vector3.zero;
                icon.gameObject.SetActive(true);

                Vector3 spreadTo = start + (Vector3)(UnityEngine.Random.insideUnitCircle * _spread);
                DOTween.Sequence()
                    .Append(rect.DOLocalMove(spreadTo, _spreadDuration).SetEase(Ease.OutQuad))
                    .Join(rect.DOScale(1f, _spreadDuration).SetEase(Ease.OutBack))
                    .AppendInterval(i * _stagger)
                    // Two eases, so the path bends instead of being a straight line.
                    .Append(rect.DOLocalMoveX(end.x, _flyDuration).SetEase(Ease.InOutQuad))
                    .Join(rect.DOLocalMoveY(end.y, _flyDuration).SetEase(Ease.InQuad))
                    .SetUpdate(true)
                    .SetLink(gameObject)
                    .OnComplete(() =>
                    {
                        icon.gameObject.SetActive(false);
                        _idleIcons.Push(icon);
                        landed();
                    });
            }
        }
    }
}
