using System;
using System.IO;
using System.Linq;
using System.Text;

namespace MyTestFramework.Runner
{
    /// <summary>
    /// Генератор отчётов по результатам тестов (консоль + файл).
    /// Поддерживает вывод информации о режиме (sequential/parallel) и потоках.
    /// </summary>
    public static class ReportGenerator
    {
        public static void PrintToConsole(TestRunSummary summary, bool showThreadInfo = false)
        {
            Console.OutputEncoding = Encoding.UTF8;

            var modeLabel = summary.Mode == ExecutionMode.Parallel ? "ПАРАЛЛЕЛЬНЫЙ" : "ПОСЛЕДОВАТЕЛЬНЫЙ";

            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("╔══════════════════════════════════════════════════════════╗");
            Console.WriteLine($"║   РЕЗУЛЬТАТЫ ТЕСТИРОВАНИЯ [{modeLabel,-14}]       ║");
            Console.WriteLine("╚══════════════════════════════════════════════════════════╝");
            Console.ResetColor();
            Console.WriteLine();

            foreach (var result in summary.Results)
            {
                switch (result.Status)
                {
                    case TestStatus.Passed:
                        Console.ForegroundColor = ConsoleColor.Green;
                        Console.Write("  ✓ PASS ");
                        break;
                    case TestStatus.Failed:
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.Write("  ✗ FAIL ");
                        break;
                    case TestStatus.Skipped:
                        Console.ForegroundColor = ConsoleColor.Yellow;
                        Console.Write("  ⊘ SKIP ");
                        break;
                    case TestStatus.Error:
                        Console.ForegroundColor = ConsoleColor.Magenta;
                        Console.Write("  ⚠ ERR  ");
                        break;
                }
                Console.ResetColor();

                var name = !string.IsNullOrEmpty(result.DisplayName) ? result.DisplayName : result.MethodName;
                var paramStr = result.Parameters != null && result.Parameters.Length > 0
                    ? $"({string.Join(", ", result.Parameters)})"
                    : "";

                Console.Write($"{result.ClassName}.{name}{paramStr}");
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.Write($"  [{result.Duration.TotalMilliseconds:F1} мс]");

                if (showThreadInfo && result.Mode == ExecutionMode.Parallel)
                {
                    Console.ForegroundColor = ConsoleColor.DarkCyan;
                    Console.Write($" T#{result.ThreadId}");
                }

                Console.ResetColor();

                if (result.Status != TestStatus.Passed)
                {
                    Console.ForegroundColor = ConsoleColor.DarkYellow;
                    Console.Write($"  → {result.Message}");
                    Console.ResetColor();
                }

                Console.WriteLine();
            }

            Console.WriteLine();
            Console.WriteLine("──────────────────────────────────────────────────────────");
            Console.ForegroundColor = ConsoleColor.White;
            Console.Write($"  Всего: {summary.TotalCount}  ");
            Console.ForegroundColor = ConsoleColor.Green;
            Console.Write($"Пройдено: {summary.PassedCount}  ");
            Console.ForegroundColor = ConsoleColor.Red;
            Console.Write($"Провалено: {summary.FailedCount}  ");
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.Write($"Пропущено: {summary.SkippedCount}  ");
            Console.ForegroundColor = ConsoleColor.Magenta;
            Console.WriteLine($"Ошибки: {summary.ErrorCount}");
            Console.ResetColor();
            Console.WriteLine($"  Общее время: {summary.TotalDuration.TotalSeconds:F3} сек  [{modeLabel}]");
            Console.WriteLine("──────────────────────────────────────────────────────────");
        }

        /// <summary>
        /// Выводит сравнительную таблицу последовательного и параллельного запуска.
        /// </summary>
        public static void PrintComparison(TestRunSummary sequential, TestRunSummary parallel)
        {
            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("╔══════════════════════════════════════════════════════════════╗");
            Console.WriteLine("║          СРАВНЕНИЕ: ПОСЛЕДОВАТЕЛЬНЫЙ vs ПАРАЛЛЕЛЬНЫЙ         ║");
            Console.WriteLine("╚══════════════════════════════════════════════════════════════╝");
            Console.ResetColor();
            Console.WriteLine();

            double seqSec  = sequential.TotalDuration.TotalSeconds;
            double parSec  = parallel.TotalDuration.TotalSeconds;
            double speedup = seqSec > 0 ? seqSec / parSec : 1.0;
            double saved   = seqSec - parSec;

            Console.WriteLine($"  {"Режим",-25} {"Время (сек)",-15} {"Тестов",-10} {"Пройдено",-10} {"Провалено"}");
            Console.WriteLine($"  {"─────",-25} {"──────────",-15} {"──────",-10} {"────────",-10} {"─────────"}");

            Console.ForegroundColor = ConsoleColor.White;
            Console.WriteLine($"  {"Последовательный",-25} {seqSec,-15:F3} {sequential.TotalCount,-10} {sequential.PassedCount,-10} {sequential.FailedCount}");
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"  {"Параллельный",-25} {parSec,-15:F3} {parallel.TotalCount,-10} {parallel.PassedCount,-10} {parallel.FailedCount}");
            Console.ResetColor();

            Console.WriteLine();
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"  Ускорение:       x{speedup:F2}");
            Console.WriteLine($"  Сэкономлено:     {saved:F3} сек ({(saved / seqSec * 100):F1}%)");
            Console.ForegroundColor = ConsoleColor.DarkCyan;
            Console.WriteLine($"  Использовано ЦП: {Environment.ProcessorCount} потоков");
            Console.ResetColor();
            Console.WriteLine();

            if (speedup >= 1.5)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("  ✓ Параллельный запуск значительно быстрее!");
            }
            else if (speedup > 1.0)
            {
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine("  ~ Параллельный запуск немного быстрее.");
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.DarkYellow;
                Console.WriteLine("  ~ Ускорение незначительно (тесты слишком быстрые или накладные расходы потоков).");
            }
            Console.ResetColor();
            Console.WriteLine();
        }

        public static void SaveToFile(TestRunSummary summary, string filePath, bool showThreadInfo = false)
        {
            var sb = new StringBuilder();
            var modeLabel = summary.Mode == ExecutionMode.Parallel ? "ПАРАЛЛЕЛЬНЫЙ" : "ПОСЛЕДОВАТЕЛЬНЫЙ";

            sb.AppendLine("============================================================");
            sb.AppendLine($"           РЕЗУЛЬТАТЫ ТЕСТИРОВАНИЯ [{modeLabel}]");
            sb.AppendLine($"           Дата: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine("============================================================");
            sb.AppendLine();

            foreach (var result in summary.Results)
            {
                var statusTag = result.Status switch
                {
                    TestStatus.Passed  => "[PASS]",
                    TestStatus.Failed  => "[FAIL]",
                    TestStatus.Skipped => "[SKIP]",
                    TestStatus.Error   => "[ERR ]",
                    _                  => "[????]"
                };

                var name     = !string.IsNullOrEmpty(result.DisplayName) ? result.DisplayName : result.MethodName;
                var paramStr = result.Parameters != null && result.Parameters.Length > 0
                    ? $"({string.Join(", ", result.Parameters)})"
                    : "";
                var threadStr = showThreadInfo ? $" T#{result.ThreadId}" : "";

                sb.Append($"  {statusTag} {result.ClassName}.{name}{paramStr}  [{result.Duration.TotalMilliseconds:F1} мс]{threadStr}");

                if (result.Status != TestStatus.Passed)
                    sb.Append($"  -> {result.Message}");

                sb.AppendLine();
            }

            sb.AppendLine();
            sb.AppendLine("------------------------------------------------------------");
            sb.AppendLine($"  Всего: {summary.TotalCount}  Пройдено: {summary.PassedCount}  Провалено: {summary.FailedCount}  Пропущено: {summary.SkippedCount}  Ошибки: {summary.ErrorCount}");
            sb.AppendLine($"  Общее время: {summary.TotalDuration.TotalSeconds:F3} сек  [{modeLabel}]");
            sb.AppendLine("------------------------------------------------------------");

            File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
        }

        public static void SaveComparisonToFile(TestRunSummary sequential, TestRunSummary parallel, string filePath)
        {
            var sb = new StringBuilder();
            double seqSec  = sequential.TotalDuration.TotalSeconds;
            double parSec  = parallel.TotalDuration.TotalSeconds;
            double speedup = seqSec > 0 ? seqSec / parSec : 1.0;
            double saved   = seqSec - parSec;

            sb.AppendLine("============================================================");
            sb.AppendLine("     СРАВНЕНИЕ: ПОСЛЕДОВАТЕЛЬНЫЙ vs ПАРАЛЛЕЛЬНЫЙ");
            sb.AppendLine($"     Дата: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine("============================================================");
            sb.AppendLine();
            sb.AppendLine($"  {"Режим",-25} {"Время (сек)",-15} {"Тестов",-10} {"Пройдено",-10} {"Провалено"}");
            sb.AppendLine($"  {"─────",-25} {"──────────",-15} {"──────",-10} {"────────",-10} {"─────────"}");
            sb.AppendLine($"  {"Последовательный",-25} {seqSec,-15:F3} {sequential.TotalCount,-10} {sequential.PassedCount,-10} {sequential.FailedCount}");
            sb.AppendLine($"  {"Параллельный",-25} {parSec,-15:F3} {parallel.TotalCount,-10} {parallel.PassedCount,-10} {parallel.FailedCount}");
            sb.AppendLine();
            sb.AppendLine($"  Ускорение:       x{speedup:F2}");
            sb.AppendLine($"  Сэкономлено:     {saved:F3} сек ({(saved / seqSec * 100):F1}%)");
            sb.AppendLine($"  Использовано ЦП: {Environment.ProcessorCount} потоков");
            sb.AppendLine("============================================================");

            File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
        }
    }
}
