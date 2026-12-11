using JetBrains.Annotations;
using UnityEngine;

namespace CustomUtils.Runtime.Extensions
{
    /// <summary>
    /// Provides extension methods for <see cref="Rect"/>.
    /// </summary>
    [PublicAPI]
    public static class RectExtensions
    {
        /// <summary>
        /// Returns the largest rect with the given aspect ratio that fits inside the rect, centered in it.
        /// </summary>
        /// <param name="rect">The rect to fit into.</param>
        /// <param name="aspect">The width divided by the height of the fitted rect.</param>
        /// <returns>The fitted rect.</returns>
        public static Rect FitAspect(this Rect rect, float aspect)
        {
            var rectAspect = rect.width / rect.height;
            var size = aspect > rectAspect
                ? new Vector2(rect.width, rect.width / aspect)
                : new Vector2(rect.height * aspect, rect.height);
            var position = rect.center - size * 0.5f;
            return new Rect(position, size);
        }
    }
}
