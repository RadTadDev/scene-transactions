using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine.SceneManagement;

namespace RadTadDev.SceneTransactions
{
    /// <summary>
    /// A transaction that unloads scenes.
    /// </summary>
    public class UnloadTransaction : Transaction
    {
        private readonly IReadOnlyList<SceneReference> _scenes;
        private readonly TransactionDriver _driver;
        private readonly Uninstaller _uninstaller;

        internal UnloadTransaction(IReadOnlyList<SceneReference> scenes, TransactionDriver transactionDriver, Uninstaller uninstaller)
        {
            _scenes = scenes ?? throw new ArgumentNullException(nameof(scenes));
            _driver = transactionDriver ?? throw new ArgumentNullException(nameof(transactionDriver));
            _uninstaller = uninstaller ??  throw new ArgumentNullException(nameof(uninstaller));

            if (scenes.Count == 0)
            {
                throw new ArgumentException("Cannot unload a list of empty handles.", nameof(scenes));
            }

            if (scenes.Any(s => s == null))
            {
                throw new ArgumentException("Scene list contains a null entry.", nameof(scenes));
            }

            var set = scenes.ToHashSet();
            if (set.Count == scenes.Count)
            {
                return;
            }

            var names = scenes.Select(s => s.Name).ToList();
            var distinct = names.Distinct().ToList();
            if (distinct.Count != scenes.Count)
            {
                foreach (var sceneName in distinct)
                {
                    names.Remove(sceneName);
                }
                throw new ArgumentException($"Each scene may only appear once in an unload. Collisions were {string.Join(", ", names)}", nameof(scenes));
            }
        }

        /// <inheritdoc/>
        protected override async Task RunTransactionAsync(CancellationToken appCloseToken)
        {
            var scenes = new List<Scene>();
            foreach (var sceneRef in _scenes)
            {
                var scene = SceneManager.GetSceneByName(sceneRef);
                if (!scene.IsValid())
                {
                    throw new SceneTransactionException($"Scene {sceneRef} is not valid. IsLoaded = {scene.isLoaded}");
                }

                if (TransactionManager.PendingScenes.Contains(sceneRef))
                {
                    throw new SceneTransactionException($"Scene {sceneRef} is currently in a load transaction, cannot unload it.");
                }
                scenes.Add(scene);
            }

            var names = _scenes.Select(s => s.Name).ToList();
            TransactionManager.PendingScenes.UnionWith(names);

            try
            {
                await UninstallAndUnloadAsync(scenes, appCloseToken);
            }
            finally
            {
                TransactionManager.PendingScenes.ExceptWith(names);
            }
        }

        private async Task UninstallAndUnloadAsync(List<Scene> scenes, CancellationToken appCloseToken)
        {
            foreach (var scene in scenes)
            {
                appCloseToken.ThrowIfCancellationRequested();

                try
                {
                    await _uninstaller(scene, appCloseToken);
                }
                catch (Exception e) when (!appCloseToken.IsCancellationRequested)
                {
                    throw new SceneTransactionException($"Uninstaller failed for scene {scene.name}.", e);
                }
            }

            var tasks = _scenes.Select(s => _driver.UnloadAsync(s, appCloseToken)).ToList();
            var all = Task.WhenAll(tasks);

            try
            {
                await all;
            }
            catch (Exception) when (!appCloseToken.IsCancellationRequested)
            {
                var failed = _scenes.Where((_, i) => tasks[i].Status != TaskStatus.RanToCompletion).Select(s => s.Name);
                throw new SceneTransactionException($"Failed to unload scenes: {string.Join(", ", failed)}.", all.Exception);
            }

            for (int i = 0; i < _scenes.Count; i++)
            {
                var task = tasks[i];
                if (task.IsFaulted)
                {
                    throw new SceneTransactionException($"Failed to unload scene {_scenes[i].Name}", task.Exception);
                }
            }
        }
    }
}
