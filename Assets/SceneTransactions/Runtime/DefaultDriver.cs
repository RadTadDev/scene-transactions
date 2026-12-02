using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RadTadDev.SceneTransactions
{
    /// <summary>
    /// A default driver that uses the scene manager to load and unload scenes additively and asynchronously.
    /// </summary>
    public class DefaultDriver : TransactionDriver
    {
        /// <inheritdoc/>
        public override async Task LoadAsync(SceneReference scene, CancellationToken appCloseToken)
        {
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                throw new SceneTransactionException($"Cannot load scene {scene}");
            }

            var operation = SceneManager.LoadSceneAsync(scene, LoadSceneMode.Additive);

            if (operation == null)
            {
                throw new SceneTransactionException($"Attempting to load scene {scene} resulted in a null {nameof(AsyncOperation)}");
            }

            while (!operation.isDone)
            {
                await Task.Yield();
            }
        }

        /// <inheritdoc/>
        public override async Task UnloadAsync(SceneReference scene, CancellationToken appCloseToken)
        {
            var operation = SceneManager.UnloadSceneAsync(scene);

            if (operation == null)
            {
                throw new SceneTransactionException($"Attempting to unload scene {scene.Name} resulted in a null {nameof(AsyncOperation)}");
            }

            while (!operation.isDone)
            {
                await Task.Yield();
            }
        }
    }
}
