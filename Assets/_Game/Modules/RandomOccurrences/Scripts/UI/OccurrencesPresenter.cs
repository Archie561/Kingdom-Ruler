using System;
using KingdomRuler.Systems.Audio;

namespace KingdomRuler.Modules.RandomOccurrences.UI
{
    /// <summary>
    /// Mediates between <see cref="OccurrencesManager"/> and what the player sees of it: the waiting letter on the Kingdom
    /// screen and the badge on its tab. Owns the sounds. Plain C#, no Unity UI types.
    /// </summary>
    public sealed class OccurrencesPresenter : IDisposable
    {
        private static class Sfx
        {
            public const string LetterArrived = "sfx_occurrences_letter_arrived";
        }

        private readonly OccurrencesManager _manager;
        private readonly IAudioService      _audio;

        private bool _isScreenVisible;

        /// <summary><see cref="IsLetterWaiting"/> changed while the game runs: show it, with an animation.</summary>
        public event Action LetterChanged;

        public OccurrencesPresenter(OccurrencesManager manager, IAudioService audio)
        {
            _manager = manager ?? throw new ArgumentNullException(nameof(manager));
            _audio   = audio   ?? throw new ArgumentNullException(nameof(audio));

            _manager.WaitingChanged += HandleWaitingChanged;
        }

        public void Dispose() => _manager.WaitingChanged -= HandleWaitingChanged;

        public bool IsLetterWaiting => _manager.IsWaiting;

        /// <summary>
        /// Whether the player is on the Kingdom screen. Only the sound depends on it: elsewhere a letter arrives silently,
        /// like a law card on a hidden screen (GDD §13), and the badge tells of it.
        /// </summary>
        public void SetScreenVisible(bool visible) => _isScreenVisible = visible;

        private void HandleWaitingChanged()
        {
            if (IsLetterWaiting && _isScreenVisible) _audio.PlaySfx(Sfx.LetterArrived);
            LetterChanged?.Invoke();
        }
    }
}
