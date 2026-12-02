using System;

namespace RadTadDev.SceneTransactions
{
    /// <summary>
    /// An exception indicating something went wrong with a scene transaction.
    /// </summary>
    public class SceneTransactionException : Exception
    {
        internal SceneTransactionException() { }

        internal SceneTransactionException(string message) : base(message) { }

        internal SceneTransactionException(string message, Exception inner) : base(message, inner) { }
    }
}
