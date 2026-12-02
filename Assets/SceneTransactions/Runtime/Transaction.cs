using System;
using System.Threading;
using System.Threading.Tasks;
using RadTadDev.Logger;

namespace RadTadDev.SceneTransactions
{
    /// <summary>
    /// A single atomic unit of scene work.
    /// </summary>
    public abstract class Transaction
    {
        /// <summary>
        /// Tells if this operation is finished.
        /// </summary>
        public bool IsFinished { get; private set; }

        /// <summary>
        /// True if the transaction is faulted.
        /// </summary>
        public bool IsFaulted { get; private set; }

        /// <summary>
        /// Fired when the transaction finishes.
        /// </summary>
        public event Action OnFinished;

        private bool _running;

        /// <summary>
        /// Runs a transaction to completion and reports success or failure.
        /// </summary>
        /// <param name="appCloseToken">A token that closes with the application. This is intended to only be
        /// used to stop operations when exiting play mode in the editor since it will leave scenes in an
        /// unpredictable state.</param>
        /// <returns></returns>
        public async Task RunAsync(CancellationToken appCloseToken)
        {
            if (_running || IsFinished)
            {
                throw new InvalidOperationException("Transaction is already running or finished, cannot begin again.");
            }

            try
            {
                _running = true;
                await RunTransactionAsync(appCloseToken);
            }
            catch (Exception e)
            {
                IsFaulted = true;
                Log.Exception(e);
                throw;
            }
            finally
            {
                IsFinished = true;
            }

            OnFinished?.Invoke();
        }

        /// <summary>
        /// Runs the transaction.
        /// </summary>
        /// <param name="appCloseToken">A token that closes with the application. This is intended to only be
        /// used to stop operations when exiting play mode in the editor since it will leave scenes in an
        /// unpredictable state.</param>
        /// <returns>The result of the operation.</returns>
        protected abstract Task RunTransactionAsync(CancellationToken appCloseToken);
    }
}
