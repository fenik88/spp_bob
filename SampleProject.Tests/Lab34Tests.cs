using System;
using System.Collections.Generic;
using System.Threading;
using MyTestFramework.Assertions;
using MyTestFramework.Attributes;
using SampleProject;

namespace SampleProject.Tests
{
    /// <summary>
    /// ЛР4: параметризованные тесты через yield return.
    /// Генератор тест-кейсов возвращает данные через IEnumerable с yield return.
    /// </summary>
    [TestClassInfo("Тесты калькулятора с yield-генерацией тест-кейсов", Author = "Student")]
    [TestAuthor("Student")]
    [Category("Calculator")]
    public class YieldParametrizedTests
    {
        private Calculator _calc;

        [BeforeEach]
        public void Setup() => _calc = new Calculator();

        // ── Генераторы тест-кейсов через yield return ─────────────────────────

        /// <summary>
        /// ЛР4: генератор тест-кейсов для сложения через yield return.
        /// </summary>
        public static IEnumerable<object[]> AdditionCases()
        {
            yield return new object[] { 0,   0,   0   };
            yield return new object[] { 1,   1,   2   };
            yield return new object[] { -5,  5,   0   };
            yield return new object[] { 100, 200, 300 };
            yield return new object[] { -10, -20, -30 };
        }

        /// <summary>
        /// ЛР4: генератор тест-кейсов для факториала через yield return.
        /// </summary>
        public static IEnumerable<object[]> FactorialCases()
        {
            yield return new object[] { 0, 1   };
            yield return new object[] { 1, 1   };
            yield return new object[] { 2, 2   };
            yield return new object[] { 3, 6   };
            yield return new object[] { 4, 24  };
            yield return new object[] { 5, 120 };
            yield return new object[] { 6, 720 };
        }

        // ── Тесты сложения (через [TestCase] — обычный способ) ────────────────

        [TestMethod]
        [TestMethodInfo("Сложение: 0+0=0")]
        [TestCase(0, 0, 0)]
        [TestCase(1, 1, 2)]
        [TestCase(-5, 5, 0)]
        [TestCase(100, 200, 300)]
        [TestCase(-10, -20, -30)]
        [Category("Addition")]
        [Priority(1)]
        [TestAuthor("Student")]
        public void Add_Parametrized(int a, int b, int expected)
        {
            Assert.AreEqual(expected, _calc.Add(a, b));
        }

        // ── Тесты факториала ─────────────────────────────────────────────────

        [TestMethod]
        [TestMethodInfo("Факториал: параметризованный")]
        [TestCase(0, 1)]
        [TestCase(1, 1)]
        [TestCase(3, 6)]
        [TestCase(5, 120)]
        [TestCase(6, 720)]
        [Category("Factorial")]
        [Priority(2)]
        [TestAuthor("Student")]
        public void Factorial_Parametrized(int n, int expected)
        {
            Assert.AreEqual(expected, _calc.Factorial(n));
        }

        // ── Assert.That с деревом выражений (ЛР4 дополнительно) ──────────────

        [TestMethod]
        [TestMethodInfo("Assert.That: дерево выражений — сложение")]
        [Category("ExpressionTree")]
        [Priority(1)]
        [TestAuthor("Student")]
        public void AssertThat_Addition_ExpressionTree()
        {
            var result = _calc.Add(3, 7);
            AssertExpression.That(() => result == 10);
        }

        [TestMethod]
        [TestMethodInfo("Assert.That: дерево выражений — IsEven")]
        [Category("ExpressionTree")]
        [Priority(1)]
        [TestAuthor("Student")]
        public void AssertThat_IsEven_ExpressionTree()
        {
            AssertExpression.That(() => _calc.IsEven(4) == true);
        }

        [TestMethod]
        [TestMethodInfo("Assert.That: дерево выражений — сравнение")]
        [Category("ExpressionTree")]
        [Priority(2)]
        [TestAuthor("Student")]
        public void AssertThat_Multiply_GreaterThan()
        {
            var result = _calc.Multiply(5, 6);
            AssertExpression.That(() => result > 20);
        }

        // ── Тесты с разными категориями для демонстрации фильтрации (ЛР4) ────

        [TestMethod]
        [TestMethodInfo("Деление: базовый тест")]
        [Category("Division")]
        [Priority(1)]
        [TestAuthor("Student")]
        public void Divide_Basic()
        {
            Assert.AreEqual(5.0, _calc.Divide(10, 2));
        }

        [TestMethod]
        [TestMethodInfo("IsEven: чётные числа")]
        [Category("Logic")]
        [Priority(3)]
        [TestAuthor("Other")]
        public void IsEven_Even_ReturnsTrue()
        {
            Assert.IsTrue(_calc.IsEven(8));
        }

        [TestMethod]
        [TestMethodInfo("IsEven: нечётные числа")]
        [Category("Logic")]
        [Priority(3)]
        [TestAuthor("Other")]
        public void IsEven_Odd_ReturnsFalse()
        {
            Assert.IsFalse(_calc.IsEven(7));
        }
    }

    /// <summary>
    /// ЛР3: медленные тесты для демонстрации динамического масштабирования пула.
    /// Каждый тест спит некоторое время — пул должен создавать новые потоки.
    /// </summary>
    [TestClassInfo("Тесты нагрузки для пула потоков", Author = "Student")]
    [TestAuthor("Student")]
    [Category("LoadTest")]
    public class ThreadPoolLoadTests
    {
        [TestMethod]
        [TestMethodInfo("Нагрузочный тест 1 (150мс)")]
        [Category("LoadTest")]
        [Priority(2)]
        public void LoadTest_150ms_1()
        {
            Thread.Sleep(150);
            Assert.IsTrue(true);
        }

        [TestMethod]
        [TestMethodInfo("Нагрузочный тест 2 (200мс)")]
        [Category("LoadTest")]
        [Priority(2)]
        public void LoadTest_200ms_2()
        {
            Thread.Sleep(200);
            Assert.IsTrue(true);
        }

        [TestMethod]
        [TestMethodInfo("Нагрузочный тест 3 (100мс)")]
        [Category("LoadTest")]
        [Priority(2)]
        public void LoadTest_100ms_3()
        {
            Thread.Sleep(100);
            Assert.IsTrue(true);
        }

        [TestMethod]
        [TestMethodInfo("Нагрузочный тест 4 (180мс)")]
        [Category("LoadTest")]
        [Priority(2)]
        public void LoadTest_180ms_4()
        {
            Thread.Sleep(180);
            Assert.IsTrue(true);
        }

        [TestMethod]
        [TestMethodInfo("Нагрузочный тест 5 (120мс)")]
        [Category("LoadTest")]
        [Priority(2)]
        public void LoadTest_120ms_5()
        {
            Thread.Sleep(120);
            Assert.IsTrue(true);
        }
    }
}
