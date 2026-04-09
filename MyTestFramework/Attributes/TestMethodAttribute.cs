using System;

namespace MyTestFramework.Attributes
{
    /// <summary>
    /// Маркер тестового метода (без параметров).
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public class TestMethodAttribute : Attribute
    {
    }

    /// <summary>
    /// Маркер тестового метода со свойствами (имя теста, описание).
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public class TestMethodInfoAttribute : Attribute
    {
        public string DisplayName { get; }
        public string Description { get; }

        public TestMethodInfoAttribute(string displayName, string description = "")
        {
            DisplayName = displayName;
            Description = description;
        }
    }
}
