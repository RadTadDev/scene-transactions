using System;
using System.Threading;
using System.Threading.Tasks;

namespace RadTadDev.SceneTransactions.Tests
{
    /// <summary>
    /// Reports success without loading or unloading anything, and counts how often it was called.
    /// </summary>
    public class DoNothingDriver : TransactionDriver
    {
        public int Calls;

        public override Task LoadAsync(SceneReference scene, CancellationToken appCloseToken)
        {
            Calls++;
            return Task.CompletedTask;
        }

        public override Task UnloadAsync(SceneReference scene, CancellationToken appCloseToken)
        {
            Calls++;
            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// Fails every load and unload a frame after it starts, like a broken driver.
    /// </summary>
    public class FailingDriver : TransactionDriver
    {
        public override async Task LoadAsync(SceneReference scene, CancellationToken appCloseToken)
        {
            await Task.Yield();
            throw new InvalidOperationException($"Driver could not load {scene}.");
        }

        public override async Task UnloadAsync(SceneReference scene, CancellationToken appCloseToken)
        {
            await Task.Yield();
            throw new InvalidOperationException($"Driver could not unload {scene}.");
        }
    }
}
