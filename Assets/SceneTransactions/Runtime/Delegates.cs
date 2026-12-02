using System.Threading;
using System.Threading.Tasks;
using UnityEngine.SceneManagement;

namespace RadTadDev.SceneTransactions
{
    /// <summary>
    /// An installer type which is run on each loaded scene.
    /// </summary>
    public delegate Task Installer(Scene scene, CancellationToken token);

    /// <summary>
    /// An uninstaller type which is run for each unloaded scene.
    /// </summary>
    public delegate Task Uninstaller(Scene scene, CancellationToken token);
}
