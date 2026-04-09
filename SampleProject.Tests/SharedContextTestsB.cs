using System;
using MyTestFramework.Attributes;
using MyTestFramework.Assertions;
using MyTestFramework.Runner;

namespace SampleProject.Tests
{
    /// <summary>
    /// Второй тестовый класс, использующий тот же разделяемый контекст "DatabaseCollection".
    /// Демонстрирует, что контекст создаётся один раз и передаётся обоим классам.
    /// </summary>
    [TestClass]
    [SharedContext("DatabaseCollection")]
    public class SharedContextTestsB
    {
        private readonly DatabaseSharedContext _context;

        public SharedContextTestsB(ISharedContext context)
        {
            _context = (DatabaseSharedContext)context;
        }

        [TestMethod]
        [TestMethodInfo("SharedContext B: контекст не null")]
        public void Context_IsNotNull()
        {
            _context.AccessCount++;
            Assert.IsNotNull(_context);
        }

        [TestMethod]
        [TestMethodInfo("SharedContext B: данные содержат record3")]
        public void Context_ContainsRecord3()
        {
            _context.AccessCount++;
            Assert.CollectionContains("record3", _context.SharedData);
        }

        [TestMethod]
        public void Context_DataIsNotEmpty()
        {
            _context.AccessCount++;
            Assert.IsNotEmpty(_context.SharedData);
        }
    }
}
