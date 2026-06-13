using InfernoDispatcher;

namespace InfernoDispatcherTests
{
    [TestFixture]
    public class InfernoDispatcherJoinWaitNoExceptionTests
    {

        [SetUp]
        public void Setup()
        {
            Dispatcher.InitializeWithNative((unhandled) =>Console.WriteLine(unhandled));
        }

        [TearDown]
        public void TearDown()
        {
            Dispatcher.Dispose();
        }

        [Test, Timeout(2000)]
        public void InvernoTaskNoResult_Then_BeforeWait()
        {
            object lockObject = new object();
            bool calledFirstCallback = false;
            bool calledSecondCallback = false;
            var task = Dispatcher.Instance.Run(() =>
            {
                lock (lockObject)
                {
                    calledFirstCallback = true;
                }
            });
            var task2 = task.Then(() => {
                lock (lockObject)
                {
                    calledSecondCallback = true;
                }
            });
            Thread.Sleep(700);
            Assert.DoesNotThrow(() =>
            {
                task2.Wait();
            });
            lock (lockObject)
            {
                Assert.True(calledFirstCallback, "Did not call first callback");
                Assert.True(calledSecondCallback, "Did not call second callback");
            }
        }

        [Test, Timeout(2000)]
        public void InvernoTaskNoResult_Then_Then_BeforeWait()
        {
            object lockObject = new object();
                bool calledFirstCallback = false;
            bool calledSecondCallback = false;
            bool calledThirdCallback = false;
            var task = Dispatcher.Instance.Run(() =>
            {
                lock (lockObject)
                {
                    calledFirstCallback = true;
                }
            });
            var task2 = task.Then(() => {
                lock (lockObject)
                {
                    calledSecondCallback = true;
                }
            });
            var task3 = task.Then(() => {
                lock (lockObject)
                {
                    calledThirdCallback = true;
                }
            });
            Thread.Sleep(700);
            Assert.DoesNotThrow(() =>
            {
                task3.Wait();
            });
            lock (lockObject)
            {
                Assert.True(calledFirstCallback, "Did not call first callback");
                Assert.True(calledSecondCallback, "Did not call second callback");
            }
        }

        [Test, Timeout(2000)]
        public void InvernoTaskNoResult_MultipleWaitsSucceed_RunBeforeWait()
        {
            var task = Dispatcher.Instance.Run(() =>
            {

            });
            Thread.Sleep(700);
            task.Wait();
            task.Wait();
        }
        [Test, Timeout(2000)]
        public void InvernoTaskNoResult_WaitBlocksTillRan()
        {
            bool ran = false;
            object lockObject = new object();
            var task = Dispatcher.Instance.Run(() =>
            {
                Thread.Sleep(1000);
                lock (lockObject) {
                    ran = true;
                }
            });
            task.Wait();
            lock(lockObject) {
                Assert.False(!ran, "Wait ended before had ran");
            }
        }
        [Test, Timeout(2000)]
        public void InvernoTaskNoResult_Then_AfterWait()
        {
            object lockObject = new object();
            bool calledFirstCallback = false;
            bool calledSecondCallback = false;
            var task = Dispatcher.Instance.Run(() =>
            {
                Thread.Sleep(700);
                lock (lockObject)
                {
                    calledFirstCallback = true;
                }
            });
            var task2 = task.Then(() => {
                lock (lockObject)
                {
                    calledSecondCallback = true;
                }
            });
            Assert.DoesNotThrow(() =>
            {
                task2.Wait();
            });
            lock (lockObject)
            {
                Assert.True(calledFirstCallback, "Did not call first callback");
                Assert.True(calledSecondCallback, "Did not call second callback");
            }
        }

        [Test, Timeout(2000)]
        public void InvernoTaskNoResult_Then_Then_AfterWait()
        {
            object lockObject = new object();
            bool calledFirstCallback = false;
            bool calledSecondCallback = false;
            bool calledThirdCallback = false;
            var task = Dispatcher.Instance.Run(() =>
            {
                Thread.Sleep(1000);
                lock (lockObject)
                {
                    calledFirstCallback = true;
                }
            });
            var task2 = task.Then(() => {
                lock (lockObject)
                {
                    calledSecondCallback = true;
                }
            });
            var task3 = task.Then(() => {
                lock (lockObject)
                {
                    calledThirdCallback = true;
                }
            });
            Assert.DoesNotThrow(() =>
            {
                task3.Wait();
            });
            lock (lockObject)
            {
                Assert.True(calledFirstCallback, "Did not call first callback");
                Assert.True(calledSecondCallback, "Did not call second callback");
            }
        }

        [Test, Timeout(2000)]
        public void InvernoTaskNoResult_MultipleWaitsSucceed_RunAfterWait()
        {
            var task = Dispatcher.Instance.Run(() =>
            {
                Thread.Sleep(1000);
            });
            task.Wait();
            task.Wait();
        }
    }
}
