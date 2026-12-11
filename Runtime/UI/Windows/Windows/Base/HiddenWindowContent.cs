using System.Collections.Generic;
using PrimeTween;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ZLinq;
#if UNITY_6000_6_OR_NEWER
using UnitySafeArea = UnityEngine.UI.SafeArea;
#endif

namespace CustomUtils.Runtime.UI.Windows.Windows.Base
{
    internal sealed class HiddenWindowContent
    {
        private const int InfiniteCycles = -1;

        private readonly List<TMP_Text> _scaleTrackingPausedTexts = new();
        private readonly List<TweenAnimationComponent> _pausedLoopAnimations = new();
        private readonly List<Behaviour> _pausedFrameUpdaters = new();
        private readonly List<ScrollRect> _pausedScrollRects = new();
        private readonly Component _root;
        private readonly RectMask2D[] _rectMasks;

        internal HiddenWindowContent(Component root)
        {
            _root = root;
            var rectMasks = root.GetComponentsInChildren<RectMask2D>(true);
            _rectMasks = rectMasks.Where(static rectMask => rectMask.enabled).ToArray();
        }

        internal void Pause()
        {
            SetRectMasksEnabled(false);
            PauseTextScaleTracking();
            PauseLoopAnimations();
            PauseFrameUpdaters();
            PauseScrolling();
        }

        internal void Resume()
        {
            SetRectMasksEnabled(true);
            ResumeTextScaleTracking();
            ResumeLoopAnimations();
            ResumeFrameUpdaters();
            ResumeScrolling();
        }

        // ScrollRect measures its content through world matrices, which collapse while the window animates through
        // scale zero, and then clamps the content to a wrong offset that it keeps afterwards
        internal void PauseScrolling()
        {
            if (_pausedScrollRects.Count > 0)
                return;

            _root.GetComponentsInChildren(_pausedScrollRects);
            _pausedScrollRects.RemoveAll(static scrollRect => !scrollRect.enabled);

            foreach (var scrollRect in _pausedScrollRects)
                scrollRect.enabled = false;
        }

        internal void ResumeScrolling()
        {
            foreach (var scrollRect in _pausedScrollRects)
            {
                if (scrollRect)
                    scrollRect.enabled = true;
            }

            _pausedScrollRects.Clear();
        }

        private void SetRectMasksEnabled(bool isEnabled)
        {
            foreach (var rectMask in _rectMasks)
                rectMask.enabled = isEnabled;
        }

        private void PauseFrameUpdaters()
        {
            if (_pausedFrameUpdaters.Count > 0)
                return;

#if UNITY_6000_6_OR_NEWER
            PauseFrameUpdaters<UnitySafeArea>();
#endif
        }

        private void PauseFrameUpdaters<TBehaviour>() where TBehaviour : Behaviour
        {
            var behaviours = _root.GetComponentsInChildren<TBehaviour>();
            foreach (var behaviour in behaviours)
            {
                if (!behaviour.enabled)
                    continue;

                behaviour.enabled = false;
                _pausedFrameUpdaters.Add(behaviour);
            }
        }

        private void ResumeFrameUpdaters()
        {
            foreach (var behaviour in _pausedFrameUpdaters)
            {
                if (behaviour)
                    behaviour.enabled = true;
            }

            _pausedFrameUpdaters.Clear();
        }

        private void PauseLoopAnimations()
        {
            if (_pausedLoopAnimations.Count > 0)
                return;

            _root.GetComponentsInChildren(true, _pausedLoopAnimations);
            _pausedLoopAnimations.RemoveAll(static component =>
                component.animation is not { isAlive: true, isPaused: false, cyclesTotal: InfiniteCycles });

            foreach (var component in _pausedLoopAnimations)
                component.animation.isPaused = true;
        }

        private void ResumeLoopAnimations()
        {
            foreach (var component in _pausedLoopAnimations)
            {
                if (component)
                    component.animation.isPaused = false;
            }

            _pausedLoopAnimations.Clear();
        }

        private void PauseTextScaleTracking()
        {
            if (_scaleTrackingPausedTexts.Count > 0)
                return;

            _root.GetComponentsInChildren(false, _scaleTrackingPausedTexts);
            _scaleTrackingPausedTexts.RemoveAll(static text => text.isTextObjectScaleStatic);

            foreach (var text in _scaleTrackingPausedTexts)
                text.isTextObjectScaleStatic = true;
        }

        private void ResumeTextScaleTracking()
        {
            foreach (var text in _scaleTrackingPausedTexts)
            {
                if (text)
                    text.isTextObjectScaleStatic = false;
            }

            _scaleTrackingPausedTexts.Clear();
        }
    }
}
