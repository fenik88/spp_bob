using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MyTestFramework.Exceptions;

namespace MyTestFramework.Assertions
{
    /// <summary>
    /// Статический класс с методами проверки (assert). Минимум 10 различных условий.
    /// </summary>
    public static class Assert
    {
        // 1. AreEqual — проверка на равенство
        public static void AreEqual<T>(T expected, T actual, string message = "")
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
            {
                var msg = string.IsNullOrEmpty(message)
                    ? $"AreEqual провален. Ожидалось: <{expected}>, получено: <{actual}>"
                    : message;
                throw new AssertionException(msg, expected?.ToString() ?? "null", actual?.ToString() ?? "null");
            }
        }

        // 2. AreNotEqual — проверка на неравенство
        public static void AreNotEqual<T>(T notExpected, T actual, string message = "")
        {
            if (EqualityComparer<T>.Default.Equals(notExpected, actual))
            {
                var msg = string.IsNullOrEmpty(message)
                    ? $"AreNotEqual провален. Значения совпадают: <{actual}>"
                    : message;
                throw new AssertionException(msg);
            }
        }

        // 3. IsTrue — проверка условия на истинность
        public static void IsTrue(bool condition, string message = "")
        {
            if (!condition)
            {
                var msg = string.IsNullOrEmpty(message)
                    ? "IsTrue провален. Условие ложно."
                    : message;
                throw new AssertionException(msg, "true", "false");
            }
        }

        // 4. IsFalse — проверка условия на ложность
        public static void IsFalse(bool condition, string message = "")
        {
            if (condition)
            {
                var msg = string.IsNullOrEmpty(message)
                    ? "IsFalse провален. Условие истинно."
                    : message;
                throw new AssertionException(msg, "false", "true");
            }
        }

        // 5. IsNull — проверка на null
        public static void IsNull(object value, string message = "")
        {
            if (value != null)
            {
                var msg = string.IsNullOrEmpty(message)
                    ? $"IsNull провален. Значение не null: <{value}>"
                    : message;
                throw new AssertionException(msg, "null", value.ToString());
            }
        }

        // 6. IsNotNull — проверка на не-null
        public static void IsNotNull(object value, string message = "")
        {
            if (value == null)
            {
                var msg = string.IsNullOrEmpty(message)
                    ? "IsNotNull провален. Значение null."
                    : message;
                throw new AssertionException(msg, "не null", "null");
            }
        }

        // 7. Throws — проверка на выброс исключения нужного типа
        public static TException Throws<TException>(Action action, string message = "")
            where TException : Exception
        {
            try
            {
                action();
            }
            catch (TException ex)
            {
                return ex;
            }
            catch (Exception ex)
            {
                var msg = string.IsNullOrEmpty(message)
                    ? $"Throws провален. Ожидалось исключение <{typeof(TException).Name}>, но получено <{ex.GetType().Name}>: {ex.Message}"
                    : message;
                throw new AssertionException(msg, typeof(TException).Name, ex.GetType().Name);
            }

            var noMsg = string.IsNullOrEmpty(message)
                ? $"Throws провален. Ожидалось исключение <{typeof(TException).Name}>, но ничего не было выброшено."
                : message;
            throw new AssertionException(noMsg);
        }

        // 8. ThrowsAsync — проверка выброса исключения в асинхронном методе
        public static async Task<TException> ThrowsAsync<TException>(Func<Task> action, string message = "")
            where TException : Exception
        {
            try
            {
                await action();
            }
            catch (TException ex)
            {
                return ex;
            }
            catch (Exception ex)
            {
                var msg = string.IsNullOrEmpty(message)
                    ? $"ThrowsAsync провален. Ожидалось <{typeof(TException).Name}>, получено <{ex.GetType().Name}>"
                    : message;
                throw new AssertionException(msg, typeof(TException).Name, ex.GetType().Name);
            }

            var noMsg = string.IsNullOrEmpty(message)
                ? $"ThrowsAsync провален. Ожидалось исключение <{typeof(TException).Name}>, но ничего не было выброшено."
                : message;
            throw new AssertionException(noMsg);
        }

        // 9. Contains — проверка вхождения подстроки в строку
        public static void Contains(string expectedSubstring, string actualString, string message = "")
        {
            if (actualString == null || !actualString.Contains(expectedSubstring))
            {
                var msg = string.IsNullOrEmpty(message)
                    ? $"Contains провален. Подстрока <{expectedSubstring}> не найдена в <{actualString ?? "null"}>"
                    : message;
                throw new AssertionException(msg);
            }
        }

        // 10. CollectionContains — проверка наличия элемента в коллекции
        public static void CollectionContains<T>(T expected, IEnumerable<T> collection, string message = "")
        {
            if (collection == null || !collection.Contains(expected))
            {
                var msg = string.IsNullOrEmpty(message)
                    ? $"CollectionContains провален. Элемент <{expected}> не найден в коллекции."
                    : message;
                throw new AssertionException(msg);
            }
        }

        // 11. IsEmpty — проверка пустоты коллекции
        public static void IsEmpty<T>(IEnumerable<T> collection, string message = "")
        {
            if (collection == null || collection.Any())
            {
                var msg = string.IsNullOrEmpty(message)
                    ? "IsEmpty провален. Коллекция не пуста."
                    : message;
                throw new AssertionException(msg);
            }
        }

        // 12. IsNotEmpty — проверка непустоты коллекции
        public static void IsNotEmpty<T>(IEnumerable<T> collection, string message = "")
        {
            if (collection == null || !collection.Any())
            {
                var msg = string.IsNullOrEmpty(message)
                    ? "IsNotEmpty провален. Коллекция пуста."
                    : message;
                throw new AssertionException(msg);
            }
        }

        // 13. Greater — проверка, что значение больше порога
        public static void Greater(double value, double threshold, string message = "")
        {
            if (value <= threshold)
            {
                var msg = string.IsNullOrEmpty(message)
                    ? $"Greater провален. <{value}> не больше <{threshold}>"
                    : message;
                throw new AssertionException(msg, $"> {threshold}", value.ToString());
            }
        }

        // 14. Less — проверка, что значение меньше порога
        public static void Less(double value, double threshold, string message = "")
        {
            if (value >= threshold)
            {
                var msg = string.IsNullOrEmpty(message)
                    ? $"Less провален. <{value}> не меньше <{threshold}>"
                    : message;
                throw new AssertionException(msg, $"< {threshold}", value.ToString());
            }
        }

        // 15. IsInstanceOfType — проверка типа объекта
        public static void IsInstanceOfType(object obj, Type expectedType, string message = "")
        {
            if (obj == null || !expectedType.IsInstanceOfType(obj))
            {
                var actualType = obj?.GetType().Name ?? "null";
                var msg = string.IsNullOrEmpty(message)
                    ? $"IsInstanceOfType провален. Ожидался тип <{expectedType.Name}>, получен <{actualType}>"
                    : message;
                throw new AssertionException(msg, expectedType.Name, actualType);
            }
        }

        // 16. Fail — безусловный провал теста
        public static void Fail(string message = "")
        {
            var msg = string.IsNullOrEmpty(message) ? "Тест провален вызовом Assert.Fail()" : message;
            throw new AssertionException(msg);
        }
    }
}
