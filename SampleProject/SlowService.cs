using System;
using System.Threading;
using System.Threading.Tasks;

namespace SampleProject
{
    /// <summary>
    /// Сервис с медленными операциями — для демонстрации ускорения при параллельном запуске.
    /// </summary>
    public class SlowService
    {
        /// <summary>Имитирует обращение к "базе данных" (200 мс)</summary>
        public int QueryDatabase(int id)
        {
            Thread.Sleep(200);
            return id * 10;
        }

        /// <summary>Имитирует HTTP-запрос (150 мс)</summary>
        public string FetchFromApi(string endpoint)
        {
            Thread.Sleep(150);
            return $"response_from_{endpoint}";
        }

        /// <summary>Имитирует обработку файла (180 мс)</summary>
        public bool ProcessFile(string filename)
        {
            Thread.Sleep(180);
            return filename.EndsWith(".txt");
        }

        /// <summary>Асинхронный аналог QueryDatabase</summary>
        public async Task<int> QueryDatabaseAsync(int id)
        {
            await Task.Delay(200);
            return id * 10;
        }

        /// <summary>Асинхронный аналог FetchFromApi</summary>
        public async Task<string> FetchFromApiAsync(string endpoint)
        {
            await Task.Delay(150);
            return $"response_from_{endpoint}";
        }
    }
}
