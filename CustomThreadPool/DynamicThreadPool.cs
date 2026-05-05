using System;
using System.Collections.Generic;
using System.Threading;
using MyTestFramework.Runner;

namespace CustomThreadPool
{
    // ── События ЛР4 ──────────────────────────────────────────────────────────

    public class ThreadPoolEventArgs : EventArgs
    {
        public int ActiveThreads { get; }
        public int QueueLength { get; }
        public string Message { get; }
        public DateTime Timestamp { get; } = DateTime.Now;

        public ThreadPoolEventArgs(int activeThreads, int queueLength, string message)
        {
            ActiveThreads = activeThreads;
            QueueLength   = queueLength;
            Message       = message;
        }
    }

    public class TaskCompletedEventArgs : EventArgs
    {
        public TestResult Result { get; }
        public int ThreadId { get; }
        public TimeSpan Duration { get; }

        public TaskCompletedEventArgs(TestResult result, int threadId, TimeSpan duration)
        {
            Result   = result;
            ThreadId = threadId;
            Duration = duration;
        }
    }

    public class ThreadPoolErrorEventArgs : EventArgs
    {
        public Exception Error { get; }
        public int ThreadId { get; }
        public string TestName { get; }

        public ThreadPoolErrorEventArgs(Exception error, int threadId, string testName)
        {
            Error    = error;
            ThreadId = threadId;
            TestName = testName;
        }
    }

    // ── Задача для пула ───────────────────────────────────────────────────────

    public class TestTask
    {
        public string Name { get; }
        public Action<TestTask> Execute { get; }
        public TestResult Result { get; set; }
        public DateTime EnqueuedAt { get; } = DateTime.Now;

        public TestTask(string name, Action<TestTask> execute)
        {
            Name    = name;
            Execute = execute;
        }
    }

    // ── Собственный пул потоков ───────────────────────────────────────────────

    /// <summary>
    /// Собственный динамически масштабируемый пул потоков.
    /// ЛР3: без ThreadPool/Task.Run — только Thread, Mutex, Semaphore, Monitor.
    /// ЛР4: события ThreadStarted, ThreadStopped, TaskCompleted, ErrorOccurred, ScalingUp, ScalingDown.
    /// </summary>
    public class DynamicThreadPool : IDisposable
    {
        // ── Конфигурация ──────────────────────────────────────────────────────
        public int MinThreads      { get; }
        public int MaxThreads      { get; }
        public int IdleTimeoutMs   { get; }    // время простоя до удаления потока
        public int ScaleUpQueueLen { get; }    // длина очереди для создания нового потока
        public int WatchdogMs      { get; }    // интервал watchdog для зависших потоков
        public int HangTimeoutMs   { get; }    // время после которого поток считается зависшим

        // ── Очередь и синхронизация ───────────────────────────────────────────
        private readonly Queue<TestTask>  _queue      = new Queue<TestTask>();
        private readonly object           _queueLock  = new object();
        private readonly Semaphore        _semaphore;           // сигнализирует о наличии задач
        private readonly Mutex            _scaleMutex = new Mutex(); // защита масштабирования

        // ── Потоки ────────────────────────────────────────────────────────────
        private readonly List<WorkerThread> _workers    = new List<WorkerThread>();
        private readonly object             _workersLock = new object();
        private volatile bool               _disposed    = false;

        // ── Статистика ────────────────────────────────────────────────────────
        private int _totalProcessed = 0;
        private int _totalErrors    = 0;

        public int ActiveThreadCount  { get { lock (_workersLock) return _workers.Count; } }
        public int QueueLength        { get { lock (_queueLock)   return _queue.Count;   } }
        public int TotalProcessed     => _totalProcessed;
        public int TotalErrors        => _totalErrors;

        // ── События (ЛР4) ─────────────────────────────────────────────────────
        public event EventHandler<ThreadPoolEventArgs> ThreadStarted;
        public event EventHandler<ThreadPoolEventArgs> ThreadStopped;
        public event EventHandler<TaskCompletedEventArgs> TaskCompleted;
        public event EventHandler<ThreadPoolErrorEventArgs> ErrorOccurred;
        public event EventHandler<ThreadPoolEventArgs> ScalingUp;
        public event EventHandler<ThreadPoolEventArgs> ScalingDown;
        public event EventHandler<ThreadPoolEventArgs> QueueChanged;

        // ── Watchdog ──────────────────────────────────────────────────────────
        private Thread _watchdogThread;

        public DynamicThreadPool(
            int minThreads    = 2,
            int maxThreads    = 8,
            int idleTimeoutMs = 3000,
            int scaleUpQueue  = 3,
            int watchdogMs    = 2000,
            int hangTimeoutMs = 10000)
        {
            MinThreads      = minThreads;
            MaxThreads      = maxThreads;
            IdleTimeoutMs   = idleTimeoutMs;
            ScaleUpQueueLen = scaleUpQueue;
            WatchdogMs      = watchdogMs;
            HangTimeoutMs   = hangTimeoutMs;

            // Семафор инициализируем с 0 — сигналы будем добавлять при постановке задач
            _semaphore = new Semaphore(0, int.MaxValue);

            // Запускаем минимальное количество потоков
            for (int i = 0; i < MinThreads; i++)
                StartWorker();

            // Запускаем watchdog
            _watchdogThread = new Thread(WatchdogLoop) { IsBackground = true, Name = "Watchdog" };
            _watchdogThread.Start();
        }

        // ── Постановка задачи в очередь ───────────────────────────────────────

        public void Enqueue(TestTask task)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(DynamicThreadPool));

            lock (_queueLock)
            {
                _queue.Enqueue(task);
            }

            _semaphore.Release(1); // сигнализируем что есть работа

            OnQueueChanged($"Задача '{task.Name}' добавлена в очередь");

            // Динамическое масштабирование вверх
            TryScaleUp();
        }

        // ── Масштабирование вверх ─────────────────────────────────────────────

        private void TryScaleUp()
        {
            if (!_scaleMutex.WaitOne(0)) return; // не блокируем если уже масштабируемся
            try
            {
                int queueLen;
                int threadCount;
                lock (_queueLock)    queueLen    = _queue.Count;
                lock (_workersLock)  threadCount = _workers.Count;

                if (queueLen >= ScaleUpQueueLen && threadCount < MaxThreads)
                {
                    OnScalingUp($"Очередь={queueLen}, потоков={threadCount} → создаём новый поток");
                    StartWorker();
                }
            }
            finally
            {
                _scaleMutex.ReleaseMutex();
            }
        }

        // ── Запуск рабочего потока ────────────────────────────────────────────

        private void StartWorker()
        {
            var worker = new WorkerThread();
            lock (_workersLock) _workers.Add(worker);

            worker.Thread = new Thread(() => WorkerLoop(worker))
            {
                IsBackground = true,
                Name = $"Worker-{worker.Id}"
            };
            worker.Thread.Start();

            OnThreadStarted($"Поток {worker.Thread.Name} запущен (всего: {ActiveThreadCount})");
        }

        // ── Основной цикл рабочего потока ─────────────────────────────────────

        private void WorkerLoop(WorkerThread worker)
        {
            while (!_disposed)
            {
                // Ждём сигнала о наличии задачи с таймаутом (для idle-сжатия)
                bool signaled = _semaphore.WaitOne(IdleTimeoutMs);

                if (_disposed) break;

                if (!signaled)
                {
                    // Таймаут истёк — проверяем можно ли завершить поток (idle)
                    if (CanRemoveWorker())
                    {
                        RemoveWorker(worker, "простой");
                        return;
                    }
                    continue;
                }

                // Берём задачу из очереди
                TestTask task = null;
                lock (_queueLock)
                {
                    if (_queue.Count > 0)
                        task = _queue.Dequeue();
                }

                if (task == null) continue;

                // Выполняем задачу
                worker.CurrentTask = task;
                worker.TaskStartedAt = DateTime.Now;

                var sw = System.Diagnostics.Stopwatch.StartNew();
                try
                {
                    task.Execute(task);
                    sw.Stop();
                    Interlocked.Increment(ref _totalProcessed);

                    OnTaskCompleted(task.Result, worker.Thread.ManagedThreadId, sw.Elapsed);
                }
                catch (Exception ex)
                {
                    sw.Stop();
                    Interlocked.Increment(ref _totalErrors);
                    OnErrorOccurred(ex, worker.Thread.ManagedThreadId, task.Name);

                    // Отказоустойчивость: логируем ошибку, поток продолжает работу
                }
                finally
                {
                    worker.CurrentTask   = null;
                    worker.TaskStartedAt = DateTime.MinValue;
                }
            }
        }

        // ── Удаление потока (idle-сжатие) ─────────────────────────────────────

        private bool CanRemoveWorker()
        {
            lock (_workersLock)
                return _workers.Count > MinThreads;
        }

        private void RemoveWorker(WorkerThread worker, string reason)
        {
            lock (_workersLock)
            {
                if (_workers.Count <= MinThreads) return; // защита от удаления до минимума
                _workers.Remove(worker);
            }
            OnThreadStopped($"Поток {worker.Thread?.Name} завершён ({reason}, осталось: {ActiveThreadCount})");
            OnScalingDown($"Потоков после сжатия: {ActiveThreadCount}");
        }

        // ── Watchdog: замена зависших потоков ─────────────────────────────────

        private void WatchdogLoop()
        {
            while (!_disposed)
            {
                Thread.Sleep(WatchdogMs);
                if (_disposed) break;

                var now = DateTime.Now;
                List<WorkerThread> hung;

                lock (_workersLock)
                {
                    hung = _workers.FindAll(w =>
                        w.CurrentTask != null &&
                        w.TaskStartedAt != DateTime.MinValue &&
                        (now - w.TaskStartedAt).TotalMilliseconds > HangTimeoutMs);
                }

                foreach (var w in hung)
                {
                    OnErrorOccurred(
                        new TimeoutException($"Поток завис на задаче '{w.CurrentTask?.Name}'"),
                        w.Thread?.ManagedThreadId ?? -1,
                        w.CurrentTask?.Name ?? "unknown");

                    // Прерываем зависший поток и запускаем замену
                    try { w.Thread?.Interrupt(); } catch { }

                    lock (_workersLock) _workers.Remove(w);
                    OnThreadStopped($"Зависший поток {w.Thread?.Name} прерван");

                    if (!_disposed)
                    {
                        StartWorker(); // замена зависшего
                        OnThreadStarted($"Замена зависшего потока запущена");
                    }
                }
            }
        }

        // ── Ожидание завершения всех задач ────────────────────────────────────

        public void WaitAll(int timeoutMs = 60000)
        {
            var deadline = DateTime.Now.AddMilliseconds(timeoutMs);
            while (DateTime.Now < deadline)
            {
                int qLen, busy;
                lock (_queueLock)   qLen = _queue.Count;
                lock (_workersLock) busy = _workers.FindAll(w => w.CurrentTask != null).Count;

                if (qLen == 0 && busy == 0) return;
                Thread.Sleep(50);
            }
        }

        // ── Вспомогательные методы событий ───────────────────────────────────

        private void OnThreadStarted(string msg) =>
            ThreadStarted?.Invoke(this, new ThreadPoolEventArgs(ActiveThreadCount, QueueLength, msg));

        private void OnThreadStopped(string msg) =>
            ThreadStopped?.Invoke(this, new ThreadPoolEventArgs(ActiveThreadCount, QueueLength, msg));

        private void OnTaskCompleted(TestResult result, int threadId, TimeSpan duration) =>
            TaskCompleted?.Invoke(this, new TaskCompletedEventArgs(result, threadId, duration));

        private void OnErrorOccurred(Exception ex, int threadId, string testName)
        {
            ErrorOccurred?.Invoke(this, new ThreadPoolErrorEventArgs(ex, threadId, testName));
        }

        private void OnScalingUp(string msg) =>
            ScalingUp?.Invoke(this, new ThreadPoolEventArgs(ActiveThreadCount, QueueLength, msg));

        private void OnScalingDown(string msg) =>
            ScalingDown?.Invoke(this, new ThreadPoolEventArgs(ActiveThreadCount, QueueLength, msg));

        private void OnQueueChanged(string msg) =>
            QueueChanged?.Invoke(this, new ThreadPoolEventArgs(ActiveThreadCount, QueueLength, msg));

        // ── IDisposable ───────────────────────────────────────────────────────

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            // Разбудим все потоки чтобы они могли завершиться
            try { _semaphore.Release(MaxThreads * 2); } catch { }

            lock (_workersLock)
            {
                foreach (var w in _workers)
                    try { w.Thread?.Join(500); } catch { }
                _workers.Clear();
            }

            _scaleMutex.Dispose();
            _semaphore.Dispose();
        }

        // ── Вложенный класс рабочего потока ──────────────────────────────────

        private class WorkerThread
        {
            private static int _idCounter = 0;
            public int Id { get; } = Interlocked.Increment(ref _idCounter);
            public Thread Thread { get; set; }
            public TestTask CurrentTask { get; set; }
            public DateTime TaskStartedAt { get; set; } = DateTime.MinValue;
        }
    }
}
