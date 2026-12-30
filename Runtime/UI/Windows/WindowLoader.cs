using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using CustomUtils.Runtime.AddressableSystem;
using CustomUtils.Runtime.Extensions;
using CustomUtils.Runtime.Extensions.Observables;
using CustomUtils.Runtime.UI.Windows.Windows.Base;
using Cysharp.Threading.Tasks;
using R3;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.ResourceProviders;
using VContainer;
using VContainer.Unity;
using Object = UnityEngine.Object;

namespace CustomUtils.Runtime.UI.Windows
{
    internal sealed class WindowLoader : IDisposable
    {
        internal Observable<WindowBase> OnCreated => _created;

        private static readonly TimeSpan _creationFrameBudget = TimeSpan.FromMilliseconds(30);

        private readonly Subject<WindowBase> _created = new();
        private readonly Dictionary<Type, UniTask<WindowBase>> _windows = new();
        private readonly Dictionary<Type, LazyWindowReference> _lazyReferences = new();
        private readonly Dictionary<WindowBase, GameObject> _lazyPrefabs = new();

        private readonly IAddressablesLoader _addressablesLoader;
        private readonly IObjectResolver _objectResolver;
        private readonly CancellationToken _lifetimeToken;
        private readonly Transform _parent;

        internal WindowLoader(
            IAddressablesLoader addressablesLoader,
            IObjectResolver objectResolver,
            CancellationToken lifetimeToken,
            Transform parent)
        {
            _addressablesLoader = addressablesLoader;
            _objectResolver = objectResolver;
            _lifetimeToken = lifetimeToken;
            _parent = parent;
        }

        internal async UniTask LoadAsync(
            IReadOnlyList<AssetReferenceT<GameObject>> windowReferences,
            IReadOnlyList<LazyWindowReference> lazyWindowReferences,
            IProgress<float> progress,
            CancellationToken token)
        {
            foreach (var lazyReference in lazyWindowReferences)
                _lazyReferences[lazyReference.WindowType] = lazyReference;

            var prefabLoads = new UniTask<GameObject>[windowReferences.Count];
            for (var i = 0; i < windowReferences.Count; i++)
            {
                var reference = windowReferences[i];
                prefabLoads[i] = _addressablesLoader.LoadAsync<GameObject>(reference, token);
            }

            var frameStopwatch = Stopwatch.StartNew();
            for (var i = 0; i < prefabLoads.Length; i++)
            {
                var prefab = await prefabLoads[i];
                var window = CreateWindow(prefab);
                _windows[window.GetType()] = UniTask.FromResult(window);

                var createdRatio = (float)(i + 1) / prefabLoads.Length;
                progress?.Report(createdRatio);

                if (frameStopwatch.Elapsed < _creationFrameBudget)
                    continue;

                await UniTask.Yield(token);
                frameStopwatch.Restart();
            }
        }

        internal async UniTask DownloadLazyAsync()
        {
            foreach (var lazyReference in _lazyReferences.Values)
            {
                if (_lifetimeToken.IsCancellationRequested)
                    return;

                await DownloadBundlesAsync(lazyReference.Prefab);
            }
        }

        internal async UniTask<TWindow> GetAsync<TWindow>() where TWindow : WindowBase
        {
            var windowType = typeof(TWindow);
            if (!_windows.TryGetValue(windowType, out var load))
            {
                load = LoadLazyAsync(windowType).ToAsyncLazy().Task;
                _windows[windowType] = load;
            }

            try
            {
                var window = await load;
                return (TWindow)window;
            }
            finally
            {
                if (!load.Status.IsCompletedSuccessfully())
                    _windows.Remove(windowType);
            }
        }

        internal bool TryGetLoad(Type windowType, out UniTask<WindowBase> load)
            => _windows.TryGetValue(windowType, out load);

        public void Dispose()
        {
            _created.Dispose();
        }

        private async UniTask DownloadBundlesAsync(AssetReferenceT<GameObject> prefab)
        {
            var locations = await Addressables
                .LoadResourceLocationsAsync(prefab.RuntimeKey, typeof(GameObject))
                .ExecuteAsyncAndRelease();

            foreach (var location in locations)
            {
                if (!location.HasDependencies)
                    continue;

                await Addressables
                    .LoadAssetsAsync<IAssetBundleResource>(location.Dependencies, null)
                    .ExecuteAsyncAndRelease();
            }
        }

        private async UniTask<WindowBase> LoadLazyAsync(Type windowType)
        {
            var lazyReference = _lazyReferences[windowType];
            var prefab = await _addressablesLoader.LoadAsync<GameObject>(lazyReference.Prefab, _lifetimeToken);
            var window = CreateWindow(prefab);
            if (lazyReference.IsKeptAfterClose)
                return window;

            _lazyPrefabs[window] = prefab;

            window.OnHidden
                .SubscribeSelf(this, static (hiddenWindow, self) => self.UnloadWhenUnusedAsync(hiddenWindow).Forget())
                .RegisterTo(window.destroyCancellationToken);

            return window;
        }

        private async UniTaskVoid UnloadWhenUnusedAsync(WindowBase window)
        {
            await UniTask.NextFrame(_lifetimeToken);

            var isUsed = !window || window.Lifecycle.State != WindowState.Closed;
            if (isUsed)
                return;

            _windows.Remove(window.GetType());
            _lazyPrefabs.Remove(window, out var prefab);

            Object.Destroy(window.gameObject);
            _addressablesLoader.Release(prefab);
        }

        private WindowBase CreateWindow(GameObject prefab)
        {
            var created = _objectResolver.Instantiate(prefab, _parent);
            var window = created.GetComponent<WindowBase>();
            window.BaseInitialize();
            window.Initialize();
            _created.OnNext(window);
            return window;
        }
    }
}
