using UnityEngine;
using UnityEngine.UI;

namespace KingdomRuler.Shared.UI
{
    /// <summary>
    /// Makes the columns of a <see cref="GridLayoutGroup"/> share its whole width. The group itself only knows cells of
    /// a fixed size, so on a tablet, where the canvas is wider, the grid would stay a narrow block in the middle.
    /// </summary>
    /// <remarks>Only the width follows. The height of a cell stays as authored on the group.</remarks>
    [RequireComponent(typeof(GridLayoutGroup))]
    [DisallowMultipleComponent]
    [ExecuteAlways]
    public sealed class GridColumnFitter : MonoBehaviour
    {
        [Min(1)]
        [SerializeField] private int _columns = 1;

        private GridLayoutGroup _grid;

        private void OnEnable() => Fit();
        private void OnRectTransformDimensionsChange() => Fit();

        private void Fit()
        {
            if (_grid == null) _grid = GetComponent<GridLayoutGroup>();

            float free = ((RectTransform)transform).rect.width - _grid.padding.horizontal - _grid.spacing.x * (_columns - 1);
            if (free <= 0f) return;   // not laid out yet

            _grid.cellSize = new Vector2(free / _columns, _grid.cellSize.y);
        }
    }
}
