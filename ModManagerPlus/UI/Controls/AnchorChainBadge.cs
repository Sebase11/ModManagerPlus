using Noesis;
using SeaPower;
using System;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace ModManagerPlus
{
    // Display only the game's DLL-mod classification. No filesystem/assembly scans.
    internal static class AnchorChainBadge
    {
        private const string ResourceName = "ModManagerPlus.Assets.AnchorChainLogo.png";
        private static Texture2D? _texture;

        public static Border Create(SearchDirectory directory)
        {
            var badge = new Border { Width = 30f, Height = 66f, HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(4f, 0f, 4f, 8f),
                Background = new SolidColorBrush(Colors.Transparent) };
            Update(badge, directory);
            return badge;
        }

        public static void Update(Border badge, SearchDirectory directory)
        {
            badge.Visibility = directory.IsDllMod ? Visibility.Visible : Visibility.Collapsed;
            if (!directory.IsDllMod) return;
            // Sea Power checks for the legacy preloader, which Keel supersedes.
            badge.ToolTip = UiText.Text("DllMod");
            if (badge.Child != null) return;
            try
            {
                badge.Child = new Image { Source = new TextureSource(LoadTexture()),
                    Stretch = Stretch.Uniform, IsHitTestVisible = false };
            }
            catch (Exception ex)
            {
                badge.Visibility = Visibility.Collapsed;
                Debug.LogWarning("[ModManagerPlus] Could not display Anchor Chain logo: " + ex.Message);
            }
        }

        internal static void Shutdown()
        {
            if (_texture != null) UnityEngine.Object.Destroy(_texture);
            _texture = null;
        }

        private static Texture2D LoadTexture()
        {
            if (_texture != null) return _texture;
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName)
                ?? throw new InvalidOperationException("Embedded Anchor Chain PNG is missing.");
            using var bytes = new MemoryStream();
            stream.CopyTo(bytes);
            var texture = new Texture2D(2, 2, UnityEngine.TextureFormat.RGBA32, false);
            try
            {
                if (!texture.LoadImage(bytes.ToArray(), false))
                    throw new InvalidOperationException("Could not decode Anchor Chain PNG.");
                texture.name = "ModManagerPlus Anchor Chain badge";
                texture.hideFlags = HideFlags.HideAndDontSave;
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.filterMode = FilterMode.Bilinear;
                UiImageTexture.PremultiplyAlpha(texture);
                texture.Apply(false, true);
                _texture = texture;
                return texture;
            }
            catch
            {
                UnityEngine.Object.Destroy(texture);
                throw;
            }
        }
    }
}
