using Core;
using InfernoDispatcher;
using InfernoDispatcher.Locking;

namespace InfernoDispatcherTests
{
    [TestFixture]
    public class InfernoFiniteResourceSemaphoreTests
    {
        [SetUp]
        public void Setup()
        {
            Dispatcher.InitializeWithNative((unhandled) => Console.WriteLine(unhandled));
        }

        [TearDown]
        public void TearDown()
        {
            Dispatcher.Dispose();
        }

        [Test, Timeout(1000)]
        public void Enter_DoesNotBlockMainThread()
        {
            var semaphore = new InfernoFiniteResourceSemaphore(5);
            CountdownLatch countdownLatch = new CountdownLatch();
            semaphore.Enter(1, () => {
                countdownLatch.Wait();
            });
            Assert.IsTrue(true);
            countdownLatch.Signal();
        }
        [Test]
        public void Enter_SingleTask_ShouldExecuteImmediatelyIfResourcesAvailable()
        {
            // Arrange
            var semaphore = new InfernoFiniteResourceSemaphore(5);
            var taskExecuted = false;
            Action task = () => taskExecuted = true;
            semaphore.Enter(5, task).Wait();
            Assert.IsTrue(taskExecuted);
        }
        [Test]
        public void Enter_SingleTask_ShouldExecuteImmediatelyIfOnlyTaskEvenIfResourcesNotAvailable()
        {
            // Arrange
            var semaphore = new InfernoFiniteResourceSemaphore(3);
            var taskExecuted = false;
            Action task = () => taskExecuted = true;
            semaphore.Enter(5, task).Wait();
            Assert.IsTrue(taskExecuted);
        }

        [Test]
        public void Enter_ShouldQueueTask()
        {
            var semaphore = new InfernoFiniteResourceSemaphore(5);
            CountdownLatch countdownLatch = new CountdownLatch();
            bool completed = false;
            object lockObject = new object();
            semaphore.Enter(4, () => {
                countdownLatch.Wait();
            });
            semaphore.Enter(3, () => {
                lock (lockObject)
                {
                    completed = true;
                }
            });
            Thread.Sleep(1000);
            lock (lockObject) {
                Assert.IsFalse(completed);
            }
            countdownLatch.Signal();
        }
        [Test]
        public void Enter_ExceedingMaxResources_ShouldRunWhenOnlyTask()
        {
            var semaphore = new InfernoFiniteResourceSemaphore(5);
            CountdownLatch countdownLatch = new CountdownLatch();
            bool completed = false;
            object lockObject = new object();
            semaphore.Enter(1, () => {
                countdownLatch.Wait();
            });
            semaphore.Enter(10, () => {
                lock (lockObject)
                {
                    completed = true;
                }
            });
            Thread.Sleep(1000);
            lock (lockObject)
            {
                Assert.IsFalse(completed);
            }
            countdownLatch.Signal();
            Thread.Sleep(1000);
            lock (lockObject)
            {
                Assert.IsTrue(completed);
            }
        }
        [Test]
        public void Enter_MultipleTasks_ShouldQueueAndExecuteSequentially()
        {
            var semaphore = new InfernoFiniteResourceSemaphore(5);
            CountdownLatch countdownLatch = new CountdownLatch();
            bool completed = false;
            object lockObject = new object();
            semaphore.Enter(4, () => {
                countdownLatch.Wait();
            });
            semaphore.Enter(3, () => {
                lock (lockObject)
                {
                    completed = true;
                }
            });
            Thread.Sleep(1000);
            lock (lockObject)
            {
                Assert.IsFalse(completed);
            }
            countdownLatch.Signal();
            Thread.Sleep(1000);
            lock (lockObject)
            {
                Assert.IsTrue(completed);
            }
        }
        [Test]
        public void Enter_ExceedingMaxResources_BlocksTillResourcesBecomeAvailable()
        {
            var semaphore = new InfernoFiniteResourceSemaphore(5);
            CountdownLatch countdownLatch = new CountdownLatch();
            CountdownLatch countdownLatch2 = new CountdownLatch();
            bool completed = false;
            bool completed2 = false;
            object lockObject = new object();
            semaphore.Enter(4, () => {
                countdownLatch.Wait();
            });
            semaphore.Enter(4, () => {
                lock (lockObject)
                {
                    completed = true;
                }
                countdownLatch2.Wait();
            });
            semaphore.Enter(4, () => {
                lock (lockObject)
                {
                    completed2 = true;
                }
            });
            Thread.Sleep(1000);
            lock (lockObject)
            {
                Assert.IsFalse(completed);
            }
            countdownLatch.Signal();
            Thread.Sleep(1000);
            lock (lockObject)
            {
                Assert.IsTrue(completed);
                Assert.IsFalse(completed2);
            }
            countdownLatch2.Signal();
            Thread.Sleep(1000);
            lock (lockObject)
            {
                Assert.IsTrue(completed2);
            }
        }


        [Test]
        public void Enter_TaskWithResult_ShouldReturnExpectedResult()
        {
            var semaphore = new InfernoFiniteResourceSemaphore(10);
            var taskExecuted = false;
            object result = semaphore.Enter(5, () => 20).Wait();
            Assert.AreEqual(result, 20);
        }

        [Test]
        public void Enter_TaskThrowsException_ShouldCatchAndFailTask()
        {
            var semaphore = new InfernoFiniteResourceSemaphore(10);
            var taskExecuted = false;
            var task = semaphore.Enter(5, () => throw new Exception("failed"));
            Assert.Throws<Exception>(() => task.Wait(), "failed");
            Assert.IsTrue(task.HasExceptions);
        }
        [Test]
        public void Enter_TaskThrowsException_ShouldRunPreceedingTask()
        {
            var semaphore = new InfernoFiniteResourceSemaphore(10);
            var taskExecuted = false;
            var task = semaphore.Enter(5, () =>
            {
                throw new Exception("failed");
                return;
            });
            object lockObject = new object();
            bool ranSecond = false;
            bool ranThird = false;
            var task2 = semaphore.Enter(10, () => { lock (lockObject) { ranSecond = true; } });
            var task3 = semaphore.Enter(10, () => { lock (lockObject) { ranThird = true; } });
            try
            {
                task.Wait();
            }
            catch { }
            task2.Wait();
            task3.Wait();
            lock (lockObject)
            {
                Assert.IsTrue(ranSecond);
                Assert.IsTrue(ranThird);
            }
        }
    }
}
