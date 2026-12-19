using System;
using System.Collections.Generic;
using System.Text;

namespace ModManagerPlus
{
    internal sealed class SteamBbNode
    {
        public string Tag { get; }
        public string Value { get; }
        public List<SteamBbNode> Children { get; } = new List<SteamBbNode>();
        public SteamBbNode(string tag, string value = "") { Tag = tag; Value = value; }
        public string PlainText()
        {
            if (Tag == "text" || Tag == "code" || Tag == "noparse") return Value;
            var text = new StringBuilder();
            foreach (var child in Children) text.Append(child.PlainText());
            return text.ToString();
        }
    }

    /// <summary>Bounded BBCode parser; never loads markup as XAML or HTML.</summary>
    internal static class SteamBbCode
    {
        private static readonly HashSet<string> Tags = new HashSet<string>
        {
            "h1", "h2", "h3", "b", "i", "u", "strike", "spoiler", "noparse", "hr",
            "url", "list", "olist", "*", "quote", "code", "img", "previewyoutube",
            "table", "tr", "th", "td"
        };

        public static SteamBbNode Parse(string? source)
        {
            string text = (source ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n');
            if (text.Length > 64000) text = text.Substring(0, 64000) + "\n[Description truncated]";
            var root = new SteamBbNode("root");
            var stack = new List<SteamBbNode> { root };
            int cursor = 0, nodes = 0;
            while (cursor < text.Length)
            {
                var current = stack[stack.Count - 1];
                int open = text.IndexOf('[', cursor);
                if (open < 0 || nodes >= 2048)
                {
                    current.Children.Add(new SteamBbNode("text", text.Substring(cursor)));
                    break;
                }
                if (open > cursor) current.Children.Add(new SteamBbNode("text", text.Substring(cursor, open - cursor)));
                nodes++;
                int end = text.IndexOf(']', open + 1, Math.Min(512, text.Length - open - 1));
                if (end < 0)
                {
                    current.Children.Add(new SteamBbNode("text", "["));
                    cursor = open + 1;
                    continue;
                }
                string token = text.Substring(open + 1, end - open - 1);
                bool closing = token.StartsWith("/", StringComparison.Ordinal);
                string content = closing ? token.Substring(1) : token;
                int equals = content.IndexOf('=');
                string tag = (equals < 0 ? content : content.Substring(0, equals)).Trim().ToLowerInvariant();
                string value = equals < 0 ? string.Empty : content.Substring(equals + 1).Trim();
                cursor = end + 1;
                if (!Tags.Contains(tag))
                {
                    current.Children.Add(new SteamBbNode("text", text.Substring(open, cursor - open)));
                    continue;
                }
                if (closing)
                {
                    int match = stack.FindLastIndex(n => n.Tag == tag);
                    if (match > 0) stack.RemoveRange(match, stack.Count - match);
                    else if (tag != "hr") current.Children.Add(new SteamBbNode("text", "[" + token + "]"));
                    continue;
                }
                if (tag == "*")
                {
                    int list = stack.FindLastIndex(n => n.Tag == "list" || n.Tag == "olist");
                    if (list > 0)
                    {
                        stack.RemoveRange(list + 1, stack.Count - list - 1);
                        current = stack[stack.Count - 1];
                    }
                }
                if (tag == "code" || tag == "noparse")
                {
                    string closeTag = "[/" + tag + "]";
                    int stop = text.IndexOf(closeTag, cursor, StringComparison.OrdinalIgnoreCase);
                    if (stop < 0) stop = text.Length;
                    current.Children.Add(new SteamBbNode(tag, text.Substring(cursor, stop - cursor)));
                    cursor = Math.Min(text.Length, stop + closeTag.Length);
                    continue;
                }
                if (stack.Count >= 32)
                {
                    current.Children.Add(new SteamBbNode("text", "[" + token + "]"));
                    continue;
                }
                var node = new SteamBbNode(tag, value);
                current.Children.Add(node);
                if (tag != "hr") stack.Add(node);
            }
            return root;
        }
    }
}
