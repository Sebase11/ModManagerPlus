using System;

namespace ModManagerPlus
{
    internal static class WorkshopAvatarPixels
    {
        public static byte[] FlipRows(byte[] pixels, int stride)
        {
            if (stride <= 0 || pixels.Length % stride != 0) throw new ArgumentException("Invalid avatar row size.");
            byte[] flipped = new byte[pixels.Length];
            int rows = pixels.Length / stride;
            for (int row = 0; row < rows; row++)
                Buffer.BlockCopy(pixels, row * stride, flipped, (rows - row - 1) * stride, stride);
            return flipped;
        }
    }
}
