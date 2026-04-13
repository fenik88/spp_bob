using System;
using System.Threading;
using MyTestFramework.Attributes;
using MyTestFramework.Assertions;

namespace SampleProject.Tests
{
    /// <summary>
    /// Демонстрация пропуска тестов (Skip) и тайм-аутов (Timeout).
    /// </summary>
    [TestClass]
    public class SkipAndTimeoutTests
    {
        // --- Skip без причины ---
        [TestMethod]
        [Skip]
        public void SkippedTest_NоReason()
        {
            Assert.Fail("Этот тест не должен выполняться");
        }

        // --- Skip с причиной ---
        [TestMethod]
        [Skip("Функционал ещё не реализован")]
        public void SkippedTest_WithReason()
        {
            Assert.Fail("Этот тест не должен выполняться");
        }

        // --- Тайм-аут: тест укладывается ---
        [TestMethod]
        [Timeout(2000)]
        public void FastTest_WithinTimeout()
        {
            Thread.Sleep(50);
            Assert.IsTrue(true);
        }

        // --- Тайм-аут: тест НЕ укладывается ---
        [TestMethod]
        [Timeout(100)]
        [TestMethodInfo("Медленный тест — превышение тайм-аута")]
        public void SlowTest_ExceedsTimeout()
        {
            Thread.Sleep(5000);
            Assert.IsTrue(true);
        }
    }
}
