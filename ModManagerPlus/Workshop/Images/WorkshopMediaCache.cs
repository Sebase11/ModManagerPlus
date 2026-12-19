using System;
using System.Collections.Generic;

namespace ModManagerPlus
{
    /// <summary>Bounded LRU of encoded images, not native textures. Callers own decoded textures.</summary>
    internal sealed class WorkshopMediaCache
    {
        private readonly long _limit;
        private long _bytes;
        private readonly Dictionary<string, LinkedListNode<(string Key, byte[] Data)>> _entries =
            new Dictionary<string, LinkedListNode<(string, byte[])>>(StringComparer.Ordinal);
        private readonly LinkedList<(string Key, byte[] Data)> _lru = new LinkedList<(string, byte[])>();
        public WorkshopMediaCache(long limit) { _limit = Math.Max(0, limit); }
        public long Bytes => _bytes;
        public int Count => _entries.Count;
        public byte[]? Get(string key)
        {
            if (!_entries.TryGetValue(key, out var node)) return null;
            _lru.Remove(node); _lru.AddFirst(node);
            return node.Value.Data;
        }
        public void Remove(string key)
        {
            if (!_entries.TryGetValue(key, out var node)) return;
            _entries.Remove(key); _lru.Remove(node); _bytes -= node.Value.Data.Length;
        }
        public void Put(string key, byte[] data)
        {
            Remove(key);
            if (data.Length == 0 || data.LongLength > _limit) return;
            while (_bytes + data.Length > _limit && _lru.Last != null) Remove(_lru.Last.Value.Key);
            _entries[key] = _lru.AddFirst((key, data)); _bytes += data.Length;
        }
    }

    internal static class WorkshopImageSizing
    {
        public static bool TryTarget(int width, int height, long maxPixels, out int targetWidth, out int targetHeight)
        {
            targetWidth = targetHeight = 0;
            if (width <= 0 || height <= 0 || width > 8192 || height > 8192 ||
                (long)width * height > 16 * 1024 * 1024 || maxPixels < 1) return false;
            double factor = Math.Min(1d, Math.Sqrt((double)maxPixels / ((long)width * height)));
            factor = Math.Min(factor, 4096d / Math.Max(width, height));
            targetWidth = Math.Max(1, (int)Math.Floor(width * factor));
            targetHeight = Math.Max(1, (int)Math.Floor(height * factor));
            return (long)targetWidth * targetHeight <= maxPixels;
        }
        public static bool ShouldRetry(long status, bool connectionError) =>
            connectionError || status == 408 || status == 429 || status >= 500 && status <= 599;
    }
}
