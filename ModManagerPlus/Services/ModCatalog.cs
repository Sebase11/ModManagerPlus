using SeaPower;
using System.Collections.Generic;
using System.Linq;
using static ModManagerPlus.ModDirectoryRules;

namespace ModManagerPlus
{
    internal sealed class ModCatalog
    {
        private readonly IEnumerable<SearchDirectory> _directories;
        internal IEnumerable<SearchDirectory> Directories => _directories;
        internal IReadOnlyDictionary<SearchDirectory, EnrichedDirectory> Entries => _enriched;

        internal ModCatalog(IEnumerable<SearchDirectory> directories)
        {
            _directories = directories;
        }

        private Dictionary<SearchDirectory, EnrichedDirectory> _enriched =
            new Dictionary<SearchDirectory, EnrichedDirectory>();

        // Collection reorder operations temporarily remove and reinsert the same
        // SearchDirectory objects. Keep their fetched tags/thumbnails alive across those
        // events; the cache is pruned after the collection has settled for a frame.
        private readonly Dictionary<SearchDirectory, EnrichedDirectory> _enrichedCache =
            new Dictionary<SearchDirectory, EnrichedDirectory>();

        internal void Rebuild()
        {
            var next = new Dictionary<SearchDirectory, EnrichedDirectory>();
            foreach (SearchDirectory dir in _directories)
            {
                RestoreProtectedDirectoryState(dir);

                if (!_enrichedCache.TryGetValue(dir, out EnrichedDirectory existing))
                {
                    existing = new EnrichedDirectory(dir);
                    _enrichedCache[dir] = existing;
                }

                next[dir] = existing;
            }
            _enriched = next;
        }

        internal void Prune()
        {
            var liveDirectories = new HashSet<SearchDirectory>(_directories);
            foreach (SearchDirectory stale in _enrichedCache.Keys
                .Where(dir => !liveDirectories.Contains(dir))
                .ToList())
            {
                _enrichedCache.Remove(stale);
            }
        }

        internal bool IsCurrent(EnrichedDirectory entry)
        {
            return entry != null &&
                   _enriched.TryGetValue(entry.Dir, out EnrichedDirectory current) &&
                   ReferenceEquals(current, entry);
        }

        internal List<EnrichedDirectory> Visible(ModFilter filter)
        {
            IEnumerable<EnrichedDirectory> orderedEntries = _directories
                .Where(dir => _enriched.ContainsKey(dir))
                .Select(dir => _enriched[dir]);
            return filter.Apply(orderedEntries).ToList();
        }

        internal void Clear()
        {
            foreach (var entry in _enrichedCache.Values) entry.ResolvedThumbnail = null;
            _enriched.Clear();
            _enrichedCache.Clear();
        }
    }
}
