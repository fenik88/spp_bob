using System;

namespace MyTestFramework.Runner
{
    /// <summary>
    /// Интерфейс разделяемого контекста. Реализуйте этот интерфейс для создания
    /// ресурсов, общих между несколькими тестовыми классами.
    /// </summary>
    public interface ISharedContext : IDisposable
    {
        /// <summary>
        /// Вызывается один раз при создании контекста (перед всеми тестами коллекции).
        /// </summary>
        void Initialize();
    }
}
