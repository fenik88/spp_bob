using System;

namespace MyTestFramework.Attributes
{
    /// <summary>
    /// Маркер класса, использующего разделяемый контекст (Shared Context).
    /// Все классы с одинаковым CollectionName разделяют один экземпляр контекста.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public class SharedContextAttribute : Attribute
    {
        public string CollectionName { get; }

        public SharedContextAttribute(string collectionName)
        {
            CollectionName = collectionName;
        }
    }
}
