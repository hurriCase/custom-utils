#if PRIMETWEEN_PRO_INSTALLED
using UnityEngine;
using UnityEngine.UI;

namespace CustomUtils.Runtime.UI.SequentialShow
{
    internal readonly struct SequentialShowCandidate
    {
        internal Transform Transform { get; }
        internal ScrollRect ScrollRect { get; }

        private readonly TweenSequentialShowItem _item;
        private readonly SequentialShowAnimation _nestedAnimation;

        internal SequentialShowCandidate(
            Transform transform,
            TweenSequentialShowItem item,
            SequentialShowAnimation nestedAnimation,
            ScrollRect scrollRect)
        {
            Transform = transform;
            ScrollRect = scrollRect;
            _item = item;
            _nestedAnimation = nestedAnimation;
        }

        internal SequentialShowItem ToItem(Vector2 position, bool isInViewport)
            => new(_item, _nestedAnimation, position, isInViewport, 0);
    }
}
#endif
