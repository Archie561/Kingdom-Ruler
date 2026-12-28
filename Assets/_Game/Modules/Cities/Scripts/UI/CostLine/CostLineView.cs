using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KingdomRuler.Modules.Cities.UI
{
    /// <summary>One line of what a city asks for: an icon and its text.</summary>
    public sealed class CostLineView : MonoBehaviour
    {
        [Tooltip("In a layout group with the text, which takes its place while there is no icon.")]
        [SerializeField] private Image           _icon;
        [SerializeField] private TextMeshProUGUI _label;

        public void Render(CostLineViewData data)
        {
            _icon.sprite = data.Icon;
            _icon.gameObject.SetActive(data.Icon != null);
            _label.SetText(data.Text);
        }
    }
}
