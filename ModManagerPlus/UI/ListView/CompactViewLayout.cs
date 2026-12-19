using System;

namespace ModManagerPlus
{
    internal static class CompactViewLayout
    {
        // Keep room for the gallery on narrow windows, without stretching the
        // author/thumbnail column indefinitely on wide displays.
        public static float MetadataWidth(float detailsWidth)
        {
            if (detailsWidth <= 0f || float.IsNaN(detailsWidth) || float.IsInfinity(detailsWidth)) return 196f;
            return Math.Max(144f, Math.Min(268f, detailsWidth * 0.30f));
        }
    }
}
