using System.Collections.Generic;

namespace ModManagerPlus
{
    public sealed class SteamTag
    {
        public string TagValue { get; set; } = string.Empty;
        public bool TagSelected { get; set; }
    }

    public sealed class SteamTagGroup
    {
        public string TagGroupName { get; set; } = string.Empty;
        public List<SteamTag> Tags { get; set; } = new List<SteamTag>();
    }
}
