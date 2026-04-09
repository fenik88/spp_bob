using System;

namespace MyTestFramework.Attributes
{
    /// <summary>
    /// Параметризованный тест: позволяет задать несколько наборов входных данных.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
    public class TestCaseAttribute : Attribute
    {
        public object[] Parameters { get; }

        public TestCaseAttribute(params object[] parameters)
        {
            Parameters = parameters;
        }
    }

    /// <summary>
    /// Указывает ожидаемое исключение от тестового метода.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public class ExpectedExceptionAttribute : Attribute
    {
        public Type ExceptionType { get; }

        public ExpectedExceptionAttribute(Type exceptionType)
        {
            ExceptionType = exceptionType;
        }
    }

    /// <summary>
    /// Пропускает тест с указанной причиной.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public class SkipAttribute : Attribute
    {
        public string Reason { get; }

        public SkipAttribute(string reason = "")
        {
            Reason = reason;
        }
    }

    /// <summary>
    /// Ограничивает время выполнения теста (в миллисекундах).
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public class TimeoutAttribute : Attribute
    {
        public int Milliseconds { get; }

        public TimeoutAttribute(int milliseconds)
        {
            Milliseconds = milliseconds;
        }
    }
}
