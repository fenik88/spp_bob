using System;

namespace MyTestFramework.Attributes
{
    /// <summary>
    /// ЛР4: категория теста для фильтрации через делегаты.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = true)]
    public class CategoryAttribute : Attribute
    {
        public string Name { get; }
        public CategoryAttribute(string name) { Name = name; }
    }

    /// <summary>
    /// ЛР4: приоритет теста для фильтрации (1=высокий, 2=средний, 3=низкий).
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public class PriorityAttribute : Attribute
    {
        public int Level { get; }
        public PriorityAttribute(int level) { Level = level; }
    }

    /// <summary>
    /// ЛР4: автор теста для фильтрации.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false)]
    public class TestAuthorAttribute : Attribute
    {
        public string Name { get; }
        public TestAuthorAttribute(string name) { Name = name; }
    }
}
