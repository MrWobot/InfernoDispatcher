using System.Diagnostics;
using System.Threading.Tasks;

namespace InfernoDispatcher.Tasks
{
    public class InfernoTaskWithResultArgument<TArgument1, TThisResult> : InfernoTaskWithResultBase<TThisResult>
    {
        private static readonly object _DebugCountLockObject = new object();
        private static int debugCount = 0;
        private readonly Func<TArgument1, TThisResult> _Callback;
        internal InfernoTaskWithResultArgument(Func<TArgument1, TThisResult> callback, params InfernoTask[] froms)
            : base(froms)
        {
            _Callback = callback;
        }
        public override void Run(object[]? arguments)
        {
            CheckNotAlreadyCompleted();
            int debug;
            lock (_DebugCountLockObject)
            {
                debug = debugCount++;
            }
            base.Run(arguments);
            try
            {
                var result = _Callback((TArgument1)arguments![0]);
                Success(result);
            }
            catch (Exception ex)
            {
                Fail(ex);
                return;
            }
        }
    }
}