using System;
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
    /// Движок обнаружения и запуска тестов.
    /// Поддерживает: атрибуты, lifecycle-методы, параметризованные тесты,
    /// async-тесты, тайм-ауты, skip, expected exception, shared context.
    /// </summary>
    public class TestEngine
    {
        private readonly Dictionary<string, ISharedContext> _sharedContexts = new();

        /// <summary>
        /// Регистрация разделяемого контекста по имени коллекции.
        /// </summary>
        public void RegisterSharedContext(string collectionName, ISharedContext context)
        {
            if (!_sharedContexts.ContainsKey(collectionName))
            {
                context.Initialize();
                _sharedContexts[collectionName] = context;
            }
        }

        /// <summary>
        /// Загрузка сборки и запуск всех тестов.
        /// </summary>
        public TestRunSummary RunTestsFromAssembly(string assemblyPath)
        {
            Assembly assembly;
            try
            {
                assembly = Assembly.LoadFrom(assemblyPath);
            }
            catch (Exception ex)
            {
                throw new TestDiscoveryException($"Не удалось загрузить сборку: {assemblyPath}. {ex.Message}");
            }

            return RunTestsFromAssembly(assembly);
        }

        /// <summary>
        /// Запуск всех тестов из указанной сборки.
        /// </summary>
        public TestRunSummary RunTestsFromAssembly(Assembly assembly)
        {
            var summary = new TestRunSummary();
            var sw = Stopwatch.StartNew();

            var testClasses = DiscoverTestClasses(assembly);

            foreach (var testClass in testClasses)
            {
                RunTestClass(testClass, summary);
            }

            sw.Stop();
            summary.TotalDuration = sw.Elapsed;
            summary.PassedCount = summary.Results.Count(r => r.Status == TestStatus.Passed);
            summary.FailedCount = summary.Results.Count(r => r.Status == TestStatus.Failed);
            summary.SkippedCount = summary.Results.Count(r => r.Status == TestStatus.Skipped);
            summary.ErrorCount = summary.Results.Count(r => r.Status == TestStatus.Error);

            // Освобождение shared contexts
            foreach (var ctx in _sharedContexts.Values)
            {
                ctx.Dispose();
            }
            _sharedContexts.Clear();

            return summary;
        }

        /// <summary>
        /// Обнаружение тестовых классов в сборке.
        /// </summary>
        private List<Type> DiscoverTestClasses(Assembly assembly)
        {
            return assembly.GetTypes()
                .Where(t => t.IsClass && !t.IsAbstract &&
                    (t.GetCustomAttribute<TestClassAttribute>() != null ||
                     t.GetCustomAttribute<TestClassInfoAttribute>() != null))
                .ToList();
        }

        /// <summary>
        /// Запуск тестов одного класса.
        /// </summary>
        private void RunTestClass(Type classType, TestRunSummary summary)
        {
            // Проверяем shared context
            var sharedAttr = classType.GetCustomAttribute<SharedContextAttribute>();
            ISharedContext sharedContext = null;
            if (sharedAttr != null && _sharedContexts.TryGetValue(sharedAttr.CollectionName, out var ctx))
            {
                sharedContext = ctx;
            }

            // Находим lifecycle-методы
            var methods = classType.GetMethods(BindingFlags.Public | BindingFlags.Instance);
            var beforeAll = methods.FirstOrDefault(m => m.GetCustomAttribute<BeforeAllAttribute>() != null);
            var afterAll = methods.FirstOrDefault(m => m.GetCustomAttribute<AfterAllAttribute>() != null);
            var beforeEach = methods.FirstOrDefault(m => m.GetCustomAttribute<BeforeEachAttribute>() != null);
            var afterEach = methods.FirstOrDefault(m => m.GetCustomAttribute<AfterEachAttribute>() != null);

            // Находим тестовые методы
            var testMethods = methods
                .Where(m => m.GetCustomAttribute<TestMethodAttribute>() != null ||
                            m.GetCustomAttribute<TestMethodInfoAttribute>() != null)
                .ToList();

            if (testMethods.Count == 0) return;

            // Создаём экземпляр класса для BeforeAll/AfterAll
            object classInstance = null;
            try
            {
                // Если класс принимает ISharedContext в конструкторе
                var ctors = classType.GetConstructors();
                var ctorWithContext = ctors.FirstOrDefault(c =>
                {
                    var p = c.GetParameters();
                    return p.Length == 1 && typeof(ISharedContext).IsAssignableFrom(p[0].ParameterType);
                });

                if (ctorWithContext != null && sharedContext != null)
                {
                    classInstance = ctorWithContext.Invoke(new object[] { sharedContext });
                }
                else
                {
                    classInstance = Activator.CreateInstance(classType);
                }
            }
            catch (Exception ex)
            {
                // Ошибка создания экземпляра — все тесты класса помечаются Error
                foreach (var m in testMethods)
                {
                    summary.Results.Add(new TestResult
                    {
                        ClassName = classType.Name,
                        MethodName = m.Name,
                        Status = TestStatus.Error,
                        Message = $"Не удалось создать экземпляр класса: {ex.InnerException?.Message ?? ex.Message}",
                        Duration = TimeSpan.Zero
                    });
                }
                return;
            }

            // BeforeAll
            if (beforeAll != null)
            {
                try
                {
                    InvokeMethod(beforeAll, classInstance);
                }
                catch (Exception ex)
                {
                    foreach (var m in testMethods)
                    {
                        summary.Results.Add(new TestResult
                        {
                            ClassName = classType.Name,
                            MethodName = m.Name,
                            Status = TestStatus.Error,
                            Message = $"BeforeAll провален: {ex.Message}",
                            Duration = TimeSpan.Zero
                        });
                    }
                    return;
                }
            }

            // Запуск каждого теста
            foreach (var testMethod in testMethods)
            {
                var testCases = testMethod.GetCustomAttributes<TestCaseAttribute>().ToList();
                if (testCases.Count > 0)
                {
                    // Параметризованные тесты
                    foreach (var tc in testCases)
                    {
                        RunSingleTest(classType, classInstance, testMethod, beforeEach, afterEach, summary, tc.Parameters);
                    }
                }
                else
                {
                    RunSingleTest(classType, classInstance, testMethod, beforeEach, afterEach, summary, null);
                }
            }

            // AfterAll
            if (afterAll != null)
            {
                try
                {
                    InvokeMethod(afterAll, classInstance);
                }
                catch (Exception ex)
                {
                    summary.Results.Add(new TestResult
                    {
                        ClassName = classType.Name,
                        MethodName = "AfterAll",
                        Status = TestStatus.Error,
                        Message = $"AfterAll провален: {ex.Message}",
                        Duration = TimeSpan.Zero
                    });
                }
            }
        }

        /// <summary>
        /// Запуск одного тестового метода.
        /// </summary>
        private void RunSingleTest(Type classType, object instance, MethodInfo method,
            MethodInfo beforeEach, MethodInfo afterEach, TestRunSummary summary, object[] parameters)
        {
            var result = new TestResult
            {
                ClassName = classType.Name,
                MethodName = method.Name,
                Parameters = parameters
            };

            // DisplayName из атрибута
            var infoAttr = method.GetCustomAttribute<TestMethodInfoAttribute>();
            if (infoAttr != null)
                result.DisplayName = infoAttr.DisplayName;

            // Skip?
            var skipAttr = method.GetCustomAttribute<SkipAttribute>();
            if (skipAttr != null)
            {
                result.Status = TestStatus.Skipped;
                result.Message = string.IsNullOrEmpty(skipAttr.Reason) ? "Тест пропущен" : skipAttr.Reason;
                result.Duration = TimeSpan.Zero;
                summary.Results.Add(result);
                return;
            }

            var timeoutAttr = method.GetCustomAttribute<TimeoutAttribute>();
            var expectedExAttr = method.GetCustomAttribute<ExpectedExceptionAttribute>();

            var sw = Stopwatch.StartNew();

            try
            {
                // BeforeEach
                if (beforeEach != null)
                    InvokeMethod(beforeEach, instance);

                // Запуск теста (с тайм-аутом, если указан)
                if (timeoutAttr != null)
                {
                    var task = Task.Run(() => InvokeTestMethod(method, instance, parameters));
                    if (!task.Wait(timeoutAttr.Milliseconds))
                    {
                        throw new TestTimeoutException(timeoutAttr.Milliseconds);
                    }
                    // Если task завершился с исключением
                    if (task.IsFaulted)
                        throw task.Exception.InnerException;
                }
                else
                {
                    InvokeTestMethod(method, instance, parameters);
                }

                // Если ожидалось исключение, но его не было
                if (expectedExAttr != null)
                {
                    result.Status = TestStatus.Failed;
                    result.Message = $"Ожидалось исключение {expectedExAttr.ExceptionType.Name}, но оно не было выброшено.";
                }
                else
                {
                    result.Status = TestStatus.Passed;
                    result.Message = "";
                }
            }
            catch (TestTimeoutException tex)
            {
                result.Status = TestStatus.Failed;
                result.Message = tex.Message;
            }
            catch (AssertionException aex)
            {
                result.Status = TestStatus.Failed;
                result.Message = aex.Message;
            }
            catch (Exception ex) when (expectedExAttr != null)
            {
                var actualEx = ex is TargetInvocationException tie ? tie.InnerException : ex;
                if (expectedExAttr.ExceptionType.IsInstanceOfType(actualEx))
                {
                    result.Status = TestStatus.Passed;
                    result.Message = "";
                }
                else
                {
                    result.Status = TestStatus.Failed;
                    result.Message = $"Ожидалось исключение {expectedExAttr.ExceptionType.Name}, но получено {actualEx.GetType().Name}: {actualEx.Message}";
                }
            }
            catch (Exception ex)
            {
                var inner = ex is TargetInvocationException tie2 ? tie2.InnerException : ex;
                if (inner is AssertionException assertEx)
                {
                    result.Status = TestStatus.Failed;
                    result.Message = assertEx.Message;
                }
                else
                {
                    result.Status = TestStatus.Error;
                    result.Message = $"{inner.GetType().Name}: {inner.Message}";
                }
            }
            finally
            {
                // AfterEach
                try
                {
                    if (afterEach != null)
                        InvokeMethod(afterEach, instance);
                }
                catch (Exception ex)
                {
                    if (result.Status == TestStatus.Passed)
                    {
                        result.Status = TestStatus.Error;
                        result.Message = $"AfterEach провален: {ex.Message}";
                    }
                }

                sw.Stop();
                result.Duration = sw.Elapsed;
                summary.Results.Add(result);
            }
        }

        /// <summary>
        /// Вызов тестового метода (поддержка async).
        /// </summary>
        private void InvokeTestMethod(MethodInfo method, object instance, object[] parameters)
        {
            object returnValue;
            if (parameters != null && parameters.Length > 0)
                returnValue = method.Invoke(instance, parameters);
            else
                returnValue = method.Invoke(instance, null);

            // Поддержка async: если метод возвращает Task — дожидаемся
            if (returnValue is Task task)
            {
                task.GetAwaiter().GetResult();
            }
        }

        /// <summary>
        /// Вызов lifecycle-метода (поддержка async).
        /// </summary>
        private void InvokeMethod(MethodInfo method, object instance)
        {
            var result = method.Invoke(instance, null);
            if (result is Task task)
            {
                task.GetAwaiter().GetResult();
            }
        }
    }
}
