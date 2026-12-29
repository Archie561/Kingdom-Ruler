using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;
using KingdomRuler.Systems.Popups;
using KingdomRuler.Systems.ResourceHeader;

namespace KingdomRuler.Modules.RandomOccurrences.UI
{
    /// <summary>
    /// An opened letter (GDD §10): a sheet of paper with its broken seal, the story, and what it gave or took. As high as
    /// what is written on it.
    /// </summary>
    /// <remarks>
    /// The Presenter that opened it calls <see cref="PlayChanges"/> right after showing it: what the letter did has already
    /// happened, and the header must not show it before it flies.
    /// </remarks>
    public sealed class OccurrencePopup : Popup<OccurrencePopupData, OccurrencePopupChoice>
    {
        /// <summary>How many lines of changes there is room for. <c>OccurrencesContentTests</c> keeps every occurrence within it.</summary>
        public const int ChangeLineCount = 6;

        [Header("The letter")]
        [SerializeField] private RectTransform   _layout;
        [SerializeField] private TextMeshProUGUI _titleLabel;
        [SerializeField] private TextMeshProUGUI _textLabel;

        [Header("What it did")]
        [Tooltip("The line on the paper above the changes.")]
        [SerializeField] private GameObject       _rule;
        [SerializeField] private ChangeLineView[] _changes;
        [SerializeField] private TextMeshProUGUI  _noteLabel;

        [SerializeField] private Button _closeButton;

        private ResourceHeaderView _header;
        private int                _shownChanges;

        [Inject]
        public void Construct(ResourceHeaderView header) => _header = header;

        private void Awake() => _closeButton.onClick.AddListener(() => Choose(OccurrencePopupChoice.Close));

        protected override void Render(OccurrencePopupData data)
        {
            _titleLabel.SetText(data.Title);
            _textLabel.SetText(data.Text);

            _shownChanges = Mathf.Min(data.Changes.Count, _changes.Length);
            for (int i = 0; i < _changes.Length; i++)
            {
                bool used = i < _shownChanges;
                _changes[i].gameObject.SetActive(used);
                if (used) _changes[i].Render(data.Changes[i], _header);
            }

            bool hasNote = data.Note != null;
            _noteLabel.gameObject.SetActive(hasNote);
            if (hasNote) _noteLabel.SetText(data.Note);
            _rule.SetActive(hasNote || _shownChanges > 0);
        }

        /// <summary>What was gained flies to the header, what was lost drops from it.</summary>
        public void PlayChanges()
        {
            // The lines get their places at the end of the frame, and the flights start from them now.
            LayoutRebuilder.ForceRebuildLayoutImmediate(_layout);
            for (int i = 0; i < _shownChanges; i++) _changes[i].Play(_header);
        }
    }
}
