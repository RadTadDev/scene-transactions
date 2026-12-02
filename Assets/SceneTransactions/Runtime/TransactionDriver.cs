using System.Threading;
using System.Threading.Tasks;

namespace RadTadDev.SceneTransactions
{
    /// <summary>
    /// Tells how to perform operations on a <see cref="Transaction"/>.
    /// </summary>
    public abstract class TransactionDriver
    {
        /// <summary>
        /// Loads a particular scene.
        /// </summary>
        /// <param name="scene">The scene to load.</param>
        /// <param name="appCloseToken">A token that cancels when the app is closing.</param>
        /// <returns>A task which completes when the load is finished.</returns>
        public abstract Task LoadAsync(SceneReference scene, CancellationToken appCloseToken);

        /// <summary>
        /// Unloads a particular scene.
        /// </summary>
        /// <param name="scene">The scene to unload.</param>
        /// <param name="appCloseToken">A token that cancels when the app is closing.</param>
        /// <returns>A task which completes when the unload is finished.</returns>
        public abstract Task UnloadAsync(SceneReference scene, CancellationToken appCloseToken);
    }
}
