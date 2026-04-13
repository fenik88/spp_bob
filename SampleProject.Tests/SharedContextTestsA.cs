using System;
using MyTestFramework.Attributes;
using MyTestFramework.Assertions;
using MyTestFramework.Runner;

namespace SampleProject.Tests
{
    /// <summary>
    /// Первый тестовый класс, использующий разделяемый контекст "DatabaseCollection".
    /// </summary>
    [TestClass]
    [SharedContext("DatabaseCollection")]
    public class SharedContextTestsA
    {
        private readonly DatabaseSharedContext _context;

        public SharedContextTestsA(ISharedContext context)
        {
            _context = (DatabaseSharedContext)context;
        }

        [TestMethod]
        [TestMethodInfo("SharedContext: контекст инициализирован")]
        public void Context_IsInitialized()
        {
            _context.AccessCount++;
            Assert.IsTrue(_context.IsInitialized);
        }

        [TestMethod]
        [TestMethodInfo("SharedContext: данные содержат record1")]
        public void Context_ContainsRecord1()
        {
            _context.AccessCount++;
            Assert.CollectionContains("record1", _context.SharedData);
        }

        [TestMethod]
        public void Context_HasThreeRecords()
        {
            _context.AccessCount++;
            Assert.AreEqual(3, _context.SharedData.Count);
        }
    }
}
