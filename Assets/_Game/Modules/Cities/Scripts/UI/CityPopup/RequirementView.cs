using TMPro;
using UnityEngine;

namespace KingdomRuler.Modules.Cities.UI
{
    /// <summary>One line of the city window's cost: what is asked for, and either a check mark or what is missing.</summary>
    public sealed class RequirementView : MonoBehaviour
    {
        [SerializeField] private CostLineView    _line;
        [SerializeField] private GameObject      _metMark;
        [SerializeField] private TextMeshProUGUI _missingLabel;

        public void Render(RequirementViewData data)
        {
            _line.Render(data.Line);
            _metMark.SetActive(data.IsMet);
            _missingLabel.gameObject.SetActive(!data.IsMet);
            if (!data.IsMet) _missingLabel.SetText(data.MissingText);
        }
    }
}
