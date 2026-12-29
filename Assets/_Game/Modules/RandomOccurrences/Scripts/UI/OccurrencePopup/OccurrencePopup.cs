using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;
using KingdomRuler.Systems.Popups;
using KingdomRuler.Systems.ResourceHeader;

namespace KingdomRuler.Modules.RandomOccurrences.UI
{
    /// <summary>
    /// An opened letter (GDD §10): a sheet of paper with its broken seal, who writes, and the story. Under it either what the
    /// letter gave or took, or the options of a decision. As high as what is written on it.
    /// </summary>
    /// <remarks>
    /// The Presenter that opened it calls <see cref="PlayChanges"/> or <see cref="PlayOutcome"/> in the same frame the Ledger
    /// changed: the header must not show the change before it flies.
    /// </remarks>
    public sealed class OccurrencePopup : Popup<OccurrencePopupData, OccurrencePopupChoice>
    {
        /// <summary>How many lines of changes there is room for. <c>OccurrencesContentTests</c> keeps every occurrence within it.</summary>
        public const int ChangeLineCount = 6;

        [Header("The letter")]
        [SerializeField] private RectTransform   _sheet;
        [Tooltip("The portrait with its frame.")]
        [SerializeField] private GameObject      _portraitFrame;
        [SerializeField] private Image           _portrait;
        [SerializeField] private TextMeshProUGUI _senderLabel;
        [Tooltip("Beside the portrait, and in the middle while nobody in particular writes.")]
        [SerializeField] private TextMeshProUGUI _titleLabel;
        [SerializeField] private TextMeshProUGUI _textLabel;

        [Tooltip("The line on the paper above the options or the changes.")]
        [SerializeField] private GameObject _rule;

        [Header("A decision")]
        [SerializeField] private DecisionOptionView[] _options;
        [Tooltip("Says that a tap outside keeps the decision for later.")]
        [SerializeField] private GameObject           _laterHint;

        [Header("What it did")]
        [SerializeField] private ChangeLineView[] _changes;
        [SerializeField] private TextMeshProUGUI  _noteLabel;

        [Tooltip("Not there while a decision waits for its answer.")]
        [SerializeField] private Button _closeButton;

        [Header("From the question to the outcome")]
        [SerializeField] private float _turnDuration = 0.35f;

        private ResourceHeaderView _header;
        private int                _shownChanges;

        [Inject]
        public void Construct(ResourceHeaderView header) => _header = header;

        private void Awake()
        {
            _closeButton.onClick.AddListener(() => Choose(OccurrencePopupChoice.Close));
            for (int i = 0; i < _options.Length; i++)
            {
                int option = i;
                _options[i].Pressed += () => Choose(new OccurrencePopupChoice(option));
            }
        }

        protected override void Render(OccurrencePopupData data)
        {
            bool hasSender = data.Sender != null;
            _senderLabel.gameObject.SetActive(hasSender);
            if (hasSender) _senderLabel.SetText(data.Sender);
            _portraitFrame.SetActive(data.Portrait != null);
            _portrait.sprite = data.Portrait;

            _titleLabel.SetText(data.Title);
            _titleLabel.alignment = hasSender ? TextAlignmentOptions.Left : TextAlignmentOptions.Center;
            _textLabel.SetText(data.Text);

            for (int i = 0; i < _options.Length; i++)
            {
                bool used = i < data.Options.Count;
                _options[i].gameObject.SetActive(used);
                if (used) _options[i].Render(data.Options[i], _header);
            }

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

            bool isQuestion = data.Options.Count > 0;
            _laterHint.SetActive(isQuestion);
            _closeButton.gameObject.SetActive(!isQuestion);
            _rule.SetActive(isQuestion || hasNote || _shownChanges > 0);
        }

        /// <summary>What was gained flies to the header, what was lost drops from it.</summary>
        public void PlayChanges()
        {
            // The lines get their places at the end of the frame, and the flights start from them now.
            LayoutRebuilder.ForceRebuildLayoutImmediate(_sheet);
            for (int i = 0; i < _shownChanges; i++) _changes[i].Play(_header);
        }

        /// <summary>The decision was answered: the sheet turns over, and the other side says what came of it.</summary>
        public void PlayOutcome()
        {
            // After a very fast tap the window may still be opening, and both animations scale the sheet.
            _sheet.DOKill(complete: true);

            Refresh();
            PlayChanges();   // before the sheet is folded, because a folded sheet has all its lines in one place

            _sheet.localScale = new Vector3(1f, 0f, 1f);
            _sheet.DOScaleY(1f, _turnDuration).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
        }
    }
}
