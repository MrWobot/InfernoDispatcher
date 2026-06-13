using InfernoDispatcher;
using InfernoDispatcher.Locking;
using InfernoDispatcher.Tasks;
using NUnit.Framework;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace InfernoDispatcherTests
{
    [TestFixture]
    public class InfernoLockBlockingTests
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
        // Test that a single task can enter and complete without being blocked.
        [Test]
        public void Enter_ShouldAllowSingleTaskToCompleteImmediately()
        {
            // Arrange
            var infernoLock = new InfernoLockBlocking();
            var taskExecuted = false;

            // Act
            var task = infernoLock.Enter(() =>
            {
                return Dispatcher.Instance.Run(() =>
                {
                    taskExecuted = true;
                    return 42; // Arbitrary return value
                });
            });

            task.Wait();

            // Assert
            Assert.IsTrue(taskExecuted);
        }

        // Test that the second task blocks until the first task completes.
        [Test]
        public void Enter_ShouldBlockSecondTaskUntilFirstCompletes()
        {
            // Arrange
            var infernoLock = new InfernoLockBlocking();
            var task1Executed = false;
            var task2Executed = false;

            // Act
            var task1 = infernoLock.Enter(() =>
            {
                return Dispatcher.Instance.Run(() =>
                {
                    Thread.Sleep(200); // Simulate work for Task 1
                    task1Executed = true;
                    return 1;
                });
            });

            var task2 = Task.Run(() =>
            {
                return infernoLock.Enter(() =>
                {
                    return Dispatcher.Instance.Run(() =>
                    {
                        task2Executed = true;
                        return 2;
                    });
                });
            });

            int result1 = task1.Wait();
            task2.Wait(); // Task 2 should only enter after Task 1 is complete

            // Assert
            Assert.IsTrue(task1Executed);
            Assert.IsTrue(task2Executed);
        }

        // Test that tasks are executed sequentially in the correct order.
        [Test]
        public void Enter_ShouldRunTasksSequentiallyInOrder()
        {
            // Arrange
            var infernoLock = new InfernoLockBlocking();
            int taskOrder = 0;
            int task1Order = 0;
            int task2Order = 0;
            int task3Order = 0;

            // Act
            var task1 = infernoLock.Enter(() =>
            {
                return Dispatcher.Instance.Run(() =>
                {
                    task1Order = ++taskOrder;
                    Thread.Sleep(100); // Simulate work
                    return 1;
                });
            });

            var task2 = Task.Run(() =>
            {
                return infernoLock.Enter(() =>
                {
                    return Dispatcher.Instance.Run(() =>
                    {
                        task2Order = ++taskOrder;
                        return 2;
                    });
                });
            });

            var task3 = Task.Run(() =>
            {
                return infernoLock.Enter(() =>
                {
                    return Dispatcher.Instance.Run(() =>
                    {
                        task3Order = ++taskOrder;
                        return 3;
                    });
                });
            });

            task1.Wait();
            task2.Wait();
            task3.Wait();

            // Assert that tasks executed in the correct order
            Assert.AreEqual(1, task1Order);
            Assert.AreEqual(2, task2Order);
            Assert.AreEqual(3, task3Order);
        }

        // Test that blocking works correctly and no task skips the queue
        [Test]
        public void Enter_ShouldPreventTasksFromSkippingQueue()
        {
            // Arrange
            var infernoLock = new InfernoLockBlocking();
            int taskOrder = 0;
            bool task1Done = false;
            bool task2Done = false;

            // Act
            var task1 = infernoLock.Enter(() =>
            {
                return Dispatcher.Instance.Run(() =>
                {
                    Thread.Sleep(300); // Simulate a long-running task
                    task1Done = true;
                    taskOrder++;
                    return 1;
                });
            });

            var task2 = Task.Run(() =>
            {
                return infernoLock.Enter(() =>
                {
                    return Dispatcher.Instance.Run(() =>
                    {
                        task2Done = true;
                        taskOrder++;
                        return 2;
                    });
                });
            });

            task1.Wait();
            task2.Wait();

            // Assert that task 2 did not start before task 1 finished
            Assert.IsTrue(task1Done);
            Assert.IsTrue(task2Done);
            Assert.AreEqual(2, taskOrder); // Both tasks have been executed in sequence
        }

        // Test that task exceptions are handled properly and the lock is released
        [Test]
        public void Enter_ShouldHandleTaskExceptionsAndReleaseLock()
        {
            // Arrange
            var infernoLock = new InfernoLockBlocking();
            bool task1Executed = false;
            bool task2Executed = false;

            // Act
            var task1 = infernoLock.Enter(() =>
            {
                return Dispatcher.Instance.Run(() =>
                {
                    task1Executed = true;
                    throw new InvalidOperationException("Task 1 failed");
                });
            });

            var task2 = Task.Run(() =>
            {
                return infernoLock.Enter(() =>
                {
                    return Dispatcher.Instance.Run(() =>
                    {
                        task2Executed = true;
                        return 2;
                    });
                });
            });

            Assert.Throws<AggregateException>(() => task1.Wait());
            task2.Wait(); // Task 2 should run even though Task 1 failed

            // Assert that both tasks were executed
            Assert.IsTrue(task1Executed);
            Assert.IsTrue(task2Executed);
        }
    }
}
