using InfernoDispatcher.Core;
using InfernoDispatcher.Tasks;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Timers;
using Timer = System.Timers.Timer;

namespace InfernoDispatcher.Locking
{
    public static class InfernoParallel
    {
        /// <summary>
        /// 
        /// </summary>
        /// <param name="doneState"></param>
        /// <returns>cancel</returns>
        private delegate bool DelegateHandleResult(InfernoTaskDoneState doneState);
        private delegate DelegateHandleResult DelegateCreateHandleResult<TResult>(
            List<TResult> results, InfernoTaskWithResultBase<IEnumerable<TResult>> returnTask);
        public static InfernoTaskWithResultBase<IEnumerable<TResult>> RunBreakingOnAnyException<TArg, TResult>(
            TArg[] args, 
            int nDegreesParallelism, 
            Func<TArg, InfernoTaskWithResultBase<TResult>> run,
            CancellationToken? cancellationToken = null
            ) {
            return Run<TArg, TResult, TResult>
                (args, nDegreesParallelism, run, cancellationToken,
                 Create_HandleResultBreakingOnAnyException);
        }
        public static InfernoTaskWithResultBase<IEnumerable<ResultOrException<TResult>>>
            RunWithExceptions<TArg, TResult>(
            TArg[] args,
            int nDegreesParallelism,
            Func<TArg, InfernoTaskWithResultBase<TResult>> run,
            CancellationToken? cancellationToken = null
            )
        {
            return Run<TArg, TResult, ResultOrException<TResult>>
                (args, nDegreesParallelism, run, cancellationToken,
                 Create_HandleResultWithExceptions);
        }

        public static InfernoTaskNoResultBase
            RunNoReturns<TArg>(
                TArg[] args,
                int nDegreesParallelism,
                Func<TArg, InfernoTask> run,
                CancellationToken? cancellationTokenStopWithSuccess
            )
        {
            InactiveInfernoTaskNoResult
                returnTask = new InactiveInfernoTaskNoResult(
                    null);
            object lockObject = new object();
            var takeNextArgument = Create_TakeNextArgument(args);
            HashSet<InfernoTask>? currentTasks = null;
            bool cancelled = false;
            Action cancel = () => {
                cancelled = true;
            };
            if (cancellationTokenStopWithSuccess != null)
            {
                cancellationTokenStopWithSuccess.Value.Register(() => {
                    lock (lockObject)
                    {
                        returnTask.Success(null);
                        cancel();
                    }
                });
            }
            Action? createNext = null;
            createNext = () =>
            {
                if (cancelled)
                {
                    return;
                }
                var (arg, hadArg) = takeNextArgument();
                if (!hadArg)
                {
                    if (currentTasks == null || !currentTasks.Any())
                    {
                        returnTask.Success(null);
                    }
                    return;
                }
                var task = run(arg!);
                if (currentTasks == null)
                {
                    currentTasks = new HashSet<InfernoTask>();
                }
                currentTasks.Add(task);
                returnTask.AddFrom(task);
                task.ThenWhatever((doneState) =>
                {
                    lock (lockObject)
                    {
                        if (cancelled)
                        {
                            return;
                        }
                        currentTasks.Remove(task);
                        if (doneState.Exception!=null)
                        {
                            returnTask.Fail(doneState.Exception);
                            cancel();
                            return;
                        }
                        createNext!();
                    }
                });
            };
            lock (lockObject)
            {
                for (int i = 0; i < nDegreesParallelism; i++)
                {
                    createNext();
                }
            }
            return returnTask;
        }
        private static InfernoTaskWithResultBase<IEnumerable<TResultEntry>> 
            Run<TArg, TResult, TResultEntry>(
                TArg[] args,
                int nDegreesParallelism,
                Func<TArg, InfernoTaskWithResultBase<TResult>> run,
                CancellationToken? cancellationTokenStopWithSuccess,
                DelegateCreateHandleResult<TResultEntry> createHandleResult
            )
        {
            InactiveInfernoTaskWithResult<IEnumerable<TResultEntry>>
                returnTask = new InactiveInfernoTaskWithResult<IEnumerable<TResultEntry>>(
                    null);
            var takeNextArgument = Create_TakeNextArgument(args);
            List<TResultEntry> results = new List<TResultEntry>();
            DelegateHandleResult handleResult = createHandleResult(results, returnTask);
            HashSet<InfernoTask>? currentTasks = null;
            bool cancelled = false;
            Action cancel = () => {
                cancelled = true;
                //returnTask.Cancel();
            };
            if (cancellationTokenStopWithSuccess != null) {
                cancellationTokenStopWithSuccess.Value.Register(() => {
                    lock (results)
                    {
                        returnTask.Success(new object[] { results });
                        cancel();
                    }
                });
            }
            Action? createNext = null;
            createNext = () =>
            {
                if (cancelled)
                {
                    return;
                }
                var (arg, hadArg) = takeNextArgument();
                if (!hadArg)
                {
                    if (currentTasks==null||!currentTasks.Any())
                    {
                        returnTask.Success(new object[] { results });
                    }
                    return;
                }
                var task = run(arg!);
                if (currentTasks == null)
                {
                    currentTasks = new HashSet<InfernoTask>();
                }
                currentTasks.Add(task);
                returnTask.AddFrom(task);
                task.ThenWhatever((doneState) =>
                {
                    lock (results)
                    {
                        if (cancelled) return;
                        currentTasks.Remove(task);
                        if (handleResult(doneState))
                        {
                            cancel();
                            return;
                        }
                        createNext!();
                    }
                });
            };
            lock (results)
            {
                for (int i = 0; i < nDegreesParallelism; i++)
                {
                    createNext();
                }
            }
            return returnTask;
        }
        private static DelegateHandleResult Create_HandleResultBreakingOnAnyException<TResult>(
            List<TResult> results, InfernoTaskWithResultBase<IEnumerable<TResult>> returnTask)
        {
            return (doneState) =>
            {
                if (doneState.Exception != null)
                {
                    returnTask.Fail(doneState.Exception);
                    return true;
                }
                results.Add((TResult)doneState.Result![0]);
                return false;
            };
        }
        private static DelegateHandleResult Create_HandleResultWithExceptions<TResult>(
            List<ResultOrException<TResult>> results, 
            InfernoTaskWithResultBase<IEnumerable<ResultOrException<TResult>>> returnTask) {
            return (doneState) =>
            {
                if (doneState.Exception != null)
                {
                    results.Add(new ResultOrException<TResult>(doneState.Exception));
                }
                else
                {
                    results.Add(new ResultOrException<TResult>((TResult)doneState.Result![0]));
                }
                return false;
            };
        }
        private static Func<(TArg? arg, bool hasArg)>Create_TakeNextArgument<TArg>(TArg[] args) {
            int argIndex = 0;
            return () => {
                if (argIndex >= args.Length) return (default(TArg), false);
                return (args[argIndex++], true);
            };
        }
    }
}
