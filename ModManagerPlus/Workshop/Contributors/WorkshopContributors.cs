using System;
using System.Collections.Generic;
using System.Net;
using System.Text.RegularExpressions;

namespace ModManagerPlus
{
    internal sealed class WorkshopPerson
    {
        public ulong SteamId { get; }
        public string Name { get; }
        public string AvatarUrl { get; }
        public WorkshopPerson(ulong steamId, string name, string avatarUrl = "")
        { SteamId = steamId; Name = name; AvatarUrl = avatarUrl; }
    }

    internal static class WorkshopContributors
    {
        private const ulong IndividualSteamIdBase = 76561197960265728;
        private static readonly TimeSpan Timeout = TimeSpan.FromMilliseconds(250);

        // The client UGC API returns the owner, not the public Created by list.
        // Parse only that list; never execute downloaded HTML or include commenters.
        public static bool TryParse(string html, out List<WorkshopPerson> people)
            => TryParse(html, out people, out _);

        public static bool TryParse(string html, out List<WorkshopPerson> people, out string error)
        {
            people = new List<WorkshopPerson>();
            error = "The Workshop page has no readable Created by list.";
            if (string.IsNullOrEmpty(html) || html.Length > 2 * 1024 * 1024)
            { error = "Workshop page is empty or exceeds 2 MiB."; return false; }
            try
            {
                Match section = MatchClass(html, "creatorsBlock");
                if (!section.Success || !TryDivBody(html, section.Index, out string body)) return false;
                var seen = new HashSet<ulong>();
                foreach (Match block in Regex.Matches(body, @"<div\b[^>]*>", RegexOptions.IgnoreCase, Timeout))
                {
                    string classes = Attribute(block.Value, "class");
                    if (!Regex.IsMatch(classes, @"(?:^|\s)friendBlock(?:\s|$)", RegexOptions.None, Timeout)) continue;
                    if (!uint.TryParse(Attribute(block.Value, "data-miniprofile"), out uint account) || account == 0) continue;
                    if (!TryDivBody(body, block.Index, out string friend)) continue;
                    Match nameBlock = MatchClass(friend, "friendBlockContent");
                    if (!nameBlock.Success) continue;
                    string name = friend.Substring(nameBlock.Index + nameBlock.Length);
                    name = Regex.Split(name, @"<br\s*/?>|</div\s*>", RegexOptions.IgnoreCase, Timeout)[0];
                    name = WebUtility.HtmlDecode(Regex.Replace(name, "<[^>]*>", "", RegexOptions.None, Timeout)).Trim();
                    if (name.Length == 0) continue;
                    if (name.Length > 128) name = name.Substring(0, 128);
                    ulong id = IndividualSteamIdBase + account;
                    string avatar = string.Empty;
                    Match image = Regex.Match(friend, @"<img\b[^>]*>", RegexOptions.IgnoreCase, Timeout);
                    if (image.Success) WorkshopLinks.TryImageUrl(Attribute(image.Value, "src"), out avatar);
                    if (seen.Add(id)) people.Add(new WorkshopPerson(id, name, avatar));
                    if (people.Count >= 100) break;
                }
                if (people.Count == 0) return false;
                error = string.Empty;
                return true;
            }
            catch (RegexMatchTimeoutException)
            { people.Clear(); error = "Contributor HTML parsing timed out."; return false; }
        }

        private static Match MatchClass(string html, string name)
        {
            // Scan tags once, then inspect a small attribute string. A single full-page
            // expression with overlapping wildcards can exceed Mono's regex timeout.
            foreach (Match tag in Regex.Matches(html, @"<div\b[^>]*>", RegexOptions.IgnoreCase, Timeout))
                foreach (string item in Attribute(tag.Value, "class").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
                    if (string.Equals(item, name, StringComparison.OrdinalIgnoreCase)) return tag;
            return Match.Empty;
        }

        private static string Attribute(string tag, string name)
        {
            Match value = Regex.Match(tag, "\\b" + name + "\\s*=\\s*([\"'])(?<value>.*?)\\1",
                RegexOptions.IgnoreCase | RegexOptions.Singleline, Timeout);
            return value.Success ? WebUtility.HtmlDecode(value.Groups["value"].Value) : string.Empty;
        }

        private static bool TryDivBody(string html, int start, out string body)
        {
            body = string.Empty;
            int depth = 0, contentStart = 0;
            foreach (Match tag in Regex.Matches(html.Substring(start), @"</?div\b[^>]*>", RegexOptions.IgnoreCase, Timeout))
            {
                if (tag.Value.StartsWith("</", StringComparison.Ordinal))
                {
                    if (--depth == 0)
                    {
                        body = html.Substring(start + contentStart, tag.Index - contentStart);
                        return true;
                    }
                }
                else
                {
                    if (depth++ == 0) contentStart = tag.Index + tag.Length;
                }
            }
            return false;
        }
    }
}
