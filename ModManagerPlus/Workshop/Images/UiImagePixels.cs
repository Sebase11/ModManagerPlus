namespace ModManagerPlus
{
    internal static class UiImagePixels
    {
        // Noesis blends TextureSource pixels as premultiplied alpha. Preserve
        // opacity itself, but remove colour contributions from transparent RGB.
        public static byte Premultiply(byte channel, byte alpha) =>
            (byte)((channel * alpha + 127) / 255);
    }
}
