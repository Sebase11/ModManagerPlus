using System;
using System.Collections.Generic;
using System.Net;

namespace ModManagerPlus
{
    internal sealed class WorkshopInfo
    {
        public string Title = string.Empty;
        public string Description = string.Empty;
        public ulong OwnerId;
        public string Author = string.Empty;
        public ulong? Subscribers;
        public ulong? Visitors;
        public uint VotesUp;
        public uint VotesDown;
        public float Score;
        public readonly List<WorkshopPreview> Previews = new List<WorkshopPreview>();
        public readonly List<ulong> Dependencies = new List<ulong>();
        public bool DependenciesAvailable { get; set; }
        public bool TooManyDependencies { get; set; }
    }

    internal sealed class WorkshopDependencyInfo
    {
        public ulong Id { get; set; }
        public string Title = string.Empty;
        public string PreviewUrl = string.Empty;
    }

    internal enum WorkshopDependencyInstallation { Unknown, Missing, Installed, UpdateAvailable }

    internal static class WorkshopDependencyState
    {
        public static WorkshopDependencyInstallation Get(bool detected, bool steamKnown, bool installed, bool needsUpdate)
        {
            if (detected || (steamKnown && installed))
                return steamKnown && needsUpdate ? WorkshopDependencyInstallation.UpdateAvailable : WorkshopDependencyInstallation.Installed;
            return steamKnown ? WorkshopDependencyInstallation.Missing : WorkshopDependencyInstallation.Unknown;
        }
    }

    internal static class WorkshopDependencyIds
    {
        public const int Limit = 256;
        public static List<ulong> Normalize(IEnumerable<ulong> ids, ulong rootId = 0)
        {
            var result = new List<ulong>();
            var seen = new HashSet<ulong> { 0, rootId };
            foreach (ulong id in ids)
                if (seen.Add(id))
                {
                    result.Add(id);
                    if (result.Count == Limit) break;
                }
            return result;
        }
    }

    internal sealed class WorkshopPreview
    {
        public string Url { get; }
        public string Label { get; }
        public bool IsImage { get; }
        public bool IsPrimary { get; }
        public WorkshopPreview(string url, string label, bool isImage = true, bool isPrimary = false)
        {
            Url = url;
            Label = label;
            IsImage = isImage;
            IsPrimary = isPrimary;
        }
    }

    // Cancellation is checked on the Unity thread. Never retain a closed window's callback.
    internal sealed class WorkshopInfoRequest
    {
        public bool Cancelled { get; private set; }
        public void Cancel() => Cancelled = true;
    }

    internal static class WorkshopLinks
    {
        private static readonly string[] DirectImageHosts = { "i.ibb.co", "image.ibb.co", "i.postimg.cc",
            "cdn.discordapp.com", "media.discordapp.net", "images2.imgbox.com", "thumbs2.imgbox.com",
            "live.staticflickr.com", "upload.wikimedia.org" };
        public static bool TryWebUrl(string value, out string url)
        {
            url = string.Empty;
            value = (value ?? string.Empty).Trim().Trim('"', '\'');
            if (value.Length == 0 || value.Length > 4096) return false;
            if (!value.Contains("://")) value = "https://" + value;
            if (!Uri.TryCreate(value, UriKind.Absolute, out Uri? uri) || uri == null ||
                (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp) ||
                uri.IsLoopback || !string.IsNullOrEmpty(uri.UserInfo) ||
                !uri.Host.Contains(".") || IPAddress.TryParse(uri.Host, out _)) return false;
            url = uri.AbsoluteUri;
            return true;
        }

        // Workshop descriptions are untrusted. Use a narrow allowlist of image CDNs.
        public static bool TryImageUrl(string value, out string url)
        {
            if (!TryWebUrl(value, out url)) return false;
            var uri = new Uri(url);
            if (!uri.IsDefaultPort) { url = string.Empty; return false; }
            string host = uri.DnsSafeHost;
            bool allowed = OnDomain(host, "steamusercontent.com") ||
                OnDomain(host, "steamstatic.com") || OnDomain(host, "steamcommunity.com") ||
                string.Equals(host, "steamuserimages-a.akamaihd.net", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(host, "images.akamai.steamusercontent.com", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(host, "i.imgur.com", StringComparison.OrdinalIgnoreCase) ||
                DirectImageHost(host);
            if (!allowed) { url = string.Empty; return false; }
            var secure = new UriBuilder(uri) { Scheme = "https", Port = -1 };
            url = secure.Uri.AbsoluteUri;
            return true;
        }

        private static bool OnDomain(string host, string domain) =>
            host.Equals(domain, StringComparison.OrdinalIgnoreCase) ||
            host.EndsWith("." + domain, StringComparison.OrdinalIgnoreCase);

        private static bool DirectImageHost(string host)
        {
            // Exact CDN names only: do not trust user-controlled sibling/subdomains.
            foreach (string allowed in DirectImageHosts)
                if (string.Equals(host, allowed, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
    }
}
