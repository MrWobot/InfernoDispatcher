using System.Runtime.CompilerServices;
using System.Timers;
using Timer = System.Timers.Timer;
using System.Diagnostics;
using System.Linq;
namespace InfernoDispatcher.Tasks
{
    /*
    public static class LeakedTaskWatcher
    {
        private static int _DebugCount;
        public static int DebugCount { get {
                lock (_Pending) {
                    return _DebugCount;
                }
            }set
            {
                lock (_Pending)
                {
                    _DebugCount = value;
                }
            } }
        private class Info {
            public long AddedAt { get; }
            public StackTrace StackTrace{ get; }
            public InfernoTask Task { get; }
            public string StackTraceString { get {
                    return StackTrace.ToString();
                } }
            public Info(InfernoTask task, StackTrace stackTrace) {
                Task = task;
                StackTrace = stackTrace;
                AddedAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            }
        }
        private static readonly Dictionary<InfernoTask, Info> _Pending = new Dictionary<InfernoTask, Info>();
        private static Timer _Timer;
        public static void Watch(InfernoTask task) {
            lock (_Pending)
            {
                _Pending.Add(task, new Info(task, new StackTrace()));
            }
        }
        public static void Unwatch(InfernoTask task)
        {
            lock (_Pending)
            {
                _Pending.Remove(task);
            }
        }
        static LeakedTaskWatcher()
        {
#if DEBUG
            _Timer = new Timer(30000);
            _Timer.Elapsed += Check;
            _Timer.AutoReset = true;
            _Timer.Enabled = true;
            _Timer.Start();
#endif
        }
        private static void Check(object sender, ElapsedEventArgs e)
        {
            Info[] pendings; 
            Info[] roots;
            Info[] interestedIn;
            int debugCount;
            lock (_Pending) { 
                pendings = _Pending.Values.ToArray();
                roots = pendings
                    .Where(pending => pending.Task.Froms == null || !pending.Task.Froms.Where(from=>_Pending.ContainsKey(from)).Any())
                    .ToArray();
                debugCount = _DebugCount;
                interestedIn = pendings.Where(p => p.Task.Tag == "debug").ToArray();
            }
            Dictionary<Type, Info[]> mapTaskTypeToInfo = roots.GroupBy(r=>r.Task.GetType()).ToDictionary(r => r.First().Task.GetType(), r => r.ToArray());
            Func<Info[], IEnumerable<string>> toLines = (infos) => infos.OrderBy(r => r.AddedAt).SelectMany(p => new string[] { p.AddedAt.ToString(), "", p.StackTraceString, "", "", "" });
            string filePath = "C:\\repos\\snippets\\pendingtasks.txt";
            try
            {
                File.Delete(filePath);
            }
            catch { }
            File.WriteAllLines(filePath, toLines(pendings));
            string filePathRoots = "C:\\repos\\snippets\\pendingtaskRoots.txt";
            try
            {
                File.Delete(filePathRoots);
            }
            catch { }
            File.WriteAllLines(filePathRoots, toLines(roots));
            Info[] rans = pendings.Where(p => p.Task.CalledRun).ToArray();
        }
    }*/
}