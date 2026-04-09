using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using MyTestFramework.Attributes;
using MyTestFramework.Runner;

namespace TestRunner
{
    /// <summary>
    /// Программа для загрузки и выполнения тестов.
    /// ЛР 2: запускает тесты последовательно И параллельно, сравнивает результаты.
    /// </summary>
    class Program
    {
        static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine();
            Console.WriteLine("  ╔═══════════════════════════════════════════════════════╗");
            Console.WriteLine("  ║    MyTestFramework v2 — Параллельный запуск тестов    ║");
            Console.WriteLine("  ╚═══════════════════════════════════════════════════════╝");
            Console.ResetColor();
            Console.WriteLine();

            // Парсинг аргументов
            string assemblyPath = null;
            int maxParallelism = Environment.ProcessorCount;

            foreach (var arg in args)
            {
                if (arg.StartsWith("--parallelism=", StringComparison.OrdinalIgnoreCase))
                {
                    if (int.TryParse(arg.Substring("--parallelism=".Length), out var mdop))
                        maxParallelism = mdop;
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
                Console.WriteLine("  Использование: TestRunner.exe [путь_к_сборке.dll] [--parallelism=N]");
                return 1;
            }

            Console.WriteLine($"  Сборка:              {assemblyPath}");
            Console.WriteLine($"  MaxDegreeOfParallel: {maxParallelism}");
            Console.WriteLine($"  Логических ядер:     {Environment.ProcessorCount}");
            Console.WriteLine();

            // ── ПОСЛЕДОВАТЕЛЬНЫЙ ЗАПУСК ──────────────────────────────────
            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine("  ► Запуск в ПОСЛЕДОВАТЕЛЬНОМ режиме...");
            Console.ResetColor();

            var seqEngine = new TestEngine();
            RegisterSharedContexts(seqEngine, assemblyPath);
            var seqSummary = seqEngine.RunTestsFromAssembly(assemblyPath);

            Console.WriteLine();
            ReportGenerator.PrintToConsole(seqSummary, showThreadInfo: false);

            // ── ПАРАЛЛЕЛЬНЫЙ ЗАПУСК ──────────────────────────────────────
            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine("  ► Запуск в ПАРАЛЛЕЛЬНОМ режиме...");
            Console.ResetColor();

            var parEngine = new ParallelTestEngine { MaxDegreeOfParallelism = maxParallelism };
            RegisterSharedContextsParallel(parEngine, assemblyPath);
            var parSummary = parEngine.RunTestsParallel(Assembly.LoadFrom(assemblyPath));

            Console.WriteLine();
            ReportGenerator.PrintToConsole(parSummary, showThreadInfo: true);

            // ── СРАВНЕНИЕ ────────────────────────────────────────────────
            ReportGenerator.PrintComparison(seqSummary, parSummary);

            // ── СОХРАНЕНИЕ ОТЧЁТОВ ───────────────────────────────────────
            var timestamp   = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            var outputDir   = Path.GetDirectoryName(assemblyPath) ?? ".";

            var seqReport   = Path.Combine(outputDir, $"test-results-sequential_{timestamp}.txt");
            var parReport   = Path.Combine(outputDir, $"test-results-parallel_{timestamp}.txt");
            var cmpReport   = Path.Combine(outputDir, $"test-results-comparison_{timestamp}.txt");

            ReportGenerator.SaveToFile(seqSummary, seqReport,   showThreadInfo: false);
            ReportGenerator.SaveToFile(parSummary, parReport,   showThreadInfo: true);
            ReportGenerator.SaveComparisonToFile(seqSummary, parSummary, cmpReport);

            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.WriteLine($"  Отчёт (последовательный): {seqReport}");
            Console.WriteLine($"  Отчёт (параллельный):     {parReport}");
            Console.WriteLine($"  Отчёт (сравнение):        {cmpReport}");
            Console.ResetColor();
            Console.WriteLine();

            return (seqSummary.FailedCount + seqSummary.ErrorCount +
                    parSummary.FailedCount + parSummary.ErrorCount) > 0 ? 1 : 0;
        }

        // ── helpers ──────────────────────────────────────────────────────

        static void RegisterSharedContexts(TestEngine engine, string assemblyPath)
        {
            try
            {
                var assembly = Assembly.LoadFrom(assemblyPath);
                var registered = new System.Collections.Generic.HashSet<string>();

                foreach (var cls in assembly.GetTypes()
                    .Where(t => t.IsClass && !t.IsAbstract &&
                                t.GetCustomAttribute<SharedContextAttribute>() != null))
                {
                    var attr = cls.GetCustomAttribute<SharedContextAttribute>();
                    if (attr == null || !registered.Add(attr.CollectionName)) continue;

                    var ctor = cls.GetConstructors().FirstOrDefault(c =>
                    {
                        var p = c.GetParameters();
                        return p.Length == 1 && typeof(ISharedContext).IsAssignableFrom(p[0].ParameterType);
                    });

                    if (ctor == null) continue;

                    var paramType   = ctor.GetParameters()[0].ParameterType;
                    var contextType = assembly.GetTypes().FirstOrDefault(t =>
                        t.IsClass && !t.IsAbstract &&
                        paramType.IsAssignableFrom(t) &&
                        typeof(ISharedContext).IsAssignableFrom(t))
                        ?? assembly.GetTypes().FirstOrDefault(t =>
                            t.IsClass && !t.IsAbstract &&
                            typeof(ISharedContext).IsAssignableFrom(t));

                    if (contextType == null) continue;

                    var context = (ISharedContext)Activator.CreateInstance(contextType);
                    engine.RegisterSharedContext(attr.CollectionName, context);
                }
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"  Предупреждение: SharedContext: {ex.Message}");
                Console.ResetColor();
            }
        }

        static void RegisterSharedContextsParallel(ParallelTestEngine engine, string assemblyPath)
        {
            try
            {
                var assembly = Assembly.LoadFrom(assemblyPath);
                var registered = new System.Collections.Generic.HashSet<string>();

                foreach (var cls in assembly.GetTypes()
                    .Where(t => t.IsClass && !t.IsAbstract &&
                                t.GetCustomAttribute<SharedContextAttribute>() != null))
                {
                    var attr = cls.GetCustomAttribute<SharedContextAttribute>();
                    if (attr == null || !registered.Add(attr.CollectionName)) continue;

                    var ctor = cls.GetConstructors().FirstOrDefault(c =>
                    {
                        var p = c.GetParameters();
                        return p.Length == 1 && typeof(ISharedContext).IsAssignableFrom(p[0].ParameterType);
                    });

                    if (ctor == null) continue;

                    var paramType   = ctor.GetParameters()[0].ParameterType;
                    var contextType = assembly.GetTypes().FirstOrDefault(t =>
                        t.IsClass && !t.IsAbstract &&
                        paramType.IsAssignableFrom(t) &&
                        typeof(ISharedContext).IsAssignableFrom(t))
                        ?? assembly.GetTypes().FirstOrDefault(t =>
                            t.IsClass && !t.IsAbstract &&
                            typeof(ISharedContext).IsAssignableFrom(t));

                    if (contextType == null) continue;

                    var context = (ISharedContext)Activator.CreateInstance(contextType);
                    engine.RegisterSharedContext(attr.CollectionName, context);
                }
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"  Предупреждение: SharedContext (parallel): {ex.Message}");
                Console.ResetColor();
            }
        }
    }
}
