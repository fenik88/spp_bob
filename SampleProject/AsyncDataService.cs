using System;
using System.Threading.Tasks;

namespace SampleProject
{
    /// <summary>
    /// Асинхронный сервис для демонстрации тестирования async-методов.
    /// </summary>
    public class AsyncDataService
    {
        /// <summary>
        /// Асинхронно возвращает сумму двух чисел (имитация обращения к БД/API).
        /// </summary>
        public async Task<int> GetSumAsync(int a, int b)
        {
            await Task.Delay(50); // имитация задержки
            return a + b;
        }

        /// <summary>
        /// Асинхронно возвращает строку в верхнем регистре.
        /// </summary>
        public async Task<string> ToUpperAsync(string input)
        {
            await Task.Delay(30);
            if (input == null)
                throw new ArgumentNullException(nameof(input));
            return input.ToUpper();
        }

        /// <summary>
        /// Асинхронно загружает данные (имитация длительной операции).
        /// </summary>
        public async Task<string> FetchDataAsync(int delayMs)
        {
            await Task.Delay(delayMs);
            return "data_loaded";
        }

        /// <summary>
        /// Асинхронный метод, бросающий исключение.
        /// </summary>
        public async Task<int> DivideAsync(int a, int b)
        {
            await Task.Delay(20);
            if (b == 0)
                throw new DivideByZeroException("Async: деление на ноль.");
            return a / b;
        }
    }
}
