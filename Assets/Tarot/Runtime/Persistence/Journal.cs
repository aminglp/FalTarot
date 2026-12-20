using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using Tarot.Core;

namespace Tarot.Game
{
    public enum WriteStatus
    {
        Saved,
        Duplicate,
        Full,
        Error
    }
    public interface IJournal
    {
        IReadOnlyList<Reading> Items { get; }
        WriteStatus Save(Reading reading);
        bool Remove(string key);
        string Export(string text);
    }
    public sealed class Journal : IJournal
    {
        [Serializable]
        sealed class Book
        {
            public List<Reading> items = new List<Reading>();
        }
        readonly string file, folder;
        readonly int capacity;
        readonly Catalog data;
        bool readOnly;
        Book book = new Book();
        public IReadOnlyList<Reading> Items => book.items.AsReadOnly();
        public Journal(string folder, int capacity, Catalog data)
        {
            this.folder = folder;
            this.capacity = capacity;
            this.data = data;
            file = Path.Combine(folder, "Journal.json");
            if (!File.Exists(file)) return;
            try
            {
                var old = JsonUtility.FromJson<Book>(File.ReadAllText(file));
                if (old?.items == null || !old.items.All(data.Accepts)) throw new FormatException();
                book = old;
            }
            catch (Exception)
            {
                readOnly = true;
                Debug.LogWarning("Journal invalid. Original retained. Saving is disabled.");
            }
        }
        public WriteStatus Save(Reading reading)
        {
            if (readOnly || !data.Accepts(reading)) return WriteStatus.Error;
            if (book.items.Any(r => r.key == reading.key)) return WriteStatus.Duplicate;
            if (book.items.Count >= capacity) return WriteStatus.Full;
            var next = new List<Reading>(book.items);
            next.Insert(0, reading);
            return Commit(next) ? WriteStatus.Saved : WriteStatus.Error;
        }
        public bool Remove(string key) => !readOnly && Commit(book.items.Where(r => r.key != key).ToList());
        bool Commit(List<Reading> next)
        {
            try
            {
                Directory.CreateDirectory(folder);
                var value = new Book { items = next };
                File.WriteAllText(file + ".tmp", JsonUtility.ToJson(value));
                if (File.Exists(file))
                    File.Replace(file + ".tmp", file, null);
                else
                    File.Move(file + ".tmp", file);
                book = value;
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
        public string Export(string text)
        {
            try
            {
                Directory.CreateDirectory(folder);
                string dest =
                    Path.Combine(folder, "Reading-" + DateTime.Now.ToString("yyyyMMdd-HHmmssfff") + ".txt");
                File.WriteAllText(dest, text, Encoding.UTF8);
                return dest;
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
