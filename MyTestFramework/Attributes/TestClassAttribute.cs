using System;

namespace MyTestFramework.Attributes
{
    /// <summary>
    /// Маркер тестового класса (без свойств).
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public class TestClassAttribute : Attribute
    {
    }

    /// <summary>
    /// Маркер тестового класса со свойствами (описание, автор).
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public class TestClassInfoAttribute : Attribute
    {
        public string Description { get; }
        public string Author { get; set; } = "";

        public TestClassInfoAttribute(string description)
        {
            Description = description;
        }
    }
}
