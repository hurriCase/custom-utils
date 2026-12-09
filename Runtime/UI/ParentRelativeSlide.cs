#if PRIMETWEEN_PRO_INSTALLED
using JetBrains.Annotations;
using PrimeTween;
using UnityEngine;

namespace CustomUtils.Runtime.UI
{
    /// <inheritdoc />
    /// <summary>
    /// Slides this element into its authored position from an offset measured in fractions of its parent's size,
    /// the way an anchor animation does, but by moving its position: the element keeps its size during the slide,
    /// so nothing inside it is rebuilt. Writes the start of the anchored position animations that target this element
    /// as their end plus the offset, and rewrites it when the parent's size changes. The animation comes from a
    /// <see cref="TweenAnimationComponent"/> or an <see cref="ISlideAnimationSource"/>. Runs before the animations,
    /// so one that plays on enable starts from it.
    /// </summary>
    [PublicAPI]
    [RequireComponent(typeof(RectTransform))]
    [DefaultExecutionOrder(BeforeAnimationsExecutionOrder)]
    public sealed class ParentRelativeSlide : MonoBehaviour
    {
        [SerializeField] private Component _animation;
        [SerializeField] private Vector2 _startOffset;

        private const int BeforeAnimationsExecutionOrder = -1;

        private RectTransform _rectTransform;
        private RectTransform _parent;
        private TweenAnimation _slideAnimation;
        private Vector2 _appliedParentSize;

        private void Awake()
        {
            _rectTransform = (RectTransform)transform;
            _parent = (RectTransform)_rectTransform.parent;
            _slideAnimation = _animation is TweenAnimationComponent animationComponent
                ? animationComponent.animation
                : ((ISlideAnimationSource)_animation).SlideAnimation;
            ApplyParentSize();
        }

        private void OnRectTransformDimensionsChange()
        {
            if (_parent)
                ApplyParentSize();
        }

        private void ApplyParentSize()
        {
            var parentSize = _parent.rect.size;
            if (parentSize == _appliedParentSize)
                return;

            _appliedParentSize = parentSize;

            var offset = Vector2.Scale(_startOffset, parentSize);
            var animations = _slideAnimation.animations;
            for (var i = 0; i < animations.Count; i++)
            {
                var data = animations[i];
                if (data.tweenType != TweenAnimation.TweenType.UIAnchoredPosition || data.targets[0] != _rectTransform)
                    continue;

                var startPosition = data.endValue.vector2 + offset;
                data.startValue.vector2 = startPosition;
                animations[i] = data;
            }
        }
    }
}
#endif
