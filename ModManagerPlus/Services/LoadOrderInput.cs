using System;
using System.Globalization;

namespace ModManagerPlus
{
    internal static class LoadOrderInput
    {
        public static bool TryPosition(string? text, int count, out int position)
        {
            position = 0;
            if (count < 1 || !int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int requested))
                return false;
            position = Math.Max(1, Math.Min(count, requested));
            return true;
        }
    }
}
