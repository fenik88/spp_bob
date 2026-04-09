using System;
using System.Collections.Generic;
using System.Linq;

namespace SampleProject
{
    /// <summary>
    /// Сервис управления строковыми коллекциями.
    /// </summary>
    public class StringService
    {
        private readonly List<string> _items = new List<string>();

        public void Add(string item)
        {
            if (string.IsNullOrWhiteSpace(item))
                throw new ArgumentException("Элемент не может быть пустым.");
            _items.Add(item);
        }

        public bool Remove(string item) => _items.Remove(item);

        public bool Contains(string item) => _items.Contains(item);

        public int Count => _items.Count;

        public List<string> GetAll() => new List<string>(_items);

        public string GetByIndex(int index)
        {
            if (index < 0 || index >= _items.Count)
                throw new IndexOutOfRangeException($"Индекс {index} выходит за пределы коллекции.");
            return _items[index];
        }

        public List<string> Search(string query)
        {
            return _items.Where(x => x.Contains(query, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        public void Clear() => _items.Clear();

        public string Concatenate(string separator = ", ") => string.Join(separator, _items);
    }
}
