using UnityEngine;
using UnityEngine.UI;

namespace KingdomRuler.Modules.Cities.UI
{
    /// <summary>
    /// A city's picture, presented by its tier: the frame's color, and one to three stars under it. One prefab for the
    /// list and the city window, so a tier looks the same everywhere.
    /// </summary>
    public sealed class CityPortraitView : MonoBehaviour
    {
        [SerializeField] private Image        _illustration;
        [SerializeField] private Image        _frame;
        [Tooltip("The frame's color for a cheap, a medium and an expensive city.")]
        [SerializeField] private Color[]      _frameColors = { Color.gray, Color.white, Color.yellow };
        [Tooltip("As many are shown as the tier's number.")]
        [SerializeField] private GameObject[] _stars;

        public void Render(Sprite illustration, CityTier tier)
        {
            // An Image without a sprite draws a white box, so hide it instead.
            _illustration.sprite  = illustration;
            _illustration.enabled = illustration != null;

            _frame.color = _frameColors[(int)tier - 1];
            for (int i = 0; i < _stars.Length; i++) _stars[i].SetActive(i < (int)tier);
        }
    }
}
