using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using CustomThreadPool;
using MyTestFramework.Assertions;
using MyTestFramework.Attributes;
using MyTestFramework.Runner;

namespace TestRunner
{
    /// <summary>
    /// Симулятор нагрузки для демонстрации ЛР3 (динамический пул) и ЛР4 (события, фильтрация, yield).
    /// </summary>
    public static class LoadSimulator
    {
        // ── ЛР4: делегат-фильтр для тестов ───────────────────────────────────
        public delegate bool TestFilter(MethodInfo method, Type classType);

        // ── Предустановленные фильтры (ЛР4) ──────────────────────────────────

        /// <summary>Фильтр по категории.</summary>
        public static TestFilter ByCategory(string category) =>
            (method, cls) =>
                method.GetCustomAttributes<CategoryAttribute>().Any(a => a.Name == category) ||
                cls.GetCustomAttributes<CategoryAttribute>().Any(a => a.Name == category);

        /// <summary>Фильтр по максимальному приоритету (включительно).</summary>
        public static TestFilter ByMaxPriority(int maxPriority) =>
            (method, cls) =>
            {
                var p = method.GetCustomAttribute<PriorityAttribute>();
                return p == null || p.Level <= maxPriority;
            };

        /// <summary>Фильтр по автору.</summary>
        public static TestFilter ByAuthor(string author) =>
            (method, cls) =>
            {
                var ma = method.GetCustomAttribute<TestAuthorAttribute>();
                var ca = cls.GetCustomAttribute<TestAuthorAttribute>();
                return (ma != null && ma.Name == author) || (ca != null && ca.Name == author);
            };

        /// <summary>Комбинированный фильтр — И.</summary>
        public static TestFilter And(TestFilter a, TestFilter b) =>
            (method, cls) => a(method, cls) && b(method, cls);

        /// <summary>Всё проходит.</summary>
        public static TestFilter All => (_, __) => true;

        // ── Запуск через пул с фильтрацией ───────────────────────────────────

        public static void RunWithPool(
            string assemblyPath,
            DynamicThreadPool pool,
            TestFilter filter = null,
            string scenarioName = "Сценарий")
        {
            filter = filter ?? All;

            var assembly = Assembly.LoadFrom(assemblyPath);
            var testJobs = CollectFilteredTests(assembly, filter, assemblyPath);

            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine($"\n  ══════════════════════════════════════════════");
            Console.WriteLine($"  {scenarioName}: {testJobs.Count} тестов");
            Console.WriteLine($"  ══════════════════════════════════════════════");
            Console.ResetColor();

            var sw = Stopwatch.StartNew();

            foreach (var job in testJobs)
                pool.Enqueue(job);

            pool.WaitAll(60000);
            sw.Stop();

            var results = testJobs
                .Where(j => j.Result != null)
                .Select(j => j.Result)
                .ToList();

            PrintSummary(results, sw.Elapsed, pool, scenarioName);
        }

        // ── Сбор тестов из сборки с фильтром ─────────────────────────────────

        private static List<TestTask> CollectFilteredTests(
            Assembly assembly,
            TestFilter filter,
            string assemblyPath)
        {
            var jobs = new List<TestTask>();

            var testClasses = assembly.GetTypes()
                .Where(t => t.IsClass && !t.IsAbstract &&
                    (t.GetCustomAttribute<TestClassAttribute>()     != null ||
                     t.GetCustomAttribute<TestClassInfoAttribute>() != null))
                .ToList();

            foreach (var cls in testClasses)
            {
                var methods = cls.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .Where(m => m.GetCustomAttribute<TestMethodAttribute>()     != null ||
                                m.GetCustomAttribute<TestMethodInfoAttribute>() != null)
                    .ToList();

                foreach (var method in methods)
                {
                    // ЛР4: применяем фильтр
                    if (!filter(method, cls)) continue;

                    var cases = method.GetCustomAttributes<TestCaseAttribute>().ToList();
                    if (cases.Count > 0)
                    {
                        foreach (var tc in cases)
                            jobs.Add(CreateTask(cls, method, tc.Parameters, assemblyPath));
                    }
                    else
                    {
                        jobs.Add(CreateTask(cls, method, null, assemblyPath));
                    }
                }
            }

            return jobs;
        }

        // ── Создание одной задачи ─────────────────────────────────────────────

        private static TestTask CreateTask(
            Type classType,
            MethodInfo method,
            object[] parameters,
            string assemblyPath)
        {
            var paramStr = parameters != null && parameters.Length > 0
                ? $"({string.Join(", ", parameters)})"
                : "";
            var infoAttr = method.GetCustomAttribute<TestMethodInfoAttribute>();
            var displayName = infoAttr?.DisplayName ?? method.Name;
            var taskName = $"{classType.Name}.{displayName}{paramStr}";

            return new TestTask(taskName, task =>
            {
                var result = new TestResult
                {
                    ClassName   = classType.Name,
                    MethodName  = method.Name,
                    DisplayName = displayName,
                    Parameters  = parameters,
                    Mode        = ExecutionMode.Parallel,
                    ThreadId    = Thread.CurrentThread.ManagedThreadId
                };

                // Проверяем [Skip]
                var skipAttr = method.GetCustomAttribute<SkipAttribute>();
                if (skipAttr != null)
                {
                    result.Status   = TestStatus.Skipped;
                    result.Message  = string.IsNullOrEmpty(skipAttr.Reason) ? "Тест пропущен" : skipAttr.Reason;
                    result.Duration = TimeSpan.Zero;
                    task.Result     = result;
                    return;
                }

                var sw = Stopwatch.StartNew();
                object instance;
                try
                {
                    instance = Activator.CreateInstance(classType);
                }
                catch (Exception ex)
                {
                    result.Status  = TestStatus.Error;
                    result.Message = $"Не удалось создать экземпляр: {ex.Message}";
                    sw.Stop();
                    result.Duration = sw.Elapsed;
                    task.Result     = result;
                    return;
                }

                // BeforeEach
                var beforeEach = classType.GetMethods()
                    .FirstOrDefault(m => m.GetCustomAttribute<BeforeEachAttribute>() != null);
                try { beforeEach?.Invoke(instance, null); }
                catch (Exception ex)
                {
                    result.Status  = TestStatus.Error;
                    result.Message = $"BeforeEach: {ex.InnerException?.Message ?? ex.Message}";
                    sw.Stop(); result.Duration = sw.Elapsed; task.Result = result;
                    return;
                }

                var expectedEx = method.GetCustomAttribute<ExpectedExceptionAttribute>();
                var timeoutAttr = method.GetCustomAttribute<TimeoutAttribute>();

                try
                {
                    if (timeoutAttr != null)
                    {
                        using var cts = new System.Threading.CancellationTokenSource(timeoutAttr.Milliseconds);
                        var t = System.Threading.Tasks.Task.Run(
                            () => InvokeMethod(method, instance, parameters), cts.Token);
                        bool done = t.Wait(timeoutAttr.Milliseconds);
                        if (!done) throw new MyTestFramework.Exceptions.TestTimeoutException(timeoutAttr.Milliseconds);
                        if (t.IsFaulted) System.Runtime.ExceptionServices.ExceptionDispatchInfo
                            .Capture(t.Exception.InnerException).Throw();
                    }
                    else
                    {
                        InvokeMethod(method, instance, parameters);
                    }

                    if (expectedEx != null)
                    {
                        result.Status  = TestStatus.Failed;
                        result.Message = $"Ожидалось исключение {expectedEx.ExceptionType.Name}, но не выброшено";
                    }
                    else
                    {
                        result.Status  = TestStatus.Passed;
                        result.Message = "";
                    }
                }
                catch (MyTestFramework.Exceptions.TestTimeoutException tex)
                {
                    result.Status  = TestStatus.Failed;
                    result.Message = tex.Message;
                }
                catch (MyTestFramework.Exceptions.AssertionException aex)
                {
                    result.Status  = TestStatus.Failed;
                    result.Message = aex.Message;
                }
                catch (Exception ex)
                {
                    var inner = ex is TargetInvocationException tie ? tie.InnerException ?? ex : ex;
                    if (inner is MyTestFramework.Exceptions.AssertionException ae2)
                    {
                        result.Status  = TestStatus.Failed;
                        result.Message = ae2.Message;
                    }
                    else if (expectedEx != null && expectedEx.ExceptionType.IsInstanceOfType(inner))
                    {
                        result.Status  = TestStatus.Passed;
                        result.Message = "";
                    }
                    else
                    {
                        result.Status  = TestStatus.Error;
                        result.Message = $"{inner.GetType().Name}: {inner.Message}";
                    }
                }
                finally
                {
                    var afterEach = classType.GetMethods()
                        .FirstOrDefault(m => m.GetCustomAttribute<AfterEachAttribute>() != null);
                    try { afterEach?.Invoke(instance, null); } catch { }
                    sw.Stop();
                    result.Duration = sw.Elapsed;
                }

                task.Result = result;
            });
        }

        private static void InvokeMethod(MethodInfo method, object instance, object[] parameters)
        {
            var ret = parameters != null && parameters.Length > 0
                ? method.Invoke(instance, parameters)
                : method.Invoke(instance, null);
            if (ret is System.Threading.Tasks.Task t)
                t.GetAwaiter().GetResult();
        }

        // ── Вывод итогов сценария ─────────────────────────────────────────────

        private static void PrintSummary(
            List<TestResult> results,
            TimeSpan elapsed,
            DynamicThreadPool pool,
            string scenarioName)
        {
            int passed  = results.Count(r => r.Status == TestStatus.Passed);
            int failed  = results.Count(r => r.Status == TestStatus.Failed);
            int skipped = results.Count(r => r.Status == TestStatus.Skipped);
            int errors  = results.Count(r => r.Status == TestStatus.Error);

            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine($"  ── {scenarioName} завершён ──────────────────────────");
            Console.ResetColor();
            Console.ForegroundColor = ConsoleColor.Green;
            Console.Write($"  Пройдено: {passed}  ");
            Console.ForegroundColor = ConsoleColor.Red;
            Console.Write($"Провалено: {failed}  ");
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.Write($"Пропущено: {skipped}  ");
            Console.ForegroundColor = ConsoleColor.Magenta;
            Console.WriteLine($"Ошибки: {errors}");
            Console.ResetColor();
            Console.WriteLine($"  Время: {elapsed.TotalSeconds:F3} сек | " +
                              $"Потоков сейчас: {pool.ActiveThreadCount} | " +
                              $"Обработано: {pool.TotalProcessed}");
            Console.WriteLine();
        }
    }
}
