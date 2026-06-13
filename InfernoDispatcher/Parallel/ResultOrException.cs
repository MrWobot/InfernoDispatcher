using InfernoDispatcher.Core;
using InfernoDispatcher.Tasks;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using System.Timers;
using Timer = System.Timers.Timer;

namespace InfernoDispatcher.Locking
{
    public struct ResultOrException<TResult>
    {
        public Exception? Exception { get; }
        public TResult? Result { get; }
        public ResultOrException(Exception ex) {
            Exception = ex;
            Result = default(TResult);
        }
        public ResultOrException(TResult result)
        {
            Result = result;
            Exception = null;
        }
    }
}
