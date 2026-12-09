using System.Collections.Generic;
using CustomUtils.Runtime.Extensions;
using CustomUtils.Runtime.UI.Windows.Windows.Base;
using PrimeTween;

namespace CustomUtils.Runtime.UI.Windows
{
    internal sealed class WindowPose
    {
        internal bool IsReturnReplayingShow => IsCoveredByHide && !_hideAnimation.animation.isReversible;

        internal TweenAnimation ReturningAnimation => IsCoveredByHide ? _hideAnimation.animation : _animation;

        private bool IsCoveredByHide => _hideAnimation && !_isCoveredByPose;

        private readonly TweenAnimation _animation;
        private readonly TweenAnimationComponent _introAnimation;
        private readonly TweenAnimationComponent _hideAnimation;
        private readonly IReadOnlyList<SharedElement> _sharedElements;
        private readonly WindowMode _mode;
        private readonly float _blendHideDuration;
        private readonly bool _isCoveredByPose;
        private readonly float _reverseTimeScale;
        private readonly float _hideTimeScale = 1f;
        private readonly HashSet<string> _heldElementKeys = new();

        private TweenAnimation _showingAnimation;
        private bool _isIntroQueued;

        internal WindowPose(
            TweenAnimation animation,
            TweenAnimationComponent introAnimation,
            TweenAnimationComponent hideAnimation,
            IReadOnlyList<SharedElement> sharedElements,
            WindowMode mode,
            float blendHideDuration,
            bool isCoveredByPose)
        {
            _animation = animation;
            _introAnimation = introAnimation;
            _hideAnimation = hideAnimation;
            _sharedElements = sharedElements;
            _mode = mode;
            _blendHideDuration = blendHideDuration;
            _isCoveredByPose = isCoveredByPose;
            _reverseTimeScale = CalculateReverseTimeScale(animation);
            _showingAnimation = animation;

            if (hideAnimation)
                _hideTimeScale = CalculateReverseTimeScale(hideAnimation.animation);
        }

        internal TweenAnimation GetPlayingAnimation(bool isVisible, bool isCovering)
        {
            if (isVisible)
                return _showingAnimation;

            return IsHidePlayed(isCovering) ? _hideAnimation.animation : _animation;
        }

        internal void HoldSharedElements(IEnumerable<string> keys)
        {
            _heldElementKeys.Clear();
            _heldElementKeys.UnionWith(keys);
        }

        internal void QueueIntro()
        {
            _isIntroQueued = true;
        }

        internal void Play(bool isVisible, bool isCovering)
        {
            if (isVisible)
            {
                Show();
                return;
            }

            Hide(isCovering);
        }

        internal void Return()
        {
            ReturnSharedElements();

            if (IsCoveredByHide)
            {
                _hideAnimation.animation.state = false;
                return;
            }

            _animation.PlayToState(true, _reverseTimeScale);
        }

        internal void SetInstantly(bool isVisible)
        {
            if (_hideAnimation)
                _hideAnimation.animation.Reset();

            if (_introAnimation && isVisible)
                _introAnimation.animation.SetStateInstantly(true);

            _animation.SetStateInstantly(isVisible);

            foreach (var element in _sharedElements)
                element.Animation.animation.SetStateInstantly(isVisible);

            _heldElementKeys.Clear();
        }

        internal void SpeedUp(float timeScale, bool isVisible)
        {
            var poseTimeScale = isVisible ? timeScale : timeScale * _reverseTimeScale;
            _animation.SetTimeScaleKeepingDirection(poseTimeScale);

            if (_introAnimation)
                _introAnimation.animation.SetTimeScaleKeepingDirection(timeScale);

            foreach (var element in _sharedElements)
            {
                var elementAnimation = element.Animation.animation;
                var elementReverseTimeScale = CalculateReverseTimeScale(elementAnimation);
                var elementTimeScale = isVisible ? timeScale : timeScale * elementReverseTimeScale;
                elementAnimation.SetTimeScaleKeepingDirection(elementTimeScale);
            }

            if (!_hideAnimation)
                return;

            var hideTimeScale = timeScale * _hideTimeScale;
            _hideAnimation.animation.SetTimeScaleKeepingDirection(hideTimeScale);
        }

        private void Show()
        {
            if (_hideAnimation)
            {
                _hideAnimation.animation.Reset();
                _animation.SetStateInstantly(false);
            }

            PlaySharedElements(true);

            if (_isIntroQueued && _introAnimation)
            {
                PlayIntro();
                return;
            }

            if (_introAnimation)
                _introAnimation.animation.SetStateInstantly(true);

            _showingAnimation = _animation;
            _animation.PlayToState(true, 1f);
        }

        private void PlayIntro()
        {
            _isIntroQueued = false;
            _animation.SetStateInstantly(true);

            var introAnimation = _introAnimation.animation;
            introAnimation.SetStateInstantly(false);
            introAnimation.PlayToState(true, 1f);
            _showingAnimation = introAnimation;
        }

        private void Hide(bool isCovering)
        {
            if (_introAnimation && _introAnimation.animation.isAlive)
                _introAnimation.animation.SetStateInstantly(true);

            if (IsHidePlayed(isCovering))
            {
                PlayHide();
                return;
            }

            _animation.PlayToState(false, _reverseTimeScale);
            PlaySharedElements(false);
        }

        private bool IsHidePlayed(bool isCovering)
            => _hideAnimation && (!isCovering || !_isCoveredByPose);

        private void PlayHide()
        {
            if (_animation.isAlive)
                _animation.Stop();

            HideSharedElementsUnderHidePose();
            StartHideAnimation();
        }

        private void HideSharedElementsUnderHidePose()
        {
            foreach (var element in _sharedElements)
            {
                var elementAnimation = element.Animation.animation;
                if (_heldElementKeys.Contains(element.Key))
                {
                    elementAnimation.SetStateInstantly(false);
                    continue;
                }

                if (element.IsCarriedByHidePose)
                    continue;

                var timeScale = CalculateReverseTimeScale(elementAnimation);
                elementAnimation.PlayToState(false, timeScale);
            }

            _heldElementKeys.Clear();
        }

        private void PlaySharedElements(bool isVisible)
        {
            foreach (var element in _sharedElements)
            {
                var elementAnimation = element.Animation.animation;
                if (_heldElementKeys.Contains(element.Key))
                {
                    if (isVisible)
                        elementAnimation.SetStateInstantly(true);

                    continue;
                }

                if (_hideAnimation && isVisible)
                    elementAnimation.SetStateInstantly(false);

                var timeScale = isVisible ? 1f : CalculateReverseTimeScale(elementAnimation);
                elementAnimation.PlayToState(isVisible, timeScale);
            }

            _heldElementKeys.Clear();
        }

        private void ReturnSharedElements()
        {
            foreach (var element in _sharedElements)
            {
                var elementAnimation = element.Animation.animation;
                if (_heldElementKeys.Contains(element.Key))
                {
                    elementAnimation.SetStateInstantly(true);
                    continue;
                }

                var timeScale = CalculateReverseTimeScale(elementAnimation);
                elementAnimation.PlayToState(true, timeScale);
            }

            _heldElementKeys.Clear();
        }

        private void StartHideAnimation()
        {
            var hideAnimation = _hideAnimation.animation;
            hideAnimation.Reset();
            hideAnimation.timeScale = _hideTimeScale;
            hideAnimation.state = true;
        }

        private float CalculateReverseTimeScale(TweenAnimation animation)
        {
            if (_mode != WindowMode.Blend)
                return 1f;

            var duration = animation.CalculateDuration();
            return duration > 0f ? duration / _blendHideDuration : 1f;
        }
    }
}
