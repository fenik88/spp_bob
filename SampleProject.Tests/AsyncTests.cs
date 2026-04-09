using System;
using System.Threading.Tasks;
using MyTestFramework.Attributes;
using MyTestFramework.Assertions;
using SampleProject;

namespace SampleProject.Tests
{
    /// <summary>
    /// Тесты асинхронных методов — демонстрация поддержки async/await.
    /// </summary>
    [TestClassInfo("Async тесты", Author = "Student")]
    public class AsyncTests
    {
        private AsyncDataService _service;

        [BeforeEach]
        public void Setup()
        {
            _service = new AsyncDataService();
        }

        // --- Async AreEqual ---
        [TestMethod]
        [TestMethodInfo("Асинхронная сумма 3+7=10")]
        public async Task GetSumAsync_ThreePlusSeven_ReturnsTen()
        {
            var result = await _service.GetSumAsync(3, 7);
            Assert.AreEqual(10, result);
        }

        // --- Async Contains ---
        [TestMethod]
        public async Task ToUpperAsync_ReturnsUpperCase()
        {
            var result = await _service.ToUpperAsync("hello");
            Assert.AreEqual("HELLO", result);
        }

        // --- Async ThrowsAsync ---
        [TestMethod]
        public async Task DivideAsync_ByZero_ThrowsException()
        {
            await Assert.ThrowsAsync<DivideByZeroException>(
                () => _service.DivideAsync(10, 0)
            );
        }

        // --- Async ThrowsAsync (ArgumentNullException) ---
        [TestMethod]
        public async Task ToUpperAsync_NullInput_ThrowsArgumentNull()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(
                () => _service.ToUpperAsync(null)
            );
        }

        // --- Async с проверкой результата ---
        [TestMethod]
        public async Task FetchDataAsync_ReturnsData()
        {
            var result = await _service.FetchDataAsync(50);
            Assert.AreEqual("data_loaded", result);
            Assert.IsNotNull(result);
        }

        // --- Тест с тайм-аутом (должен пройти) ---
        [TestMethod]
        [Timeout(3000)]
        public async Task FetchDataAsync_WithinTimeout_Passes()
        {
            var result = await _service.FetchDataAsync(100);
            Assert.AreEqual("data_loaded", result);
        }

        // --- Параметризованный async тест ---
        [TestMethod]
        [TestCase(1, 2, 3)]
        [TestCase(10, 20, 30)]
        [TestCase(-5, 5, 0)]
        public async Task GetSumAsync_Parametrized(int a, int b, int expected)
        {
            var result = await _service.GetSumAsync(a, b);
            Assert.AreEqual(expected, result);
        }
    }
}
