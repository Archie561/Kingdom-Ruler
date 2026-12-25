using UnityEngine;

namespace KingdomRuler.Systems.ResourceHeader
{
    /// <summary>
    /// A counter that received resources fly to and lost ones drop from: a header item, or a more detailed one
    /// on a screen, such as a warehouse tile or a characteristic's dial.
    /// </summary>
    public interface IResourceCounter
    {
        /// <summary>Where icons arrive and drop from, in world space.</summary>
        Vector3 IconPosition { get; }

        /// <summary>One icon arrived.</summary>
        void PlayLanding();

        /// <summary>Show what was received ("+13") for a moment.</summary>
        void ShowGain(string text);
    }
}
