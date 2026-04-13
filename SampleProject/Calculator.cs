using System;

namespace SampleProject
{
    /// <summary>
    /// Калькулятор с базовыми операциями для демонстрации тестирования.
    /// </summary>
    public class Calculator
    {
        public double Add(double a, double b) => a + b;
        public double Subtract(double a, double b) => a - b;
        public double Multiply(double a, double b) => a * b;

        public double Divide(double a, double b)
        {
            if (b == 0)
                throw new DivideByZeroException("Деление на ноль невозможно.");
            return a / b;
        }

        public int Factorial(int n)
        {
            if (n < 0)
                throw new ArgumentException("Факториал отрицательного числа не определён.");
            if (n == 0 || n == 1) return 1;
            int result = 1;
            for (int i = 2; i <= n; i++)
                result *= i;
            return result;
        }

        public bool IsEven(int number) => number % 2 == 0;
    }
}
