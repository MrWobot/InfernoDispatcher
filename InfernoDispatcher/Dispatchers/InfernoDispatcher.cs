using InfernoDispatcher.Tasks;
using System.Diagnostics;
using System.Timers;
using Timer = System.Timers.Timer;
namespace InfernoDispatcher.Dispatchers
{
    public sealed class InfernoDispatcher : DispatcherBase
    {
#if DEBUG
        private Timer _TimerDebug;
#endif
        private int _NDegreesParallelism;
        private int? _MaxTaskQueueSize;
        private readonly object _LockObject = new object();
        private readonly HashSet<Thread> _Threads = new HashSet<Thread>();
        private readonly LinkedList<Tuple<InfernoTask, object[]?>> _TasksWaitingToBeRun = new LinkedList<Tuple<InfernoTask, object[]?>>();
        internal InfernoDispatcher(
            int nDegreesParallelism, int? maxTaskQueueSize, Action<Exception>? handleUncaughtException
            ) : base(handleUncaughtException)
        {
            throw new Exception("WARNING, DO NOT USE FOR NOW, ISSUE FOUND MAY NOT BE FIXED YET, USE NATIVE");
            _NDegreesParallelism = nDegreesParallelism;
            _MaxTaskQueueSize = maxTaskQueueSize;
            if (nDegreesParallelism <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(nDegreesParallelism), "Degrees of parallelism must be greater than zero.");
            }
#if DEBUG
            _TimerDebug = new Timer(30000);
            _TimerDebug.Elapsed += Debug;
            _TimerDebug.AutoReset = true;
            _TimerDebug.Enabled = true;
            _TimerDebug.Start();
#endif
        }
        public override void Run(InfernoTask task, object[]? arguments)
        {
            lock (_LockObject)
            {
                if (task.Tag != null && task.Tag.Contains("debug"))
                {
                    Console.WriteLine(" Run(InfernoTask task, object[]? arguments) on " + task.Tag);
                }
                if (_Threads.Count >= _NDegreesParallelism)
                {
                    if (_MaxTaskQueueSize != null && _TasksWaitingToBeRun.Count > (int)_MaxTaskQueueSize)
                    {
                        throw new Exception($"Maximum task queue size of {_MaxTaskQueueSize} exceeded");
                    }
                    if (task.Tag != null && task.Tag.Contains("debug"))
                    {
                        Console.WriteLine("_TasksWaitingToBeRun.AddLast(task) on" + task.Tag);
                    }
                    _TasksWaitingToBeRun.AddLast(new Tuple<InfernoTask, object[]?>(task, arguments));
                    return;
                }
                SpinUpNewThread(task, arguments);
            }
        }
        private void SpinUpNewThread(InfernoTask task, object[]? arguments)
        {
            if (task == null) return;
            Thread? thread = null;
            thread = new Thread(() =>
            {
                while (true)
                {
                    try
                    {
                        if (!task!.Cancelled)
                        {
                            try
                            {
                                task.Run(arguments);
                            }
                            catch (Exception ex)
                            {
                                //$"Should not be handling any errors here, should be handled within {nameof(task)}.{nameof(task.Run)}: {ex.StackTrace}"
                                _HandleUncaughtException?.Invoke(ex);
                            }
                        }
                        lock (_LockObject)
                        {
                            var taskAndArguments = TakeTaskNoLock();
                            if (taskAndArguments == null)
                            {
                                _Threads.Remove(thread!);
                                return;
                            }
                            task = taskAndArguments.Item1;
                            arguments = taskAndArguments.Item2;
                        }
                    }
                    catch (Exception exShouldntHappen)
                    {
                        Console.WriteLine(exShouldntHappen);
                        _HandleUncaughtException?.Invoke(exShouldntHappen);
                    }
                }
            });
            _Threads.Add(thread);
            thread.Start();
        }
        private Tuple<InfernoTask, object[]?>? TakeTaskNoLock()
        {
            var node = _TasksWaitingToBeRun.First;
            if (node == null)
            {
                return null;
            }
            _TasksWaitingToBeRun.Remove(node);
            return node.Value;
        }
#if DEBUG
        private void Debug(object sender, ElapsedEventArgs e)
        {
            Thread[] threads;
            Tuple<InfernoTask, object[]?>[] tasksWaitingToBeRan;
            lock (_LockObject)
            {
                threads = _Threads.ToArray();
                tasksWaitingToBeRan = _TasksWaitingToBeRun.ToArray();
            }
        }
#endif
    }
}