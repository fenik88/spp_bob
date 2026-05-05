using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using CustomThreadPool;
using MyTestFramework.Attributes;
using MyTestFramework.Runner;

namespace TestRunner
{
    /// <summary>
    /// Точка входа.
    /// --mode=lr1   → ЛР1: последовательный запуск
    /// --mode=lr2   → ЛР2: параллельный запуск + сравнение
    /// --mode=lr3   → ЛР3: динамический пул потоков, неравномерная нагрузка
    /// --mode=lr4   → ЛР4: yield, события, фильтрация, Assert.That
    /// --mode=all   → всё подряд (по умолчанию)
    /// </summary>
    class Program
    {
        static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            string assemblyPath  = null;
            int maxParallelism   = Environment.ProcessorCount;
            string mode          = "all";

            foreach (var arg in args)
            {
                if (arg.StartsWith("--parallelism=", StringComparison.OrdinalIgnoreCase))
                {
                    if (int.TryParse(arg.Substring("--parallelism=".Length), out var mdop))
                        maxParallelism = mdop;
                }
                else if (arg.StartsWith("--mode=", StringComparison.OrdinalIgnoreCase))
                {
                    mode = arg.Substring("--mode=".Length).ToLower();
                }
                else if (!arg.StartsWith("--"))
                {
                    assemblyPath = arg;
                }
            }

            if (assemblyPath == null)
            {
                var baseDir = AppDomain.CurrentDomain.BaseDirectory;
                assemblyPath = Path.Combine(baseDir, "SampleProject.Tests.dll");
            }

            if (!File.Exists(assemblyPath))
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"  Ошибка: файл сборки не найден: {assemblyPath}");
                Console.ResetColor();
                return 1;
            }

            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine();
            Console.WriteLine("  ╔════════════════════════════════════════════════════════╗");
            Console.WriteLine("  ║    MyTestFramework v4 — ЛР1/ЛР2/ЛР3/ЛР4               ║");
            Console.WriteLine("  ╚════════════════════════════════════════════════════════╝");
            Console.ResetColor();
            Console.WriteLine($"  Режим: {mode.ToUpper()} | Ядер: {Environment.ProcessorCount} | MaxParallelism: {maxParallelism}");
            Console.WriteLine();

            switch (mode)
            {
                case "lr1": RunLr1(assemblyPath);                      break;
                case "lr2": RunLr2(assemblyPath, maxParallelism);      break;
                case "lr3": RunLr3(assemblyPath);                      break;
                case "lr4": RunLr4(assemblyPath);                      break;
                default:
                    RunLr1(assemblyPath);
                    RunLr2(assemblyPath, maxParallelism);
                    RunLr3(assemblyPath);
                    RunLr4(assemblyPath);
                    break;
            }

            return 0;
        }

        // ── ЛР1: последовательный запуск ─────────────────────────────────────

        static void RunLr1(string assemblyPath)
        {
            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine("══════════════════════════════════════════════════════════");
            Console.WriteLine("  ЛР1 — Последовательный запуск");
            Console.WriteLine("══════════════════════════════════════════════════════════");
            Console.ResetColor();

            var engine = new TestEngine();
            RegisterSharedContexts(engine, assemblyPath);
            var summary = engine.RunTestsFromAssembly(assemblyPath);
            ReportGenerator.PrintToConsole(summary, showThreadInfo: false);

            var ts = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            var dir = Path.GetDirectoryName(assemblyPath) ?? ".";
            ReportGenerator.SaveToFile(summary, Path.Combine(dir, $"lr1-results_{ts}.txt"));
        }

        // ── ЛР2: параллельный + сравнение ────────────────────────────────────

        static void RunLr2(string assemblyPath, int maxParallelism)
        {
            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine("══════════════════════════════════════════════════════════");
            Console.WriteLine("  ЛР2 — Параллельный запуск + сравнение");
            Console.WriteLine("══════════════════════════════════════════════════════════");
            Console.ResetColor();

            var seqEngine = new TestEngine();
            RegisterSharedContexts(seqEngine, assemblyPath);
            var seqSummary = seqEngine.RunTestsFromAssembly(assemblyPath);
            ReportGenerator.PrintToConsole(seqSummary, showThreadInfo: false);

            var parEngine = new ParallelTestEngine { MaxDegreeOfParallelism = maxParallelism };
            RegisterSharedContextsParallel(parEngine, assemblyPath);
            var parSummary = parEngine.RunTestsParallel(Assembly.LoadFrom(assemblyPath));
            ReportGenerator.PrintToConsole(parSummary, showThreadInfo: true);

            ReportGenerator.PrintComparison(seqSummary, parSummary);

            var ts  = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            var dir = Path.GetDirectoryName(assemblyPath) ?? ".";
            ReportGenerator.SaveToFile(seqSummary, Path.Combine(dir, $"lr2-seq_{ts}.txt"));
            ReportGenerator.SaveToFile(parSummary, Path.Combine(dir, $"lr2-par_{ts}.txt"), showThreadInfo: true);
            ReportGenerator.SaveComparisonToFile(seqSummary, parSummary, Path.Combine(dir, $"lr2-cmp_{ts}.txt"));
        }

        // ── ЛР3: динамический пул, неравномерная нагрузка ────────────────────

        static void RunLr3(string assemblyPath)
        {
            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine("══════════════════════════════════════════════════════════");
            Console.WriteLine("  ЛР3 — Собственный пул потоков с динамическим масштабированием");
            Console.WriteLine("══════════════════════════════════════════════════════════");
            Console.ResetColor();

            Console.WriteLine("  Конфигурация пула: min=2, max=8, idle=3000мс, scaleUp=3");
            Console.WriteLine();

            using var pool = new DynamicThreadPool(
                minThreads:    2,
                maxThreads:    8,
                idleTimeoutMs: 3000,
                scaleUpQueue:  3,
                watchdogMs:    2000,
                hangTimeoutMs: 8000);

            // Подключаем монитор (ЛР4 — события)
            var monitor = new ThreadPoolMonitor(pool);

            // ── Сценарий 1: одиночные подачи ─────────────────────────────────
            Console.ForegroundColor = ConsoleColor.DarkCyan;
            Console.WriteLine("  [Сценарий 1] Одиночные подачи (5 тестов с паузами)");
            Console.ResetColor();

            LoadSimulator.RunWithPool(
                assemblyPath, pool,
                filter: LoadSimulator.And(
                    LoadSimulator.ByCategory("Calculator"),
                    LoadSimulator.ByMaxPriority(1)),
                scenarioName: "Сценарий 1: одиночные подачи");

            Thread.Sleep(1000); // пауза — пул должен немного сжаться

            // ── Сценарий 2: пиковая нагрузка ─────────────────────────────────
            Console.ForegroundColor = ConsoleColor.DarkCyan;
            Console.WriteLine("  [Сценарий 2] Пиковая нагрузка (50+ тестов сразу)");
            Console.ResetColor();

            LoadSimulator.RunWithPool(
                assemblyPath, pool,
                filter: LoadSimulator.All,
                scenarioName: "Сценарий 2: пиковая нагрузка (50+ тестов)");

            Thread.Sleep(2000); // пауза — пул сжимается до минимума

            // ── Сценарий 3: бездействие ──────────────────────────────────────
            Console.ForegroundColor = ConsoleColor.DarkCyan;
            Console.WriteLine("  [Сценарий 3] Бездействие 4 сек → пул сжимается до min=2");
            Console.ResetColor();
            Console.WriteLine("  Ожидаем...");
            Thread.Sleep(4000); // idle timeout > 3000мс → потоки сверх минимума завершатся

            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine($"  Потоков после бездействия: {pool.ActiveThreadCount} (ожидается ≤ 2)");
            Console.ResetColor();

            // ── Сценарий 4: единичные подачи с интервалами ───────────────────
            Console.ForegroundColor = ConsoleColor.DarkCyan;
            Console.WriteLine("  [Сценарий 4] Единичные подачи с интервалами 500мс");
            Console.ResetColor();

            LoadSimulator.RunWithPool(
                assemblyPath, pool,
                filter: LoadSimulator.ByCategory("LoadTest"),
                scenarioName: "Сценарий 4: единичные подачи");

            // ── Итоговая статистика ───────────────────────────────────────────
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("\n  ── Итоговая статистика пула ─────────────────────────");
            Console.ResetColor();
            Console.WriteLine($"  Всего выполнено задач: {pool.TotalProcessed}");
            Console.WriteLine($"  Всего ошибок:          {pool.TotalErrors}");
            Console.WriteLine($"  Активных потоков:      {pool.ActiveThreadCount}");

            monitor.Detach();
        }

        // ── ЛР4: yield, события, фильтрация, Assert.That ─────────────────────

        static void RunLr4(string assemblyPath)
        {
            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine("══════════════════════════════════════════════════════════");
            Console.WriteLine("  ЛР4 — Фильтрация, события, yield, Assert.That");
            Console.WriteLine("══════════════════════════════════════════════════════════");
            Console.ResetColor();

            using var pool = new DynamicThreadPool(minThreads: 2, maxThreads: 6);
            var monitor = new ThreadPoolMonitor(pool);

            // ── Фильтр 1: только Priority=1 ──────────────────────────────────
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("\n  [Фильтр 1] Только тесты с Priority=1");
            Console.ResetColor();

            LoadSimulator.RunWithPool(
                assemblyPath, pool,
                filter: LoadSimulator.ByMaxPriority(1),
                scenarioName: "Фильтр: Priority ≤ 1");

            // ── Фильтр 2: только категория ExpressionTree (Assert.That) ──────
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("\n  [Фильтр 2] Только тесты Assert.That (ExpressionTree)");
            Console.ResetColor();

            LoadSimulator.RunWithPool(
                assemblyPath, pool,
                filter: LoadSimulator.ByCategory("ExpressionTree"),
                scenarioName: "Фильтр: ExpressionTree (Assert.That)");

            // ── Фильтр 3: автор = "Student" ───────────────────────────────────
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("\n  [Фильтр 3] Только тесты автора Student");
            Console.ResetColor();

            LoadSimulator.RunWithPool(
                assemblyPath, pool,
                filter: LoadSimulator.ByAuthor("Student"),
                scenarioName: "Фильтр: Author=Student");

            // ── Фильтр 4: комбинированный ─────────────────────────────────────
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("\n  [Фильтр 4] Calculator + Priority ≤ 2 + Author=Student");
            Console.ResetColor();

            LoadSimulator.RunWithPool(
                assemblyPath, pool,
                filter: LoadSimulator.And(
                    LoadSimulator.And(
                        LoadSimulator.ByCategory("Calculator"),
                        LoadSimulator.ByMaxPriority(2)),
                    LoadSimulator.ByAuthor("Student")),
                scenarioName: "Фильтр: Calculator+Priority+Author");

            // ── Демонстрация yield return генераторов ─────────────────────────
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("\n  [yield return] Демонстрация генераторов тест-кейсов:");
            Console.ResetColor();

            Console.WriteLine("  AdditionCases():");
            foreach (var tc in SampleProject.Tests.YieldParametrizedTests.AdditionCases())
                Console.WriteLine($"    ({tc[0]}, {tc[1]}) → ожидается {tc[2]}");

            Console.WriteLine("  FactorialCases():");
            foreach (var tc in SampleProject.Tests.YieldParametrizedTests.FactorialCases())
                Console.WriteLine($"    Factorial({tc[0]}) → ожидается {tc[1]}");

            monitor.Detach();

            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("\n  ЛР4 завершена.");
            Console.ResetColor();
        }

        // ── Вспомогательные методы ────────────────────────────────────────────

        static void RegisterSharedContexts(TestEngine engine, string assemblyPath)
        {
            try
            {
                var assembly   = Assembly.LoadFrom(assemblyPath);
                var registered = new System.Collections.Generic.HashSet<string>();

                foreach (var cls in assembly.GetTypes()
                    .Where(t => t.IsClass && !t.IsAbstract &&
                                t.GetCustomAttribute<SharedContextAttribute>() != null))
                {
                    var attr = cls.GetCustomAttribute<SharedContextAttribute>();
                    if (attr == null || !registered.Add(attr.CollectionName)) continue;

                    var contextType = assembly.GetTypes().FirstOrDefault(t =>
                        t.IsClass && !t.IsAbstract && typeof(ISharedContext).IsAssignableFrom(t));
                    if (contextType == null) continue;

                    var context = (ISharedContext)Activator.CreateInstance(contextType);
                    engine.RegisterSharedContext(attr.CollectionName, context);
                }
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"  Предупреждение SharedContext: {ex.Message}");
                Console.ResetColor();
            }
        }

        static void RegisterSharedContextsParallel(ParallelTestEngine engine, string assemblyPath)
        {
            try
            {
                var assembly   = Assembly.LoadFrom(assemblyPath);
                var registered = new System.Collections.Generic.HashSet<string>();

                foreach (var cls in assembly.GetTypes()
                    .Where(t => t.IsClass && !t.IsAbstract &&
                                t.GetCustomAttribute<SharedContextAttribute>() != null))
                {
                    var attr = cls.GetCustomAttribute<SharedContextAttribute>();
                    if (attr == null || !registered.Add(attr.CollectionName)) continue;

                    var contextType = assembly.GetTypes().FirstOrDefault(t =>
                        t.IsClass && !t.IsAbstract && typeof(ISharedContext).IsAssignableFrom(t));
                    if (contextType == null) continue;

                    var context = (ISharedContext)Activator.CreateInstance(contextType);
                    engine.RegisterSharedContext(attr.CollectionName, context);
                }
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"  Предупреждение SharedContext (parallel): {ex.Message}");
                Console.ResetColor();
            }
        }
    }
}
