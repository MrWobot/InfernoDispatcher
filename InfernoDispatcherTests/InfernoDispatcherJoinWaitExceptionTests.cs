using NUnit.Framework;
using System;
using System.Threading;
using InfernoDispatcher;
using InfernoDispatcher.Tasks;

namespace InfernoDispatcherTests
{
    [TestFixture]
    public class InfernoDispatcherJoinWaitExceptionTests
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

        [Test]
        public void InvernoTaskNoResult_Then_WaitAfterThrown()
        {
            var task = Dispatcher.Instance.Run(() =>
            {
                throw new Exception("Task failed");
            });
            Thread.Sleep(700);
            Assert.Throws<Exception>(() =>
            {
                task.Wait();
            });
        }
        [Test]
        public void InvernoTaskNoReturn_Then_Then_WaitAfterThrown()
        {
            var task = Dispatcher.Instance.Run(() =>
            {
                throw new Exception("Task failed");
            });
            var task2 = task.Then(() => { });
            Thread.Sleep(700);
            Assert.Throws<Exception>(() =>
            {
                task2.Wait();
            });
            InfernoTaskNoResult? subsequentTask = null;
            Assert.DoesNotThrow(() => {
                subsequentTask = task2.Then(() => { });
            });
            Assert.Throws<Exception>(() => {
                subsequentTask!.Wait();
            });
        }
        [Test]
        public void InvernoTaskNoReturn_ThrowsExceptionOnWait_ExceptionThrownBeforeWait()
        {
            // Arrange
            var completedTask = Dispatcher.Instance.Run(() => { throw new Exception("Test"); });
            Thread.Sleep(1000);

            // Assert: Trying to wait on an already completed task should throw an exception or handle appropriately
            Assert.Throws<Exception>(() =>
            {
                completedTask.Wait();  // Trying to wait again should throw
            });
            InfernoTaskNoResult? subsequentTask = null;
            Assert.DoesNotThrow(() => {
                subsequentTask = completedTask.Then(() => { });
            });
            Assert.Throws<Exception>(() => {
                subsequentTask!.Wait();
            });
        }

        // Test 2: Verify Wait can handle the scenario when called before task completion
        [Test]
        public void InvernoTaskNoReturn_ThrowsExceptionOnWait_ExceptionThrownAfterWait()
        {
            var completedTask = Dispatcher.Instance.Run(() => {
                Thread.Sleep(1000);
                throw new Exception("Test");
            });

            // Assert: Trying to wait on an already completed task should throw an exception or handle appropriately
            Assert.Throws<Exception>(() =>
            {
                completedTask.Wait();  // Trying to wait again should throw
            });
            InfernoTaskNoResult? subsequentTask = null;
            Assert.DoesNotThrow(() => {
                subsequentTask = completedTask.Then(() => { });
            });
            Assert.Throws<Exception>(() => {
                subsequentTask!.Wait();
            });
        }
        [Test]
        public void InvernoTaskNoReturn_Join_ShouldThrowExceptionFromAnyTask_WaitBeforeThrown()
        {
            var task1 = Dispatcher.Instance.Run(() => { });
            var task2 = Dispatcher.Instance.Run(() => { });
            var task3 = Dispatcher.Instance.Run(() =>
            {
                Thread.Sleep(700);  // Task 3: Fails after 700ms
                throw new Exception("Task 3 failed");
            });
            var finalTask = InfernoTask.Join(task1, task2, task3);
            Assert.Throws<Exception>(() =>
            {
                finalTask.Wait();
            });
            InfernoTaskNoResult? subsequentTask = null;
            Assert.DoesNotThrow(() => {
                subsequentTask = finalTask.Then(() => { 
                
                });
            });
            Assert.Throws<Exception>(() => {
                subsequentTask!.Wait();
            });
        }
        [Test]
        public void InvernoTaskNoReturn_Join_ShouldThrowExceptionFromAnyTask_WaitAfterThrown()
        {
            var task1 = Dispatcher.Instance.Run(() => { });
            var task2 = Dispatcher.Instance.Run(() => { });
            var task3 = Dispatcher.Instance.Run(() =>
            {
                throw new Exception("Task 3 failed");
            });
            var finalTask = InfernoTask.Join(task1, task2, task3);
            Thread.Sleep(700);
            Assert.Throws<Exception>(() =>
            {
                finalTask.Wait();
            });
            InfernoTaskNoResult? subsequentTask = null;
            Assert.DoesNotThrow(() => {
                subsequentTask = finalTask.Then(() => { });
            });
            Assert.Throws<Exception>(() => {
                subsequentTask!.Wait();
            });
        }
        [Test]
        public void InvernoTaskWithResult_Then_WaitAfterThrown()
        {
            var task = Dispatcher.Instance.Run(() =>
            {
                throw new Exception("Task failed");
                return 1;
            });
            Thread.Sleep(700);
            Assert.Throws<Exception>(() =>
            {
                task.Wait();
            });
        }
        [Test]
        public void InvernoTaskWithResult_Then_Then_WaitAfterThrown()
        {
            var task = Dispatcher.Instance.Run(() =>
            {
                throw new Exception("Task failed");
                return 1;
            });
            var task2 = task.Then(() => { });
            Thread.Sleep(700);
            Assert.Throws<Exception>(() =>
            {
                task2.Wait();
            });
            InfernoTaskNoResult? subsequentTask = null;
            Assert.DoesNotThrow(() => {
                subsequentTask = task2.Then(() => { });
            });
            Assert.Throws<Exception>(() => {
                subsequentTask!.Wait();
            });
        }
        [Test]
        public void InvernoTaskWithResult_ThrowsExceptionOnWait_ExceptionThrownBeforeWait()
        {
            // Arrange
            var completedTask = Dispatcher.Instance.Run(() => { 
                throw new Exception("Test");
                return 1;
            });
            Thread.Sleep(1000);

            // Assert: Trying to wait on an already completed task should throw an exception or handle appropriately
            Assert.Throws<Exception>(() =>
            {
                completedTask.Wait();  // Trying to wait again should throw
            });
            InfernoTaskNoResult? subsequentTask = null;
            Assert.DoesNotThrow(() => {
                subsequentTask = completedTask.Then(() => { });
            });
            Assert.Throws<Exception>(() => {
                subsequentTask!.Wait();
            });
        }

        // Test 2: Verify Wait can handle the scenario when called before task completion
        [Test]
        public void InvernoTaskWithResult_ThrowsExceptionOnWait_ExceptionThrownAfterWait()
        {
            var completedTask = Dispatcher.Instance.Run(() => {
                Thread.Sleep(1000);
                throw new Exception("Test");
                return 1;
            });

            // Assert: Trying to wait on an already completed task should throw an exception or handle appropriately
            Assert.Throws<Exception>(() =>
            {
                completedTask.Wait();  // Trying to wait again should throw
            });
            InfernoTaskNoResult? subsequentTask = null;
            Assert.DoesNotThrow(() => {
                subsequentTask = completedTask.Then(() => { });
            });
            Assert.Throws<Exception>(() => {
                subsequentTask!.Wait();
            });
        }
        [Test]
        public void InvernoTaskWithResult_Join_2Tasks_ShouldThrowExceptionFromAnyTask_WaitBeforeThrown()
        {
            var task1 = Dispatcher.Instance.Run(() => 1);
            var task2 = Dispatcher.Instance.Run(() =>
            {
                throw new Exception("Task 3 failed");
                return 3;
            });
            var finalTask = task1.Join(task2, (a, b) =>
            {
                return a + b;
            });
            Assert.Throws<Exception>(() =>
            {
                finalTask.Wait();
            });
            InfernoTaskNoResult? subsequentTask = null;
            Assert.DoesNotThrow(() => {
                subsequentTask = finalTask.Then(() => { });
            });
            Assert.Throws<Exception>(() => {
                subsequentTask!.Wait();
            });
        }
        [Test]
        public void InvernoTaskWithResult_Join_3Tasks_ShouldThrowExceptionFromAnyTask_WaitBeforeThrown()
        {
            var task1 = Dispatcher.Instance.Run(() => 1);
            var task2 = Dispatcher.Instance.Run(() => 2);
            var task3 = Dispatcher.Instance.Run(() =>
            {
                throw new Exception("Task 3 failed");
                return 3;
            });
            var finalTask = task1.Join(task2, task3, (a, b, c) =>
            {
                return a + b + c;
            });
            Assert.Throws<Exception>(() =>
            {
                finalTask.Wait();
            });
            InfernoTaskNoResult? subsequentTask = null;
            Assert.DoesNotThrow(() => {
                subsequentTask = finalTask.Then(() => { });
            });
            Assert.Throws<Exception>(() => {
                subsequentTask!.Wait();
            });
        }
        [Test]
        public void InvernoTaskWithResult_Join_4Tasks_ShouldThrowExceptionFromAnyTask_WaitBeforeThrown()
        {
            var task1 = Dispatcher.Instance.Run(() => 1);
            var task2 = Dispatcher.Instance.Run(() => 2);
            var task3 = Dispatcher.Instance.Run(() => 3);
            var task4 = Dispatcher.Instance.Run(() =>
            {
                throw new Exception("Task 3 failed");
                return 3;
            });
            var finalTask = task1.Join(task2, task3, task4 , (a, b, c, d) =>
            {
                return a + b + c +d;
            });
            Assert.Throws<Exception>(() =>
            {
                finalTask.Wait();
            });
            InfernoTaskNoResult? subsequentTask = null;
            Assert.DoesNotThrow(() => {
                subsequentTask = finalTask.Then(() => { });
            });
            Assert.Throws<Exception>(() => {
                subsequentTask!.Wait();
            });
        }
        [Test]
        public void InvernoTaskWithResult_Join_ShouldThrowExceptionFromAnyTask_WaitAfterThrown()
        {
            var task1 = Dispatcher.Instance.Run(() => 1);
            var task2 = Dispatcher.Instance.Run(() => 2);
            var task3 = Dispatcher.Instance.Run(() =>
            {
                throw new Exception("Task 3 failed");
                return 3;
            });
            var finalTask = task1.Join(task2, task3, (a, b, c) =>
            {
                return a + b + c;
            });
            Thread.Sleep(700);
            Assert.Throws<Exception>(() =>
            {
                finalTask.Wait();
            });
            InfernoTaskNoResult? subsequentTask = null;
            Assert.DoesNotThrow(() => {
                subsequentTask = finalTask.Then(() => { });
            });
            Assert.Throws<Exception>(() => {
                subsequentTask!.Wait();
            });
        }

    }
}
