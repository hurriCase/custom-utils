using System;
using System.ComponentModel;
using System.Threading;
using CustomUtils.Runtime.Attributes;
using CustomUtils.Runtime.Extensions;
using CustomUtils.Runtime.Extensions.Observables;
using Cysharp.Threading.Tasks;
using JetBrains.Annotations;
using R3;
using UnityEngine;
using UnityEngine.UI;
using ZLinq;

namespace CustomUtils.Runtime.UI.Windows.Windows.Base
{
    /// <summary>
    /// Base for every window a <see cref="WindowsController"/> opens: a canvas whose show and hide its
    /// <see cref="VisibilityHandler"/> plays.
    /// </summary>
    [PublicAPI]
    [Serializable]
    [RequireComponent(typeof(CanvasGroup), typeof(Canvas), typeof(GraphicRaycaster))]
    [RequireComponent(typeof(VisibilityHandler))]
    [EditorBrowsable(EditorBrowsableState.Never)]
    public abstract class WindowBase : MonoBehaviour
    {
        [field: SerializeField] internal bool ClearsStack { get; private set; }
        [field: SerializeField] internal bool InitialWindow { get; private set; }

        [SerializeField, Self] protected CanvasGroup canvasGroup;
        [SerializeField, Self] private Canvas _canvas;
        [SerializeField, Self] private VisibilityHandler _visibilityHandler;

        /// <summary>
        /// True while this window is the top window of its controller and nothing covers it.
        /// </summary>
        public ReadOnlyReactiveProperty<bool> IsFocused => Lifecycle.IsFocused;

        /// <summary>
        /// Fires when the show finishes.
        /// </summary>
        public Observable<Unit> OnShown => Lifecycle.OnShown;

        /// <summary>
        /// Fires with this window once it has closed and left the screen.
        /// </summary>
        public Observable<WindowBase> OnHidden => Lifecycle.OnHidden;

        /// <summary>
        /// True from the moment the window starts to show until it starts to hide.
        /// </summary>
        public bool IsVisible => Lifecycle.IsVisible;

        // Child components subscribe to the window's events in their Awake, before the loader initializes the window
        internal WindowLifecycle Lifecycle
            => _lifecycle ??= new WindowLifecycle(this, _visibilityHandler, _canvas, canvasGroup);

        protected Observable<Unit> OnCloseClicked { get; private set; }

        private WindowLifecycle _lifecycle;

        internal void BaseInitialize()
        {
            canvasGroup.SetVisible(true);

            OnCloseClicked = _visibilityHandler.CloseButtons
                .Select(static closeButton => closeButton.OnClickAsObservable())
                .ToArray()
                .Merge();
            OnCloseClicked.SubscribeAwaitExclusive(this,
                static async (self, token) => await self.HandleCloseClickAsync(token));
        }

        /// <summary>
        /// Called once after the window is created and injected. Override it to set up the window.
        /// </summary>
        public virtual void Initialize() { }

        /// <summary>
        /// Brings the window on screen. A closed window plays its show; a window that is hiding or hidden under a
        /// covering window plays its hide backwards. Override it to refresh the content each time the window appears.
        /// </summary>
        public virtual async UniTask ShowAsync(CancellationToken token)
        {
            await Lifecycle.ShowAsync(token);
        }

        /// <summary>
        /// Closes the window: its controller plays the hide and shows the windows it uncovers.
        /// Completes once the window is closed, or when it is opened again before its hide finishes.
        /// </summary>
        public virtual async UniTask HideAsync(CancellationToken token)
        {
            await Lifecycle.HideAsync(token);
        }

        /// <summary>
        /// Completes once the window has closed, at once when it is already closed.
        /// </summary>
        public async UniTask WaitUntilClosedAsync(CancellationToken token)
        {
            await Lifecycle.WaitUntilClosedAsync(token);
        }

        /// <summary>
        /// Closes the window at once, without animations. Unless <paramref name="isSilent"/> is true,
        /// <see cref="OnHidden"/> fires and the controller removes the window from its stack.
        /// </summary>
        public virtual void HideImmediately(bool isSilent = false)
        {
            Lifecycle.HideImmediately(isSilent);
        }

        /// <summary>
        /// Plays the hide pose. Runs both when the window closes and when a window covers it.
        /// Override it to add hide effects.
        /// </summary>
        public virtual async UniTask PlayHideAnimationAsync(CancellationToken token)
        {
            var hideTask = Lifecycle.State == WindowState.Covering
                ? _visibilityHandler.CoverAsync(token)
                : _visibilityHandler.HideAsync(token);

            await hideTask;
        }

        protected virtual async UniTask HandleCloseClickAsync(CancellationToken token)
        {
            await HideAsync(token);
        }

        /// <summary>
        /// Makes the next opening of the window play its intro animation instead of its show pose.
        /// </summary>
        protected void PlayIntroOnNextShow()
        {
            _visibilityHandler.PlayIntroOnNextShow();
        }

        /// <summary>
        /// Makes the next show draw the window invisibly for a frame before its animation starts. Call it after
        /// building content while the window is hidden; the first show always does it.
        /// </summary>
        protected void WarmUpOnNextShow()
        {
            Lifecycle.WarmUpOnNextShow();
        }

        protected void SetClosable(bool isClosable)
        {
            foreach (var closeButton in _visibilityHandler.CloseButtons)
                closeButton.interactable = isClosable;
        }

        protected virtual void OnDestroy()
        {
            _lifecycle?.Dispose();
        }
    }
}
