using System;
using System.Collections.Generic;
using System.Linq;

namespace ModManagerPlus
{
    public sealed class ModFilter
    {
        public string NameQuery { get; set; } = string.Empty;
        public List<string> RequiredTags { get; set; } = new List<string>();

        public IEnumerable<EnrichedDirectory> Apply(IEnumerable<EnrichedDirectory> entries)
        {
            foreach (EnrichedDirectory entry in entries)
            {
                if (MatchesName(entry) && MatchesTags(entry))
                    yield return entry;
            }
        }

        private bool MatchesName(EnrichedDirectory entry)
        {
            return string.IsNullOrEmpty(NameQuery) ||
                   (entry.Dir.Name != null &&
                    entry.Dir.Name.IndexOf(NameQuery, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private bool MatchesTags(EnrichedDirectory entry)
        {
            if (RequiredTags.Count == 0)
                return true;

            foreach (string tag in RequiredTags)
            {
                if (!entry.SteamTags.Contains(tag, StringComparer.OrdinalIgnoreCase))
                    return false;
            }

            return true;
        }
    }
}
