using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine.SceneManagement;

namespace RadTadDev.SceneTransactions
{
    /// <summary>
    /// A transaction that loads scenes. A scene may only be loaded once at a time.
    /// </summary>
    public class LoadTransaction : Transaction
    {
        private readonly Installer _installer;
        private readonly TransactionDriver _driver;
        private readonly IReadOnlyList<SceneReference> _scenes;

        internal LoadTransaction(IReadOnlyList<SceneReference> scenes, TransactionDriver transactionDriver, Installer installer)
        {
            _scenes = scenes ?? throw new ArgumentNullException(nameof(scenes));
            _driver = transactionDriver ?? throw new ArgumentNullException(nameof(transactionDriver));
            _installer = installer ?? throw new ArgumentNullException(nameof(installer));

            if (scenes.Count == 0)
            {
                throw new ArgumentException("Cannot load an empty list of scenes.", nameof(scenes));
            }

            if (scenes.Any(s => s == null))
            {
                throw new ArgumentException("Scene list contains a null entry.", nameof(scenes));
            }

            var names = scenes.Select(s => s.Name).ToList();
            var distinct = names.Distinct().ToList();
            if (distinct.Count != scenes.Count)
            {
                foreach (var sceneName in distinct)
                {
                    names.Remove(sceneName);
                }
                throw new ArgumentException($"Each scene may only appear once in a load. Collisions were {string.Join(", ", names)}", nameof(scenes));
            }
        }

        /// <inheritdoc/>
        protected override async Task RunTransactionAsync(CancellationToken appCloseToken)
        {
            // This runs before the first await, so no other transaction can run between the check and the reservation.
            foreach (var scene in _scenes)
            {
                if (TransactionManager.PendingScenes.Contains(scene) || TryFindScene(scene.Name, out _))
                {
                    throw new SceneTransactionException($"Scene {scene.Name} is already loaded or loading.");
                }
            }

            var names =  _scenes.Select(s => s.Name).ToList();
            TransactionManager.PendingScenes.UnionWith(names);

            try
            {
                await LoadAndInstallAsync(appCloseToken);
            }
            finally
            {
                TransactionManager.PendingScenes.ExceptWith(names);
            }
        }

        private async Task LoadAndInstallAsync(CancellationToken appCloseToken)
        {
            var tasks = _scenes.Select(s => _driver.UnloadAsync(s, appCloseToken)).ToList();
            var all = Task.WhenAll(tasks);

            try
            {
                await all;
            }
            catch (Exception) when (!appCloseToken.IsCancellationRequested)
            {
                var failed = _scenes.Where((_, i) => tasks[i].Status != TaskStatus.RanToCompletion).Select(s => s.Name);
                throw new SceneTransactionException($"Failed to load scenes: {string.Join(", ", failed)}.", all.Exception);
            }

            // Names are unique, so each name identifies exactly one scene.
            var scenes = new List<Scene>(_scenes.Count);

            foreach (var reference in _scenes)
            {
                if (!TryFindScene(reference.Name, out var scene) || !scene.isLoaded)
                {
                    throw new SceneTransactionException($"Driver finished loading {reference.Name}, but the scene is not loaded.");
                }

                scenes.Add(scene);
            }

            foreach (var scene in scenes)
            {
                appCloseToken.ThrowIfCancellationRequested();

                try
                {
                    await _installer(scene, appCloseToken);
                }
                catch (Exception e) when (!appCloseToken.IsCancellationRequested)
                {
                    throw new SceneTransactionException($"Installer failed for scene {scene.name}.", e);
                }
            }
        }

        private static bool TryFindScene(string name, out Scene scene)
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                scene = SceneManager.GetSceneAt(i);

                if (scene.name == name)
                {
                    return true;
                }
            }

            scene = default;
            return false;
        }
    }
}
