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
    public class InfernoLockNonBlockingTests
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
        // Test that a single task can be run immediately without waiting
        [Test]
        public void Enter_ShouldRunSingleTaskImmediately()
        {
            // Arrange
            var infernoLock = new InfernoLockNonBlocking();
            var taskExecuted = false;

            var task = infernoLock.EnterTask(() =>
            {
                return Dispatcher.Instance.Run(() =>
                {
                    taskExecuted = true;
                    return 42; // Arbitrary result
                });
            });
            var result = task.Wait(); // Wait for the task to complete

            // Assert
            Assert.IsTrue(taskExecuted);
            Assert.AreEqual(42, result);
        }

        // Test that the second task waits for the first task to complete
        [Test]
        public void Enter_ShouldQueueSecondTaskUntilFirstCompletes()
        {
            // Arrange
            var infernoLock = new InfernoLockNonBlocking();
            bool task1Executed = false;
            bool task2Executed = false;

            // Act
            var task1 = infernoLock.EnterTask(() =>
            {
                return Dispatcher.Instance.Run(() =>
                {
                    Thread.Sleep(200); // Simulate longer work
                    task1Executed = true;
                    return 1;
                });
            });

            var task2 = infernoLock.EnterTask(() =>
            {
                return Dispatcher.Instance.Run(() =>
                {
                    task2Executed = true;
                    return 2;
                });
            });

            var result1 = task1.Wait(); // Wait for task 1 to complete
            var result2 = task2.Wait(); // Wait for task 2 to complete

            // Assert
            Assert.IsTrue(task1Executed);
            Assert.IsTrue(task2Executed);
            Assert.AreEqual(1, result1);
            Assert.AreEqual(2, result2);
        }

        // Test that tasks are executed sequentially in order when queued
        [Test]
        public void Enter_ShouldRunTasksSequentially()
        {
            // Arrange
            var infernoLock = new InfernoLockNonBlocking();
            int taskOrder = 0;
            int task1Order = 0;
            int task2Order = 0;
            int task3Order = 0;

            // Act
            var task1 = infernoLock.EnterTask(() =>
            {
                return Dispatcher.Instance.Run(() =>
                {
                    task1Order = ++taskOrder;
                    Thread.Sleep(100); // Simulate work
                    return 1;
                });
            });

            var task2 = infernoLock.EnterTask(() =>
            {
                return Dispatcher.Instance.Run(() =>
                {
                    task2Order = ++taskOrder;
                    return 2;
                });
            });

            var task3 = infernoLock.EnterTask(() =>
            {
                return Dispatcher.Instance.Run(() =>
                {
                    task3Order = ++taskOrder;
                    return 3;
                });
            });

            task1.Wait();
            task2.Wait();
            task3.Wait();

            // Assert that tasks were executed in the correct order
            Assert.AreEqual(1, task1Order);
            Assert.AreEqual(2, task2Order);
            Assert.AreEqual(3, task3Order);
        }

        // Test that exceptions in tasks are handled and do not block subsequent tasks
        [Test]
        public void Enter_ShouldHandleTaskExceptionsAndContinueWithNextTask()
        {
            // Arrange
            var infernoLock = new InfernoLockNonBlocking();
            bool task1Executed = false;
            bool task2Executed = false;

            // Act
            var task1 = infernoLock.EnterTask(() =>
            {
                return Dispatcher.Instance.Run(() =>
                {
                    task1Executed = true;
                    throw new InvalidOperationException("Task 1 failed");
                    return 0;
                });
            });

            var task2 = infernoLock.EnterTask(() =>
            {
                return Dispatcher.Instance.Run(() =>
                {
                    task2Executed = true;
                    return 2;
                });
            });

            Assert.Throws<AggregateException>(() => task1.Wait());
            var result = task2.Wait(); // Task 2 should run even after Task 1 failed

            // Assert that Task 2 was executed after Task 1 failed
            Assert.IsTrue(task1Executed);
            Assert.IsTrue(task2Executed);
            Assert.AreEqual(2, result);
        }

        // Test that when the lock is free, the next task is run immediately
        [Test]
        public void Enter_ShouldRunNextTaskImmediatelyWhenLockBecomesFree()
        {
            // Arrange
            var infernoLock = new InfernoLockNonBlocking();
            bool task1Executed = false;
            bool task2Executed = false;

            // Act
            var task1 = infernoLock.EnterTask(() =>
            {
                return Dispatcher.Instance.Run(() =>
                {
                    task1Executed = true;
                    Thread.Sleep(300); // Simulate a long-running task
                    return 1;
                });
            });

            var task2 = 
                 infernoLock.EnterTask(() =>
                {
                    return Dispatcher.Instance.Run(() =>
                    {
                        task2Executed = true;
                        return 2;
                    });
                });

            var result1 = task1.Wait();
            var result2 = task2.Wait();

            // Assert
            Assert.IsTrue(task1Executed);
            Assert.IsTrue(task2Executed);
            Assert.AreEqual(2, result2);
        }
    }
}
