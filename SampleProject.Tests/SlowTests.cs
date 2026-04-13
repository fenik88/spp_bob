using System;
using System.Threading.Tasks;
using MyTestFramework.Assertions;
using MyTestFramework.Attributes;
using SampleProject;

namespace SampleProject.Tests
{
    /// <summary>
    /// Тесты с задержками — демонстрируют ускорение при параллельном запуске.
    /// [ParallelClass]   — класс запускается параллельно с другими классами.
    /// [ParallelMethods] — методы внутри класса тоже параллельны.
    /// </summary>
    [TestClassInfo("Медленные тесты БД (параллельные методы)", Author = "Student")]
    [ParallelClass]
    [ParallelMethods(4)]
    public class SlowDatabaseTests
    {
        private SlowService _service;

        [BeforeEach]
        public void Setup()
        {
            _service = new SlowService();
        }

        [TestMethod]
        [TestMethodInfo("QueryDatabase: id=1")]
        public void QueryDatabase_Id1_Returns10()
        {
            var result = _service.QueryDatabase(1);
            Assert.AreEqual(10, result);
        }

        [TestMethod]
        [TestMethodInfo("QueryDatabase: id=2")]
        public void QueryDatabase_Id2_Returns20()
        {
            var result = _service.QueryDatabase(2);
            Assert.AreEqual(20, result);
        }

        [TestMethod]
        [TestMethodInfo("QueryDatabase: id=5")]
        public void QueryDatabase_Id5_Returns50()
        {
            var result = _service.QueryDatabase(5);
            Assert.AreEqual(50, result);
        }

        [TestMethod]
        [TestMethodInfo("FetchFromApi: users")]
        public void FetchFromApi_Users_ReturnsResponse()
        {
            var result = _service.FetchFromApi("users");
            Assert.AreEqual("response_from_users", result);
        }

        [TestMethod]
        [TestMethodInfo("FetchFromApi: products")]
        public void FetchFromApi_Products_ReturnsResponse()
        {
            var result = _service.FetchFromApi("products");
            Assert.AreEqual("response_from_products", result);
        }

        [TestMethod]
        [TestMethodInfo("ProcessFile: .txt")]
        public void ProcessFile_Txt_ReturnsTrue()
        {
            var result = _service.ProcessFile("report.txt");
            Assert.IsTrue(result);
        }

        [TestMethod]
        [TestMethodInfo("ProcessFile: .pdf")]
        public void ProcessFile_Pdf_ReturnsFalse()
        {
            var result = _service.ProcessFile("report.pdf");
            Assert.IsFalse(result);
        }
    }

    /// <summary>
    /// Асинхронные медленные тесты — демонстрация параллелизма с async.
    /// </summary>
    [TestClassInfo("Медленные async тесты (параллельный класс)", Author = "Student")]
    [ParallelClass]
    [ParallelMethods(3)]
    public class SlowAsyncTests
    {
        private SlowService _service;

        [BeforeEach]
        public void Setup()
        {
            _service = new SlowService();
        }

        [TestMethod]
        [TestMethodInfo("QueryDatabaseAsync: id=1")]
        public async Task QueryDatabaseAsync_Id1_Returns10()
        {
            var result = await _service.QueryDatabaseAsync(1);
            Assert.AreEqual(10, result);
        }

        [TestMethod]
        [TestMethodInfo("QueryDatabaseAsync: id=3")]
        public async Task QueryDatabaseAsync_Id3_Returns30()
        {
            var result = await _service.QueryDatabaseAsync(3);
            Assert.AreEqual(30, result);
        }

        [TestMethod]
        [TestMethodInfo("FetchFromApiAsync: orders")]
        public async Task FetchFromApiAsync_Orders_ReturnsResponse()
        {
            var result = await _service.FetchFromApiAsync("orders");
            Assert.AreEqual("response_from_orders", result);
        }

        [TestMethod]
        [TestMethodInfo("FetchFromApiAsync: reports")]
        public async Task FetchFromApiAsync_Reports_ReturnsResponse()
        {
            var result = await _service.FetchFromApiAsync("reports");
            Assert.AreEqual("response_from_reports", result);
        }

        // Тест с тайм-аутом, который ПРОХОДИТ
        [TestMethod]
        [TestMethodInfo("FetchFromApiAsync с тайм-аутом 500 мс (должен пройти)")]
        [Timeout(500)]
        public async Task FetchFromApiAsync_WithinTimeout_Passes()
        {
            var result = await _service.FetchFromApiAsync("health");
            Assert.IsNotNull(result);
        }

        // Тест с тайм-аутом, который ПРОВАЛИВАЕТСЯ — намеренно
        [TestMethod]
        [TestMethodInfo("QueryDatabaseAsync с тайм-аутом 100 мс (должен упасть)")]
        [Timeout(100)]
        public async Task QueryDatabaseAsync_ExceedsTimeout_Fails()
        {
            // QueryDatabaseAsync делает Task.Delay(200) — не уложится в 100 мс
            var result = await _service.QueryDatabaseAsync(1);
            Assert.AreEqual(10, result);
        }
    }
}
