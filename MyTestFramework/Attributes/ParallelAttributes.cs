using System;

namespace MyTestFramework.Attributes
{
    /// <summary>
    /// Указывает, что тестовый класс должен выполняться параллельно с другими классами.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public class ParallelClassAttribute : Attribute
    {
        /// <summary>
        /// Максимальное количество одновременно выполняемых тестов внутри класса.
        /// 0 = без ограничений.
        /// </summary>
        public int MaxDegreeOfParallelism { get; set; } = 0;

        public ParallelClassAttribute() { }

        public ParallelClassAttribute(int maxDegreeOfParallelism)
        {
            MaxDegreeOfParallelism = maxDegreeOfParallelism;
        }
    }

    /// <summary>
    /// Указывает, что методы внутри тестового класса должны выполняться параллельно.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public class ParallelMethodsAttribute : Attribute
    {
        /// <summary>
        /// Максимальное количество одновременно выполняемых тестовых методов внутри класса.
        /// 0 = без ограничений.
        /// </summary>
        public int MaxDegreeOfParallelism { get; set; } = 0;

        public ParallelMethodsAttribute() { }

        public ParallelMethodsAttribute(int maxDegreeOfParallelism)
        {
            MaxDegreeOfParallelism = maxDegreeOfParallelism;
        }
    }
}
