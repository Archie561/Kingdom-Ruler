using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace KingdomRuler.Tests.EditMode.Shared.UI
{
    /// <summary>
    /// One layout fits every device (<c>ARCHITECTURE.md</c> §4.8): every canvas in the game is scaled in the same way, so
    /// that it is never smaller than the 1080 × 1920 the screens are designed for.
    /// </summary>
    /// <remarks>
    /// Checked on the real prefabs and scenes. A canvas with another setting looks right on every phone and loses its
    /// top and bottom on a tablet or an open foldable, which nobody notices while working on a phone shape.
    /// </remarks>
    public sealed class ScreenShapeTests
    {
        private const string GameFolder = "Assets/_Game";

        /// <summary>
        /// Pieces of a screen that take taps on a sub-canvas of their own. Named one by one, because nothing on such a prefab
        /// tells it from a screen whose scaler was forgotten.
        /// </summary>
        private static readonly string[] PiecesThatTakeTaps = { "WaitingLetter" };

        [Test]
        public void EveryCanvasInAPrefab_FitsEveryScreenShape()
        {
            var problems = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:Prefab", new[] { GameFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Check(AssetDatabase.LoadAssetAtPath<GameObject>(path), path, problems);
            }

            CollectionAssert.IsEmpty(problems, string.Join("\n", problems));
        }

        /// <summary>The popups' canvas is built in the Bootstrap scene, and a scene can override a prefab's setting.</summary>
        [Test]
        public void EveryCanvasInAScene_FitsEveryScreenShape()
        {
            var problems = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:Scene", new[] { GameFolder }))
            {
                string path  = AssetDatabase.GUIDToAssetPath(guid);
                var    scene = EditorSceneManager.OpenPreviewScene(path);
                try
                {
                    foreach (var root in scene.GetRootGameObjects()) Check(root, path, problems);
                }
                finally
                {
                    EditorSceneManager.ClosePreviewScene(scene);
                }
            }

            CollectionAssert.IsEmpty(problems, string.Join("\n", problems));
        }

        private static void Check(GameObject root, string where, List<string> problems)
        {
            foreach (var canvas in root.GetComponentsInChildren<Canvas>(true).Where(IsOutermost))
            {
                // A piece that is always placed on a screen's canvas has a sub-canvas of its own and needs no scaler.
                bool isAPiece = canvas.GetComponent<CanvasScaler>() == null
                                && (canvas.GetComponent<GraphicRaycaster>() == null || PiecesThatTakeTaps.Contains(canvas.name));
                if (isAPiece) continue;

                var scaler = canvas.GetComponent<CanvasScaler>();
                if (scaler == null
                    || scaler.uiScaleMode         != CanvasScaler.ScaleMode.ScaleWithScreenSize
                    || scaler.referenceResolution != new Vector2(1080, 1920)
                    || scaler.screenMatchMode     != CanvasScaler.ScreenMatchMode.Expand)
                    problems.Add($"{where}: the canvas '{canvas.name}' needs a CanvasScaler with Scale With Screen Size, " +
                                 "1080 × 1920 and Expand.");
            }
        }

        private static bool IsOutermost(Canvas canvas) =>
            canvas.transform.parent == null || canvas.transform.parent.GetComponentInParent<Canvas>(true) == null;
    }
}
