using System;
using System.Collections.Generic;

namespace MyTestFramework.Runner
{
    /// <summary>
    /// Статус результата теста.
    /// </summary>
    public enum TestStatus
    {
        Passed,
        Failed,
        Skipped,
        Error
    }

    /// <summary>
    /// Режим выполнения теста.
    /// </summary>
    public enum ExecutionMode
    {
        Sequential,
        Parallel
    }

    /// <summary>
    /// Результат одного теста.
    /// </summary>
    public class TestResult
    {
        public string ClassName { get; set; }
        public string MethodName { get; set; }
        public string DisplayName { get; set; }
        public TestStatus Status { get; set; }
        public string Message { get; set; }
        public TimeSpan Duration { get; set; }
        public object[] Parameters { get; set; }
        public ExecutionMode Mode { get; set; } = ExecutionMode.Sequential;
        public int ThreadId { get; set; }

        public override string ToString()
        {
            var paramStr = Parameters != null && Parameters.Length > 0
                ? $"({string.Join(", ", Parameters)})"
                : "";
            var name = !string.IsNullOrEmpty(DisplayName) ? DisplayName : MethodName;
            return $"[{Status}] {ClassName}.{name}{paramStr} ({Duration.TotalMilliseconds:F1} мс) {(Status != TestStatus.Passed ? "- " + Message : "")}";
        }
    }

    /// <summary>
    /// Сводка по результатам запуска тестов.
    /// </summary>
    public class TestRunSummary
    {
        public List<TestResult> Results { get; } = new List<TestResult>();
        public int TotalCount => Results.Count;
        public int PassedCount { get; set; }
        public int FailedCount { get; set; }
        public int SkippedCount { get; set; }
        public int ErrorCount { get; set; }
        public TimeSpan TotalDuration { get; set; }
        public ExecutionMode Mode { get; set; } = ExecutionMode.Sequential;
    }
}
