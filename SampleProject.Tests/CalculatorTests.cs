using System;
using MyTestFramework.Attributes;
using MyTestFramework.Assertions;
using SampleProject;

namespace SampleProject.Tests
{
    /// <summary>
    /// Тесты калькулятора — демонстрация различных атрибутов и assert-ов.
    /// </summary>
    [TestClassInfo("Тесты класса Calculator", Author = "Student")]
    public class CalculatorTests
    {
        private Calculator _calc;

        [BeforeEach]
        public void Setup()
        {
            _calc = new Calculator();
        }

        // --- AreEqual ---
        [TestMethod]
        [TestMethodInfo("Сложение 2+3=5", "Проверка базового сложения")]
        public void Add_TwoPlusThree_ReturnsFive()
        {
            var result = _calc.Add(2, 3);
            Assert.AreEqual(5.0, result);
        }

        // --- AreNotEqual ---
        [TestMethod]
        public void Subtract_FiveMinusThree_NotZero()
        {
            var result = _calc.Subtract(5, 3);
            Assert.AreNotEqual(0.0, result);
        }

        // --- IsTrue ---
        [TestMethod]
        public void IsEven_FourIsEven_ReturnsTrue()
        {
            Assert.IsTrue(_calc.IsEven(4));
        }

        // --- IsFalse ---
        [TestMethod]
        public void IsEven_ThreeIsNotEven_ReturnsFalse()
        {
            Assert.IsFalse(_calc.IsEven(3));
        }

        // --- Greater ---
        [TestMethod]
        public void Multiply_ThreeTimesFour_GreaterThanTen()
        {
            var result = _calc.Multiply(3, 4);
            Assert.Greater(result, 10);
        }

        // --- Less ---
        [TestMethod]
        public void Add_OneAndOne_LessThanFive()
        {
            var result = _calc.Add(1, 1);
            Assert.Less(result, 5);
        }

        // --- Throws (проверка исключения) ---
        [TestMethod]
        public void Divide_ByZero_ThrowsDivideByZero()
        {
            Assert.Throws<DivideByZeroException>(() => _calc.Divide(10, 0));
        }

        // --- ExpectedException (через атрибут) ---
        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void Factorial_NegativeNumber_ThrowsArgumentException()
        {
            _calc.Factorial(-1);
        }

        // --- Параметризованный тест (TestCase) ---
        [TestMethod]
        [TestMethodInfo("Факториал параметризованный")]
        [TestCase(0, 1)]
        [TestCase(1, 1)]
        [TestCase(5, 120)]
        [TestCase(6, 720)]
        public void Factorial_VariousInputs_ReturnsExpected(int input, int expected)
        {
            var result = _calc.Factorial(input);
            Assert.AreEqual(expected, result);
        }

        // --- IsInstanceOfType ---
        [TestMethod]
        public void Calculator_IsCorrectType()
        {
            Assert.IsInstanceOfType(_calc, typeof(Calculator));
        }
    }
}
