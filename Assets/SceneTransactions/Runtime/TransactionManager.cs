using System.Linq;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;

namespace RadTadDev.SceneTransactions
{
    /// <summary>
    /// Creates scene transactions.
    /// </summary>
    [AutoStaticsCleanup]
    public partial class TransactionManager
    {
        /// <summary>
        /// Scenes currently under operation.
        /// </summary>
        internal static readonly HashSet<string> PendingScenes = new();

        private readonly Installer _installer;
        private readonly Uninstaller _uninstaller;

        /// <summary>
        /// Creates a new <see cref="TransactionManager"/>.
        /// </summary>
        /// <param name="installer">An installer to run for all loaded scenes in order.</param>
        /// <param name="uninstaller">An uninstaller to run for all unloaded scenes in order.</param>
        public TransactionManager(Installer installer, Uninstaller uninstaller)
        {
            _installer = installer;
            _uninstaller = uninstaller;
        }

        /// <summary>
        /// Creates a load transition. Does not automatically start the transition. All scenes to be loaded
        /// must not already be loaded, duplicates are not allowed.
        /// </summary>
        /// <param name="scenes">The scenes to load in the order they should install. Loading is done in parallel before hand.</param>
        /// <param name="driver">The driver to use.</param>
        /// <returns>The unstarted transition.</returns>
        public Transaction MakeLoad(IReadOnlyList<SceneReference> scenes, TransactionDriver driver)
        {
            return new LoadTransaction(scenes.ToList(), driver, _installer);
        }

        /// <summary>
        /// Creates an unload transition. Does not automatically start the transition. All scenes to be unloaded
        /// must already be loaded.
        /// </summary>
        /// <param name="scenes">The scenes to unload in the order they should uninstall. Unloading is done in parallel afterwards.</param>
        /// <param name="driver">The driver to use.</param>
        /// <returns>The unstarted transition.</returns>
        public Transaction MakeUnload(IReadOnlyList<SceneReference> scenes, TransactionDriver driver)
        {
            return new UnloadTransaction(scenes.ToList(), driver, _uninstaller);
        }
    }
}
