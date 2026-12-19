using System;
using System.Net;

namespace ModManagerPlus
{
    internal static class DescriptionMedia
    {
        public static string ImageUrl(SteamBbNode node)
        {
            // Support [img]URL[/img] and [img=URL][/img], including HTML-escaped URLs.
            string body = WebUtility.HtmlDecode(node.PlainText()).Trim().Trim('"', '\'');
            if (WorkshopLinks.TryWebUrl(body, out _)) return body;
            string attribute = WebUtility.HtmlDecode(node.Value).Trim().Trim('"', '\'');
            return attribute.Length > 0 ? attribute : body;
        }

        public static bool NearViewport(bool visible, float top, float height, float viewportHeight)
        {
            // All coordinates must be physical pixels, not StackPanel item counts.
            if (!visible || !Finite(top) || !Finite(height) || !Finite(viewportHeight) || height <= 0f || viewportHeight <= 0f)
                return false;
            return top < viewportHeight + 220f && top + height > -220f;
        }

        public static float TransitionProgress(float elapsed, float duration)
        {
            if (!Finite(elapsed) || !Finite(duration) || duration <= 0f) return 1f;
            float progress = Math.Max(0f, Math.Min(1f, elapsed / duration));
            return progress * progress * (3f - 2f * progress);
        }

        public static float GalleryHeight(float windowHeight, bool embedded = false) =>
            Math.Max(120f, ((Finite(windowHeight) && windowHeight > 0f ? windowHeight : 930f) - 90f) *
                (embedded ? 0.67f : 0.52f));

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
