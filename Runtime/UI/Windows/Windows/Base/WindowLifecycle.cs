using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using R3;
using UnityEngine;

namespace CustomUtils.Runtime.UI.Windows.Windows.Base
{
    internal sealed class WindowLifecycle : IDisposable
    {
        internal VisibilityHandler VisibilityHandler { get; }
        internal WindowCanvas Canvas { get; }
        internal WindowState State { get; private set; }
        internal bool IsVisible => State is WindowState.Opening or WindowState.Open or WindowState.Returning;
        internal ReadOnlyReactiveProperty<bool> IsFocused => _isFocused;
        internal Observable<Unit> OnShown => _shown;
        internal Observable<WindowBase> OnHidden => _hidden;
        internal Observable<WindowBase> OnHiding => _hiding;

        private readonly ReactiveProperty<bool> _isFocused = new();
        private readonly Subject<Unit> _opening = new();
        private readonly Subject<Unit> _shown = new();
        private readonly Subject<WindowBase> _hidden = new();
        private readonly Subject<WindowBase> _hiding = new();
        private readonly CancellationTokenSource _destroyTokenSource = new();
        private readonly CancellationToken _destroyToken;
        private readonly WindowBase _window;
        private readonly CanvasGroup _canvasGroup;
        private bool _isWarmUpPending = true;

        internal WindowLifecycle(
            WindowBase window,
            VisibilityHandler visibilityHandler,
            Canvas canvas,
            CanvasGroup canvasGroup)
        {
            _window = window;
            VisibilityHandler = visibilityHandler;
            Canvas = new WindowCanvas(canvas);
            _canvasGroup = canvasGroup;
            _destroyToken = _destroyTokenSource.Token;
        }

        internal async UniTask ShowAsync(CancellationToken token)
        {
            if (IsVisible)
                return;

            var isReturning = State is WindowState.Covering or WindowState.Covered;
            var showingState = isReturning ? WindowState.Returning : WindowState.Opening;
            State = showingState;
            Canvas.SetVisible(true);
            Canvas.PauseScrolling();

            if (!isReturning)
                _opening.OnNext(Unit.Default);

            if (_isWarmUpPending)
                await WarmUpAsync(token);

            var showTask = isReturning ? VisibilityHandler.ReturnAsync(token) : VisibilityHandler.ShowAsync(token);
            try
            {
                await showTask;
            }
            finally
            {
                if (State == showingState)
                    Canvas.ResumeScrolling();
            }

            if (State != showingState)
                return;

            State = WindowState.Open;
            _shown.OnNext(Unit.Default);
        }

        internal async UniTask HideAsync(CancellationToken token)
        {
            if (State == WindowState.Closed)
                return;

            if (State != WindowState.Closing)
                _hiding.OnNext(_window);

            if (State == WindowState.Closed)
                return;

            var closedOrReopened = _hidden.AsUnitObservable().Merge(_opening);
            await WaitForFirstAsync(closedOrReopened, token);
        }

        internal async UniTask WaitUntilClosedAsync(CancellationToken token)
        {
            if (State == WindowState.Closed)
                return;

            await WaitForFirstAsync(_hidden.AsUnitObservable(), token);
        }

        internal void HideImmediately(bool isSilent)
        {
            State = WindowState.Closed;

            VisibilityHandler.HideImmediately();
            Canvas.SetVisible(false);

            if (isSilent)
                return;

            _hidden.OnNext(_window);
            _hiding.OnNext(_window);
        }

        internal async UniTask StartHideAsync(bool isClosing, bool isInstant, CancellationToken token)
        {
            if (State == WindowState.Closed)
                return;

            var isOnScreen = IsVisible;
            State = isClosing ? WindowState.Closing : WindowState.Covering;

            if (!isOnScreen || isInstant)
                return;

            Canvas.PauseScrolling();
            await _window.PlayHideAnimationAsync(token);
        }

        internal async UniTask BlendOutAsync(CancellationToken token)
        {
            if (!IsVisible)
                return;

            State = WindowState.Covering;
            await VisibilityHandler.BlendOutAsync(token);
        }

        internal void CompleteHide()
        {
            if (State == WindowState.Closed)
            {
                HideCanvas();
                return;
            }

            var isClosing = State == WindowState.Closing;
            if (!isClosing && State != WindowState.Covering)
                return;

            State = isClosing ? WindowState.Closed : WindowState.Covered;
            HideCanvas();

            if (!isClosing)
                return;

            VisibilityHandler.HideImmediately();

            _hidden.OnNext(_window);
        }

        internal void Reveal()
        {
            State = WindowState.Open;
            Canvas.SetVisible(true);

            VisibilityHandler.Reveal();
        }

        internal void ShowBackground()
        {
            Canvas.SetVisible(true);
            _isWarmUpPending = false;
            VisibilityHandler.ShowBackground();
        }

        internal void SetFocused(bool isFocused)
        {
            _isFocused.Value = isFocused;
        }

        internal void WarmUpOnNextShow()
        {
            _isWarmUpPending = true;
        }

        public void Dispose()
        {
            _destroyTokenSource.Cancel();
            _destroyTokenSource.Dispose();
            _isFocused.Dispose();
            _opening.Dispose();
            _shown.Dispose();
            _hidden.Dispose();
            _hiding.Dispose();
        }

        private async UniTask WaitForFirstAsync(Observable<Unit> observable, CancellationToken token)
        {
            using var linkedTokenSource = CancellationTokenSource.CreateLinkedTokenSource(token, _destroyToken);
            await observable.FirstAsync(linkedTokenSource.Token);
        }

        private async UniTask WarmUpAsync(CancellationToken token)
        {
            // Unity builds a canvas's meshes on the first frame it is drawn, and unscaled tweens take the whole
            // previous frame as their first step: drawn invisibly for a frame, that cost lands before the show starts
            _isWarmUpPending = false;
            _canvasGroup.alpha = 0f;

            try
            {
                await UniTask.NextFrame(PlayerLoopTiming.PostLateUpdate, token);
            }
            finally
            {
                _canvasGroup.alpha = 1f;
            }
        }

        private void HideCanvas()
        {
            Canvas.SetVisible(false);
            VisibilityHandler.HideBackground();
        }
    }
}
