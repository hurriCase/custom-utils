#if PRIMETWEEN_PRO_INSTALLED
using JetBrains.Annotations;
using PrimeTween;

namespace CustomUtils.Runtime.UI
{
    /// <summary>
    /// A component that keeps the animation sliding its children in its own serialized field, so a
    /// <see cref="ParentRelativeSlide"/> can reference the component instead of a <see cref="TweenAnimationComponent"/>.
    /// </summary>
    [PublicAPI]
    public interface ISlideAnimationSource
    {
        /// <summary>
        /// The animation whose anchored position tweens a <see cref="ParentRelativeSlide"/> rewrites.
        /// </summary>
        TweenAnimation SlideAnimation { get; }
    }
}
#endif
