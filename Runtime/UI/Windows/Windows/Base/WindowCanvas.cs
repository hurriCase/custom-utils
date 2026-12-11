using UnityEngine;

namespace CustomUtils.Runtime.UI.Windows.Windows.Base
{
    internal sealed class WindowCanvas
    {
        private readonly Canvas _canvas;
        private readonly HiddenWindowContent _hiddenContent;

        private bool _isDrawnBehind;
        private bool _ownOverrideSorting;
        private int _ownSortingOrder;
        private int _ownSortingLayerId;

        internal WindowCanvas(Canvas canvas)
        {
            _canvas = canvas;
            _hiddenContent = new HiddenWindowContent(canvas);
        }

        internal void SetVisible(bool isVisible)
        {
            // A disabled canvas counts as a root canvas and Unity ignores overrideSorting changes on it,
            // so the own sorting is restored while the canvas is still enabled
            if (!isVisible)
                RestoreOwnSorting();

            _canvas.enabled = isVisible;

            if (isVisible)
            {
                _hiddenContent.Resume();
                return;
            }

            _hiddenContent.Pause();
        }

        internal void PauseScrolling()
        {
            _hiddenContent.PauseScrolling();
        }

        internal void ResumeScrolling()
        {
            _hiddenContent.ResumeScrolling();
        }

        internal void DrawBehind(WindowCanvas windowCanvas)
        {
            if (!_isDrawnBehind)
            {
                _ownOverrideSorting = _canvas.overrideSorting;
                _ownSortingOrder = _canvas.sortingOrder;
                _ownSortingLayerId = _canvas.sortingLayerID;
            }

            _isDrawnBehind = true;

            var rootCanvas = windowCanvas._canvas.rootCanvas;
            var behindSortingOrder = rootCanvas.sortingOrder - 1;
            _canvas.overrideSorting = true;
            _canvas.sortingLayerID = rootCanvas.sortingLayerID;
            _canvas.sortingOrder = behindSortingOrder;
        }

        internal void RestoreOwnSorting()
        {
            if (!_isDrawnBehind)
                return;

            _isDrawnBehind = false;
            _canvas.sortingLayerID = _ownSortingLayerId;
            _canvas.sortingOrder = _ownSortingOrder;

            // Unity turns overrideSorting on whenever sortingOrder is assigned, so the flag is restored last
            _canvas.overrideSorting = _ownOverrideSorting;
        }
    }
}
