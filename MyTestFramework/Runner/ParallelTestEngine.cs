using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using MyTestFramework.Attributes;
using MyTestFramework.Exceptions;

namespace MyTestFramework.Runner
{
    /// <summary>
    /// Параллельный движок запуска тестов.
    /// Поддерживает параллельный запуск на уровне классов и на уровне методов внутри класса.
    /// Потокобезопасный вывод результатов. Настраиваемый MaxDegreeOfParallelism.
    /// </summary>
    public class ParallelTestEngine
    {
        private readonly Dictionary<string, ISharedContext> _sharedContexts = new();

        // Блокировка для потокобезопасного добавления результатов
        private readonly object _resultsLock = new();

        // Глобальный MaxDegreeOfParallelism для параллельного запуска классов
        public int MaxDegreeOfParallelism { get; set; } = Environment.ProcessorCount;

        public void RegisterSharedContext(string collectionName, ISharedContext context)
        {
            if (!_sharedContexts.ContainsKey(collectionName))
            {
                context.Initialize();
                _sharedContexts[collectionName] = context;
            }
        }

        /// <summary>
        /// Запуск всех тестов в параллельном режиме.
        /// Классы запускаются параллельно, методы внутри класса — зависит от [ParallelMethods].
        /// </summary>
        public TestRunSummary RunTestsParallel(Assembly assembly)
        {
            var summary = new TestRunSummary { Mode = ExecutionMode.Parallel };
            var sw = Stopwatch.StartNew();

            var testClasses = DiscoverTestClasses(assembly);

            // Параллельный запуск классов через Task + ограничение параллелизма
            var options = new ParallelOptions
            {
                MaxDegreeOfParallelism = MaxDegreeOfParallelism
            };

            // Используем ConcurrentBag для потокобезопасного сбора результатов
            var allResults = new ConcurrentBag<TestResult>();

            Parallel.ForEach(testClasses, options, testClass =>
            {
                var classResults = RunTestClassParallel(testClass);
                foreach (var r in classResults)
                    allResults.Add(r);
            });

            // Добавляем все результаты в summary (уже однопоточно, после завершения параллельной части)
            foreach (var r in allResults.OrderBy(r => r.ClassName).ThenBy(r => r.MethodName))
                summary.Results.Add(r);

            sw.Stop();
            summary.TotalDuration = sw.Elapsed;
            summary.PassedCount  = summary.Results.Count(r => r.Status == TestStatus.Passed);
            summary.FailedCount  = summary.Results.Count(r => r.Status == TestStatus.Failed);
            summary.SkippedCount = summary.Results.Count(r => r.Status == TestStatus.Skipped);
            summary.ErrorCount   = summary.Results.Count(r => r.Status == TestStatus.Error);

            foreach (var ctx in _sharedContexts.Values)
                ctx.Dispose();
            _sharedContexts.Clear();

            return summary;
        }

        /// <summary>
        /// Запуск тестов одного класса.
        /// Если на классе есть [ParallelMethods] — методы запускаются параллельно.
        /// </summary>
        private List<TestResult> RunTestClassParallel(Type classType)
        {
            var results = new List<TestResult>();

            var sharedAttr = classType.GetCustomAttribute<SharedContextAttribute>();
            ISharedContext sharedContext = null;
            if (sharedAttr != null && _sharedContexts.TryGetValue(sharedAttr.CollectionName, out var ctx))
                sharedContext = ctx;

            var methods = classType.GetMethods(BindingFlags.Public | BindingFlags.Instance);
            var beforeAll  = methods.FirstOrDefault(m => m.GetCustomAttribute<BeforeAllAttribute>()  != null);
            var afterAll   = methods.FirstOrDefault(m => m.GetCustomAttribute<AfterAllAttribute>()   != null);
            var beforeEach = methods.FirstOrDefault(m => m.GetCustomAttribute<BeforeEachAttribute>() != null);
            var afterEach  = methods.FirstOrDefault(m => m.GetCustomAttribute<AfterEachAttribute>()  != null);

            var testMethods = methods
                .Where(m => m.GetCustomAttribute<TestMethodAttribute>()     != null ||
                            m.GetCustomAttribute<TestMethodInfoAttribute>() != null)
                .ToList();

            if (testMethods.Count == 0) return results;

            // Создаём основной экземпляр класса (для BeforeAll/AfterAll)
            object classInstance;
            try
            {
                classInstance = CreateInstance(classType, sharedContext);
            }
            catch (Exception ex)
            {
                foreach (var m in testMethods)
                    results.Add(ErrorResult(classType.Name, m.Name, $"Не удалось создать экземпляр: {ex.InnerException?.Message ?? ex.Message}"));
                return results;
            }

            // BeforeAll (однопоточно, до начала параллельных тестов)
            if (beforeAll != null)
            {
                try { InvokeMethod(beforeAll, classInstance); }
                catch (Exception ex)
                {
                    foreach (var m in testMethods)
                        results.Add(ErrorResult(classType.Name, m.Name, $"BeforeAll провален: {ex.Message}"));
                    return results;
                }
            }

            // Разворачиваем параметризованные тесты в список задач
            var testJobs = new List<(MethodInfo method, object[] parameters)>();
            foreach (var method in testMethods)
            {
                var cases = method.GetCustomAttributes<TestCaseAttribute>().ToList();
                if (cases.Count > 0)
                    foreach (var tc in cases)
                        testJobs.Add((method, tc.Parameters));
                else
                    testJobs.Add((method, null));
            }

            // Проверяем: параллелизм на уровне методов?
            var parallelMethodsAttr = classType.GetCustomAttribute<ParallelMethodsAttribute>();
            if (parallelMethodsAttr != null)
            {
                // Параллельный запуск методов внутри класса
                var methodResults = new ConcurrentBag<TestResult>();
                int mdop = parallelMethodsAttr.MaxDegreeOfParallelism > 0
                    ? parallelMethodsAttr.MaxDegreeOfParallelism
                    : Environment.ProcessorCount;

                var opts = new ParallelOptions { MaxDegreeOfParallelism = mdop };

                Parallel.ForEach(testJobs, opts, job =>
                {
                    // Каждый тест — свой экземпляр класса (изоляция состояния)
                    object inst;
                    try { inst = CreateInstance(classType, sharedContext); }
                    catch (Exception ex)
                    {
                        methodResults.Add(ErrorResult(classType.Name, job.method.Name,
                            $"Не удалось создать экземпляр для метода: {ex.InnerException?.Message ?? ex.Message}"));
                        return;
                    }
                    var r = RunSingleTest(classType, inst, job.method, beforeEach, afterEach, job.parameters, ExecutionMode.Parallel);
                    methodResults.Add(r);
                });

                results.AddRange(methodResults);
            }
            else
            {
                // Последовательный запуск методов внутри класса (но класс сам в параллельном потоке)
                foreach (var (method, parameters) in testJobs)
                {
                    var r = RunSingleTest(classType, classInstance, method, beforeEach, afterEach, parameters, ExecutionMode.Parallel);
                    results.Add(r);
                }
            }

            // AfterAll (однопоточно, после всех тестов)
            if (afterAll != null)
            {
                try { InvokeMethod(afterAll, classInstance); }
                catch (Exception ex)
                {
                    results.Add(ErrorResult(classType.Name, "AfterAll", $"AfterAll провален: {ex.Message}"));
                }
            }

            return results;
        }

        /// <summary>
        /// Запуск одного тестового метода (потокобезопасно).
        /// </summary>
        private TestResult RunSingleTest(Type classType, object instance, MethodInfo method,
            MethodInfo beforeEach, MethodInfo afterEach, object[] parameters, ExecutionMode mode)
        {
            var result = new TestResult
            {
                ClassName   = classType.Name,
                MethodName  = method.Name,
                Mode        = mode,
                ThreadId    = Thread.CurrentThread.ManagedThreadId,
                Parameters  = parameters
            };

            var infoAttr = method.GetCustomAttribute<TestMethodInfoAttribute>();
            if (infoAttr != null)
                result.DisplayName = infoAttr.DisplayName;

            var skipAttr = method.GetCustomAttribute<SkipAttribute>();
            if (skipAttr != null)
            {
                result.Status   = TestStatus.Skipped;
                result.Message  = string.IsNullOrEmpty(skipAttr.Reason) ? "Тест пропущен" : skipAttr.Reason;
                result.Duration = TimeSpan.Zero;
                return result;
            }

            var timeoutAttr    = method.GetCustomAttribute<TimeoutAttribute>();
            var expectedExAttr = method.GetCustomAttribute<ExpectedExceptionAttribute>();
            var sw = Stopwatch.StartNew();

            try
            {
                if (beforeEach != null)
                    InvokeMethod(beforeEach, instance);

                if (timeoutAttr != null)
                {
                    using var cts = new CancellationTokenSource(timeoutAttr.Milliseconds);
                    var task = Task.Run(() => InvokeTestMethod(method, instance, parameters), cts.Token);

                    bool completed;
                    try
                    {
                        completed = task.Wait(timeoutAttr.Milliseconds);
                    }
                    catch (AggregateException ae)
                    {
                        var inner = ae.InnerException;
                        if (inner is OperationCanceledException)
                            throw new TestTimeoutException(timeoutAttr.Milliseconds);
                        throw inner;
                    }

                    if (!completed)
                        throw new TestTimeoutException(timeoutAttr.Milliseconds);

                    if (task.IsFaulted)
                        System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(
                            task.Exception.InnerException).Throw();
                }
                else
                {
                    InvokeTestMethod(method, instance, parameters);
                }

                if (expectedExAttr != null)
                {
                    result.Status  = TestStatus.Failed;
                    result.Message = $"Ожидалось исключение {expectedExAttr.ExceptionType.Name}, но оно не было выброшено.";
                }
                else
                {
                    result.Status  = TestStatus.Passed;
                    result.Message = "";
                }
            }
            catch (TestTimeoutException tex)
            {
                result.Status  = TestStatus.Failed;
                result.Message = tex.Message;
            }
            catch (AssertionException aex)
            {
                result.Status  = TestStatus.Failed;
                result.Message = aex.Message;
            }
            catch (Exception ex) when (expectedExAttr != null)
            {
                var actual = Unwrap(ex);
                if (expectedExAttr.ExceptionType.IsInstanceOfType(actual))
                {
                    result.Status  = TestStatus.Passed;
                    result.Message = "";
                }
                else
                {
                    result.Status  = TestStatus.Failed;
                    result.Message = $"Ожидалось {expectedExAttr.ExceptionType.Name}, получено {actual.GetType().Name}: {actual.Message}";
                }
            }
            catch (Exception ex)
            {
                var inner = Unwrap(ex);
                if (inner is AssertionException ae2)
                {
                    result.Status  = TestStatus.Failed;
                    result.Message = ae2.Message;
                }
                else
                {
                    result.Status  = TestStatus.Error;
                    result.Message = $"{inner.GetType().Name}: {inner.Message}";
                }
            }
            finally
            {
                try { if (afterEach != null) InvokeMethod(afterEach, instance); }
                catch (Exception ex)
                {
                    if (result.Status == TestStatus.Passed)
                    {
                        result.Status  = TestStatus.Error;
                        result.Message = $"AfterEach провален: {ex.Message}";
                    }
                }
                sw.Stop();
                result.Duration = sw.Elapsed;
            }

            return result;
        }

        // ── helpers ──────────────────────────────────────────────────────

        private List<Type> DiscoverTestClasses(Assembly assembly) =>
            assembly.GetTypes()
                .Where(t => t.IsClass && !t.IsAbstract &&
                    (t.GetCustomAttribute<TestClassAttribute>()     != null ||
                     t.GetCustomAttribute<TestClassInfoAttribute>() != null))
                .ToList();

        private object CreateInstance(Type classType, ISharedContext sharedContext)
        {
            var ctorWithCtx = classType.GetConstructors().FirstOrDefault(c =>
            {
                var p = c.GetParameters();
                return p.Length == 1 && typeof(ISharedContext).IsAssignableFrom(p[0].ParameterType);
            });

            return (ctorWithCtx != null && sharedContext != null)
                ? ctorWithCtx.Invoke(new object[] { sharedContext })
                : Activator.CreateInstance(classType);
        }

        private void InvokeTestMethod(MethodInfo method, object instance, object[] parameters)
        {
            object ret = parameters != null && parameters.Length > 0
                ? method.Invoke(instance, parameters)
                : method.Invoke(instance, null);
            if (ret is Task t) t.GetAwaiter().GetResult();
        }

        private void InvokeMethod(MethodInfo method, object instance)
        {
            var ret = method.Invoke(instance, null);
            if (ret is Task t) t.GetAwaiter().GetResult();
        }

        private Exception Unwrap(Exception ex) =>
            ex is TargetInvocationException tie ? tie.InnerException ?? ex : ex;

        private TestResult ErrorResult(string className, string methodName, string message) =>
            new TestResult
            {
                ClassName  = className,
                MethodName = methodName,
                Status     = TestStatus.Error,
                Message    = message,
                Duration   = TimeSpan.Zero,
                Mode       = ExecutionMode.Parallel
            };
    }
}
