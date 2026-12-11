#if PRIMETWEEN_INSTALLED
using System.Threading;
using Cysharp.Threading.Tasks;
using JetBrains.Annotations;
using PrimeTween;

namespace CustomUtils.Runtime.Extensions
{
    /// <summary>
    /// Provides extension methods for <see cref="Tween"/>.
    /// </summary>
    [PublicAPI]
    public static class TweenExtensions
    {
        /// <summary>
        /// Converts the tween into a <see cref="UniTask"/> that completes with the tween
        /// and stops waiting when the token is cancelled.
        /// </summary>
        /// <param name="tween">The tween to await.</param>
        /// <param name="token">The token that cancels the wait.</param>
        /// <returns>A task that completes when the tween finishes.</returns>
        public static UniTask ToUniTask(this Tween tween, CancellationToken token) =>
            tween.ToYieldInstruction().ToUniTask(cancellationToken: token);
    }
}
#endif
