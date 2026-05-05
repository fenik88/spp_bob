using System;
using System.Text;

namespace CustomThreadPool
{
    /// <summary>
    /// Монитор состояния пула потоков — выводит изменения в консоль.
    /// ЛР3: требование «отображать изменения состояний пула потоков и очереди задач».
    /// </summary>
    public class ThreadPoolMonitor
    {
        private readonly DynamicThreadPool _pool;
        private readonly object _consoleLock = new object();

        public ThreadPoolMonitor(DynamicThreadPool pool)
        {
            _pool = pool;

            // Подписываемся на все события (ЛР4 — подписка на события)
            _pool.ThreadStarted  += OnThreadStarted;
            _pool.ThreadStopped  += OnThreadStopped;
            _pool.TaskCompleted  += OnTaskCompleted;
            _pool.ErrorOccurred  += OnErrorOccurred;
            _pool.ScalingUp      += OnScalingUp;
            _pool.ScalingDown    += OnScalingDown;
            _pool.QueueChanged   += OnQueueChanged;
        }

        private void OnThreadStarted(object sender, ThreadPoolEventArgs e)
        {
            lock (_consoleLock)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.Write($"  [+ПОТОК]  ");
                Console.ResetColor();
                PrintState(e);
            }
        }

        private void OnThreadStopped(object sender, ThreadPoolEventArgs e)
        {
            lock (_consoleLock)
            {
                Console.ForegroundColor = ConsoleColor.DarkYellow;
                Console.Write($"  [-ПОТОК]  ");
                Console.ResetColor();
                PrintState(e);
            }
        }

        private void OnTaskCompleted(object sender, TaskCompletedEventArgs e)
        {
            lock (_consoleLock)
            {
                var result = e.Result;
                if (result == null) return;

                var status = result.Status == MyTestFramework.Runner.TestStatus.Passed
                    ? "✓ PASS" : result.Status == MyTestFramework.Runner.TestStatus.Failed
                    ? "✗ FAIL" : "⊘ SKIP";

                Console.ForegroundColor = result.Status == MyTestFramework.Runner.TestStatus.Passed
                    ? ConsoleColor.Green
                    : result.Status == MyTestFramework.Runner.TestStatus.Failed
                    ? ConsoleColor.Red : ConsoleColor.Yellow;

                Console.Write($"  [{status}]  ");
                Console.ResetColor();
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.Write($"T#{e.ThreadId} ");
                Console.ResetColor();

                var name = !string.IsNullOrEmpty(result.DisplayName) ? result.DisplayName : result.MethodName;
                Console.Write($"{result.ClassName}.{name}");
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.WriteLine($"  [{e.Duration.TotalMilliseconds:F1} мс]");
                Console.ResetColor();
            }
        }

        private void OnErrorOccurred(object sender, ThreadPoolErrorEventArgs e)
        {
            lock (_consoleLock)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.Write($"  [⚠ ОШИБ]  ");
                Console.ResetColor();
                Console.WriteLine($"T#{e.ThreadId} '{e.TestName}': {e.Error.Message}");
            }
        }

        private void OnScalingUp(object sender, ThreadPoolEventArgs e)
        {
            lock (_consoleLock)
            {
                Console.ForegroundColor = ConsoleColor.Cyan;
                Console.Write($"  [↑ SCALE] ");
                Console.ResetColor();
                PrintState(e);
            }
        }

        private void OnScalingDown(object sender, ThreadPoolEventArgs e)
        {
            lock (_consoleLock)
            {
                Console.ForegroundColor = ConsoleColor.DarkCyan;
                Console.Write($"  [↓ SCALE] ");
                Console.ResetColor();
                PrintState(e);
            }
        }

        private void OnQueueChanged(object sender, ThreadPoolEventArgs e)
        {
            // Не выводим каждое изменение очереди чтобы не замусорить вывод
            // Только если очередь стала длинной
            if (e.QueueLength >= 5)
            {
                lock (_consoleLock)
                {
                    Console.ForegroundColor = ConsoleColor.DarkMagenta;
                    Console.Write($"  [ОЧЕРЕДЬ] ");
                    Console.ResetColor();
                    PrintState(e);
                }
            }
        }

        private void PrintState(ThreadPoolEventArgs e)
        {
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.Write($"[потоков={e.ActiveThreads} | очередь={e.QueueLength}] ");
            Console.ResetColor();
            Console.WriteLine(e.Message);
        }

        public void Detach()
        {
            _pool.ThreadStarted  -= OnThreadStarted;
            _pool.ThreadStopped  -= OnThreadStopped;
            _pool.TaskCompleted  -= OnTaskCompleted;
            _pool.ErrorOccurred  -= OnErrorOccurred;
            _pool.ScalingUp      -= OnScalingUp;
            _pool.ScalingDown    -= OnScalingDown;
            _pool.QueueChanged   -= OnQueueChanged;
        }
    }
}
