using System;

namespace MyTestFramework.Exceptions
{
    /// <summary>
    /// Базовое исключение фреймворка тестирования.
    /// </summary>
    public class TestFrameworkException : Exception
    {
        public TestFrameworkException(string message) : base(message) { }
        public TestFrameworkException(string message, Exception inner) : base(message, inner) { }
    }

    /// <summary>
    /// Исключение при провале проверки (assert).
    /// </summary>
    public class AssertionException : TestFrameworkException
    {
        public string Expected { get; }
        public string Actual { get; }

        public AssertionException(string message)
            : base(message)
        {
            Expected = "";
            Actual = "";
        }

        public AssertionException(string message, string expected, string actual)
            : base(message)
        {
            Expected = expected;
            Actual = actual;
        }
    }

    /// <summary>
    /// Исключение при обнаружении тестового класса/метода без нужных атрибутов.
    /// </summary>
    public class TestDiscoveryException : TestFrameworkException
    {
        public TestDiscoveryException(string message) : base(message) { }
    }

    /// <summary>
    /// Исключение при превышении тайм-аута теста.
    /// </summary>
    public class TestTimeoutException : TestFrameworkException
    {
        public int TimeoutMs { get; }

        public TestTimeoutException(int timeoutMs)
            : base($"Тест превысил допустимое время выполнения: {timeoutMs} мс")
        {
            TimeoutMs = timeoutMs;
        }
    }

    /// <summary>
    /// Исключение при ошибке в методах подготовки/очистки контекста.
    /// </summary>
    public class LifecycleException : TestFrameworkException
    {
        public string Phase { get; }

        public LifecycleException(string phase, Exception inner)
            : base($"Ошибка в фазе жизненного цикла '{phase}': {inner.Message}", inner)
        {
            Phase = phase;
        }
    }
}
