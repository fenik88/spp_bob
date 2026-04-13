using System;
using System.Collections.Generic;
using MyTestFramework.Attributes;
using MyTestFramework.Assertions;
using SampleProject;

namespace SampleProject.Tests
{
    /// <summary>
    /// Тесты StringService — демонстрация lifecycle-методов (BeforeAll, AfterAll, BeforeEach, AfterEach),
    /// а также проверок коллекций.
    /// </summary>
    [TestClass]
    public class StringServiceTests
    {
        private StringService _service;
        private static int _testCounter = 0;

        [BeforeAll]
        public void ClassSetup()
        {
            _testCounter = 0;
            Console.WriteLine("  [StringServiceTests] BeforeAll: инициализация класса");
        }

        [AfterAll]
        public void ClassTeardown()
        {
            Console.WriteLine($"  [StringServiceTests] AfterAll: завершение ({_testCounter} тестов выполнено)");
        }

        [BeforeEach]
        public void Setup()
        {
            _service = new StringService();
            _testCounter++;
        }

        [AfterEach]
        public void Teardown()
        {
            _service.Clear();
        }

        // --- IsNotNull ---
        [TestMethod]
        public void Add_ValidItem_ServiceNotNull()
        {
            Assert.IsNotNull(_service);
        }

        // --- CollectionContains ---
        [TestMethod]
        public void Add_Item_ContainsIt()
        {
            _service.Add("hello");
            Assert.CollectionContains("hello", _service.GetAll());
        }

        // --- IsEmpty ---
        [TestMethod]
        public void NewService_IsEmpty()
        {
            Assert.IsEmpty(_service.GetAll());
        }

        // --- IsNotEmpty ---
        [TestMethod]
        public void AfterAdd_IsNotEmpty()
        {
            _service.Add("item1");
            Assert.IsNotEmpty(_service.GetAll());
        }

        // --- AreEqual (Count) ---
        [TestMethod]
        public void Add_ThreeItems_CountIsThree()
        {
            _service.Add("a");
            _service.Add("b");
            _service.Add("c");
            Assert.AreEqual(3, _service.Count);
        }

        // --- Contains (строка) ---
        [TestMethod]
        [TestMethodInfo("Конкатенация содержит элемент")]
        public void Concatenate_ContainsAllItems()
        {
            _service.Add("foo");
            _service.Add("bar");
            var result = _service.Concatenate("; ");
            Assert.Contains("foo", result);
            Assert.Contains("bar", result);
        }

        // --- Throws (пустая строка) ---
        [TestMethod]
        public void Add_EmptyString_ThrowsArgumentException()
        {
            Assert.Throws<ArgumentException>(() => _service.Add(""));
        }

        // --- Throws (индекс за пределами) ---
        [TestMethod]
        public void GetByIndex_OutOfRange_ThrowsException()
        {
            Assert.Throws<IndexOutOfRangeException>(() => _service.GetByIndex(5));
        }

        // --- IsNull ---
        [TestMethod]
        public void Search_NoResults_ReturnsEmptyList()
        {
            _service.Add("apple");
            var results = _service.Search("xyz");
            Assert.IsEmpty(results);
        }

        // --- Параметризованный поиск ---
        [TestMethod]
        [TestCase("hello world", "hello", true)]
        [TestCase("hello world", "xyz", false)]
        public void Search_ReturnsCorrectResult(string item, string query, bool shouldFind)
        {
            _service.Add(item);
            var results = _service.Search(query);
            if (shouldFind)
                Assert.IsNotEmpty(results);
            else
                Assert.IsEmpty(results);
        }
    }
}
