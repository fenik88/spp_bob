using System;
using System.Collections.Generic;
using MyTestFramework.Runner;

namespace SampleProject.Tests
{
    /// <summary>
    /// Разделяемый контекст — имитация дорогостоящего ресурса (подключение к БД и т.п.),
    /// который создаётся один раз и используется несколькими тестовыми классами.
    /// </summary>
    public class DatabaseSharedContext : ISharedContext
    {
        public List<string> SharedData { get; private set; }
        public bool IsInitialized { get; private set; }
        public int AccessCount { get; set; }

        public void Initialize()
        {
            SharedData = new List<string> { "record1", "record2", "record3" };
            IsInitialized = true;
            AccessCount = 0;
            Console.WriteLine("  [SharedContext] DatabaseSharedContext инициализирован.");
        }

        public void Dispose()
        {
            SharedData?.Clear();
            IsInitialized = false;
            Console.WriteLine($"  [SharedContext] DatabaseSharedContext освобождён (обращений: {AccessCount}).");
        }
    }
}
