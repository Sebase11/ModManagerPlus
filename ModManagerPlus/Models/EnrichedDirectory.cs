using Noesis;
using SeaPower;
using System.Collections.Generic;

namespace ModManagerPlus
{
    public sealed class EnrichedDirectory
    {
        public enum ThumbState
        {
            Pending,
            Loading,
            Loaded,
            Failed
        }

        public SearchDirectory Dir { get; }
        public List<string> SteamTags { get; set; } = new List<string>();
        public ThumbState ThumbnailState { get; set; } = ThumbState.Pending;
        public ImageSource? ResolvedThumbnail { get; set; }

        public EnrichedDirectory(SearchDirectory dir)
        {
            Dir = dir;
        }
    }
}
