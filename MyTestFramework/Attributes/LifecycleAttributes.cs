using System;

namespace MyTestFramework.Attributes
{
    /// <summary>
    /// Метод подготовки контекста перед каждым тестом.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public class BeforeEachAttribute : Attribute { }

    /// <summary>
    /// Метод очистки контекста после каждого теста.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public class AfterEachAttribute : Attribute { }

    /// <summary>
    /// Метод подготовки контекста перед всеми тестами класса (один раз).
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public class BeforeAllAttribute : Attribute { }

    /// <summary>
    /// Метод очистки контекста после всех тестов класса (один раз).
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public class AfterAllAttribute : Attribute { }
}
