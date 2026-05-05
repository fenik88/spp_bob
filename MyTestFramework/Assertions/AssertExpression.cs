using System;
using System.Linq.Expressions;
using System.Text;
using MyTestFramework.Exceptions;

namespace MyTestFramework.Assertions
{
    /// <summary>
    /// ЛР4 (дополнительно): Assert.That принимает дерево выражений.
    /// При сбое разбирает дерево и выводит детальную информацию:
    /// значения операндов, оператор, структуру выражения.
    /// </summary>
    public static class AssertExpression
    {
        /// <summary>
        /// Проверяет лямбда-выражение. При провале выводит детали:
        /// оператор, левый и правый операнд с их значениями.
        /// Пример: Assert.That(() => calc.Add(2,3) == 5)
        /// </summary>
        public static void That(Expression<Func<bool>> expression, string message = "")
        {
            // Компилируем и выполняем
            bool result;
            try
            {
                result = expression.Compile()();
            }
            catch (Exception ex)
            {
                throw new AssertionException(
                    $"Assert.That: исключение при выполнении выражения: {ex.Message}");
            }

            if (!result)
            {
                var details = AnalyzeExpression(expression.Body);
                var msg = string.IsNullOrEmpty(message)
                    ? $"Assert.That провален.\n{details}"
                    : $"{message}\n{details}";
                throw new AssertionException(msg);
            }
        }

        // ── Разбор дерева выражений ───────────────────────────────────────────

        private static string AnalyzeExpression(Expression expr)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"  Выражение:  {expr}");
            sb.AppendLine($"  Тип узла:   {expr.NodeType}");

            switch (expr)
            {
                case BinaryExpression bin:
                    AnalyzeBinary(bin, sb);
                    break;

                case UnaryExpression unary:
                    AnalyzeUnary(unary, sb);
                    break;

                case MethodCallExpression call:
                    AnalyzeMethodCall(call, sb);
                    break;

                default:
                    sb.AppendLine($"  Значение:   {EvalExpression(expr)}");
                    break;
            }

            return sb.ToString();
        }

        private static void AnalyzeBinary(BinaryExpression bin, StringBuilder sb)
        {
            var op = NodeTypeToOperator(bin.NodeType);
            var leftVal  = EvalExpression(bin.Left);
            var rightVal = EvalExpression(bin.Right);

            sb.AppendLine($"  Оператор:   {op}");
            sb.AppendLine($"  Левый:      {bin.Left}  →  [{leftVal}]");
            sb.AppendLine($"  Правый:     {bin.Right}  →  [{rightVal}]");
            sb.AppendLine($"  Структура:  ({leftVal}) {op} ({rightVal})  →  false");
        }

        private static void AnalyzeUnary(UnaryExpression unary, StringBuilder sb)
        {
            var op  = NodeTypeToOperator(unary.NodeType);
            var val = EvalExpression(unary.Operand);

            sb.AppendLine($"  Оператор:   {op}");
            sb.AppendLine($"  Операнд:    {unary.Operand}  →  [{val}]");
        }

        private static void AnalyzeMethodCall(MethodCallExpression call, StringBuilder sb)
        {
            sb.AppendLine($"  Метод:      {call.Method.DeclaringType?.Name}.{call.Method.Name}");

            if (call.Object != null)
            {
                var objVal = EvalExpression(call.Object);
                sb.AppendLine($"  Объект:     {call.Object}  →  [{objVal}]");
            }

            for (int i = 0; i < call.Arguments.Count; i++)
            {
                var argVal = EvalExpression(call.Arguments[i]);
                sb.AppendLine($"  Аргумент {i}: {call.Arguments[i]}  →  [{argVal}]");
            }

            var resultVal = EvalExpression(call);
            sb.AppendLine($"  Результат:  [{resultVal}]  →  ожидалось true");
        }

        private static string EvalExpression(Expression expr)
        {
            try
            {
                var lambda = Expression.Lambda(expr);
                var compiled = lambda.Compile();
                var value = compiled.DynamicInvoke();
                return value?.ToString() ?? "null";
            }
            catch (Exception ex)
            {
                return $"<ошибка вычисления: {ex.Message}>";
            }
        }

        private static string NodeTypeToOperator(ExpressionType nodeType)
        {
            return nodeType switch
            {
                ExpressionType.Equal              => "==",
                ExpressionType.NotEqual           => "!=",
                ExpressionType.GreaterThan        => ">",
                ExpressionType.GreaterThanOrEqual => ">=",
                ExpressionType.LessThan           => "<",
                ExpressionType.LessThanOrEqual    => "<=",
                ExpressionType.AndAlso            => "&&",
                ExpressionType.OrElse             => "||",
                ExpressionType.Not                => "!",
                ExpressionType.Add                => "+",
                ExpressionType.Subtract           => "-",
                ExpressionType.Multiply           => "*",
                ExpressionType.Divide             => "/",
                _                                 => nodeType.ToString()
            };
        }
    }
}
