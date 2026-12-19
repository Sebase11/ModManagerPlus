using System.IO;
using System.Xml;

namespace ModManagerPlus
{
    internal static class ViewModeIcons
    {
        // The embedded SVGs each contain one filled path. Feed that same vector
        // directly to Noesis rather than generating a texture at startup.
        public static string ReadPath(bool list)
        {
            string resource = "ModManagerPlus.Assets.view-" + (list ? "list" : "grid") + ".svg";
            using var stream = typeof(ViewModeIcons).Assembly.GetManifestResourceStream(resource)
                ?? throw new InvalidDataException("Missing embedded view icon: " + resource);
            using var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit });
            if (!reader.ReadToFollowing("path", "http://www.w3.org/2000/svg") ||
                !(reader.GetAttribute("d") is string path) || string.IsNullOrWhiteSpace(path))
                throw new InvalidDataException("Missing SVG path in " + resource);
            return path;
        }
    }
}
