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
    public class InfernoFiniteResourceSemaphore
    {
        protected readonly object _LockObject = new object();
        private Queue<Tuple<Action, long>> _taskQueue = new Queue<Tuple<Action, long>>();
        private HashSet<InfernoTask> _CurrentRunningTasks = new HashSet<InfernoTask>();
        protected long _NTaken = 0;
        protected int _NRunning = 0;
        protected long _MaxN;
        public long MaxN => _MaxN;
#if DEBUG
        private Timer _TimerDebug;
#endif

        public InfernoFiniteResourceSemaphore(long maxN) {
            if (maxN <= 0)
                throw new ArgumentException($"{nameof(maxN)} must be greater than zero");
            _MaxN = maxN;
#if DEBUG
            _TimerDebug = new Timer(30000);
            _TimerDebug.Elapsed += Debug;
            _TimerDebug.AutoReset = true;
            _TimerDebug.Enabled = true;
            _TimerDebug.Start();
#endif
        }
        protected virtual void OnException(Exception ex, long nResource) { 
            
        }
        private void IfExceptionDoOnException(Exception? ex, long nResource) {

            if (ex == null) return;
            OnException(ex, nResource);
        }
        public InfernoTaskWithResultBase<TResult> Enter<TResult>(
            long nResource, Func<TResult> callback)
        {
            var toReturn = new InactiveInfernoTaskWithResult<TResult>(callback);
            var run = () =>
            {
                toReturn.Run(null);
                IfExceptionDoOnException(toReturn.Exception, nResource);
                OnTaskCompleted(nResource);
            };
            _Enter(run, nResource);
            return toReturn;
        }
        public InfernoTaskNoResultBase Enter(long nResource, Action callback)
        {
            var toReturn = new InactiveInfernoTaskNoResult(callback);
            var run = () =>
            {
                toReturn.Run(null);
                IfExceptionDoOnException(toReturn.Exception, nResource);
                OnTaskCompleted(nResource);
            };
            _Enter(run, nResource);
            return toReturn;
        }
        public InfernoTaskWithResultBase<TResult> EnterCreateTask<TResult>(
            long nResource, Func<InfernoTaskWithResultBase<TResult>> createTask)
        {
            var toReturn = new InactiveInfernoTaskWithResult<TResult>(null);
            var run = () => RunTask(createTask, toReturn, nResource);
            _Enter(run, nResource);
            return toReturn;
        }
        public void EnterNoReturn(long nResource, Func<InfernoTask> createTask)
        {
            var run = () =>
            {
                RunTask(createTask, nResource);
            };
            _Enter(run, nResource);
        }
        public InfernoTaskNoResultBase Enter(long nResource, Func<InfernoTaskNoResultBase> createTask)
        {
            var toReturn = new InactiveInfernoTaskNoResult(null);
            var run = () =>
            {
                RunTask(createTask, toReturn, nResource);
            };
            _Enter(run, nResource);
            return toReturn;
        }
        private void _Enter(Action run, long nResource) {

            lock (_LockObject)
            {
                long potentialNewNTaken = _NTaken + nResource;
                if (potentialNewNTaken <= _MaxN || _NRunning <= 0)
                {
                    try
                    {
                        Dispatcher.Instance.Run(run);
                        _NTaken = potentialNewNTaken;
                        _NRunning++;
                    }
                    finally
                    {

                    }
                }
                else
                {
                    _taskQueue.Enqueue(new Tuple<Action, long>(run, nResource));
                }
            }
        }
        private void RunTask<TResult>(
            Func<InfernoTaskWithResultBase<TResult>> createTask,
            InactiveInfernoTaskWithResult<TResult> toReturn,
            long nResource)
        {
            try
            {
                var task = createTask();/*
                if (task == null) {
                    toReturn.Success(new object[] { null });
                    OnTaskCompleted(nResource);
                    return;
                }*/
                toReturn.AddFrom(task);
                lock (_CurrentRunningTasks)
                {
                    _CurrentRunningTasks.Add(task);
                }
                task.ThenWhatever(doneState =>
                {
                    lock (_CurrentRunningTasks)
                    {
                        _CurrentRunningTasks.Remove(task);
                    }
                    if (doneState.Exception != null)
                    {
                        IfExceptionDoOnException(doneState.Exception, nResource);
                        toReturn.Fail(doneState.Exception);
                    }
                    else if (doneState.Canceled)
                    {
                        toReturn.Cancel();
                    }
                    else
                    {
                        toReturn.Success(doneState.Result);
                    }
                    OnTaskCompleted(nResource);
                });
            }
            catch (Exception ex)
            {
                toReturn.Fail(ex);
                OnTaskCompleted(nResource);
            }
        }
        private void RunTask(Func<InfernoTaskNoResultBase> createTask,
            InactiveInfernoTaskNoResult toReturn, long nResource)
        {
            try
            {
                var task = createTask();
                toReturn.AddFrom(task);
                lock (_CurrentRunningTasks)
                {
                    _CurrentRunningTasks.Add(task);
                }
                task.ThenWhatever(doneState =>
                {
                    lock (_CurrentRunningTasks)
                    {
                        _CurrentRunningTasks.Remove(task);
                    }
                    if (doneState.Exception != null)
                    {
                        IfExceptionDoOnException(doneState.Exception, nResource);
                        toReturn.Fail(doneState.Exception);
                    }
                    else if (doneState.Canceled)
                    {
                        toReturn.Cancel();
                    }
                    else
                    {
                        toReturn.Success(doneState.Result);
                    }
                    OnTaskCompleted(nResource);
                });
            }
            catch (Exception ex)
            {
                toReturn.Fail(ex);
                OnTaskCompleted(nResource);
            }
        }
        private void RunTask(Func<InfernoTask> createTask, long nResource)
        {
            try
            {
                var task = createTask();
                lock (_CurrentRunningTasks)
                {
                    _CurrentRunningTasks.Add(task);
                }
                task.ThenWhatever((doneState) =>
                {
                    lock (_CurrentRunningTasks)
                    {
                        _CurrentRunningTasks.Remove(task);
                    }
                    IfExceptionDoOnException(doneState.Exception, nResource);
                    OnTaskCompleted(nResource);
                });
            }
            catch (Exception ex)
            {
                OnTaskCompleted(nResource);
            }
        }

        private void OnTaskCompleted(long nResource)
        {
            Action toRun;
            lock (_LockObject)
            {
                _NTaken -= nResource;
                if (_taskQueue.Count <= 0)
                {
                    _NRunning--;
                    return;
                }
                var nextTaskAndNResource = _taskQueue.Peek();
                long nextNResource = nextTaskAndNResource.Item2;
                long potentialNewNTaken = _NTaken + nextNResource;
                if (potentialNewNTaken > _MaxN && _NRunning > 1)
                {
                    _NRunning--;
                    return;
                }
                _taskQueue.Dequeue();
                _NTaken = potentialNewNTaken;
                toRun = nextTaskAndNResource.Item1;
            }
            toRun();
        }
#if DEBUG
        private void Debug(object sender, ElapsedEventArgs e)
        {
            GC.Collect(); 
            Tuple<Action, long>[] queuedTasks;
            long nTaken;
            long nRunning;
            long maxN;
            InfernoTask[] currentTasks;
            lock (_LockObject)
            {
                nTaken = _NTaken;
                nRunning = _NRunning;
                maxN = _MaxN;
                queuedTasks = _taskQueue.ToArray();
                currentTasks = _CurrentRunningTasks.ToArray();
            }
            if (currentTasks.Any()) {
            
            }
        }
#endif
    }
}
