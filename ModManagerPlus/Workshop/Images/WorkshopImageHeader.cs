using System;

namespace ModManagerPlus
{
    internal static class WorkshopImageHeader
    {
        // Inspect dimensions before Unity decompresses untrusted bytes into native memory.
        public static bool TryGetSize(byte[] data, out int width, out int height)
        {
            width = height = 0;
            if (data.Length >= 24 && data[0] == 137 && data[1] == 80 && data[2] == 78 && data[3] == 71 &&
                data[4] == 13 && data[5] == 10 && data[6] == 26 && data[7] == 10 &&
                data[12] == 73 && data[13] == 72 && data[14] == 68 && data[15] == 82)
            {
                width = BigEndian32(data, 16); height = BigEndian32(data, 20);
                return width > 0 && height > 0;
            }
            if (data.Length < 4 || data[0] != 0xff || data[1] != 0xd8) return false;
            int index = 2;
            while (index < data.Length)
            {
                if (data[index++] != 0xff) return false;
                while (index < data.Length && data[index] == 0xff) index++;
                if (index >= data.Length) return false;
                byte marker = data[index++];
                if (marker == 0xd9 || marker == 0xda) return false;
                if (marker == 0x01 || (marker >= 0xd0 && marker <= 0xd8)) continue;
                if (index + 1 >= data.Length) return false;
                int length = (data[index] << 8) | data[index + 1];
                if (length < 2 || length > data.Length - index) return false;
                bool frame = marker >= 0xc0 && marker <= 0xcf && marker != 0xc4 && marker != 0xc8 && marker != 0xcc;
                if (frame)
                {
                    if (length < 7) return false;
                    height = (data[index + 3] << 8) | data[index + 4];
                    width = (data[index + 5] << 8) | data[index + 6];
                    return width > 0 && height > 0;
                }
                index += length;
            }
            return false;
        }

        private static int BigEndian32(byte[] data, int offset) =>
            (data[offset] << 24) | (data[offset + 1] << 16) | (data[offset + 2] << 8) | data[offset + 3];
    }
}
