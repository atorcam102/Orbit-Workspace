using System;
using System.IO;

namespace Orbit.Core
{
    // Reject oversized rasters before calling the platform decoder, even for small compressed files.
    public readonly struct PhotoInfo
    {
        public const int Limit = 12 * 1024 * 1024, LongEdge = 1280;
        public readonly int Width, Height, Orientation;
        public readonly bool Png;

        private PhotoInfo(int width, int height, int orientation, bool png)
        {
            if (width < 1 || height < 1 || width > 8192 || height > 8192 || (long)width * height > 16777216)
                throw new InvalidDataException("Photo dimensions out of range");
            Width = width;
            Height = height;
            Orientation = orientation;
            Png = png;
        }

        public static PhotoInfo Inspect(byte[] data)
        {
            if (data == null || data.Length < 24 || data.Length > Limit)
                throw new InvalidDataException("Invalid photo size");
            int Word(int i) => data[i] * 256 + data[i + 1];
            int Integer(int i) => Word(i) << 16 | Word(i + 2);
            if (Integer(0) == unchecked((int)0x89504e47) && Integer(4) == 0x0d0a1a0a &&
                Integer(8) == 13 && Integer(12) == 0x49484452)
                return new PhotoInfo(Integer(16), Integer(20), 1, true);

            if (Word(0) != 0xffd8) throw new InvalidDataException("Only JPEG and PNG are supported");
            int at = 2, orientation = 1;
            while (at + 4 <= data.Length && data[at++] == 0xff)
            {
                while (at + 3 < data.Length && data[at] == 0xff) ++at;
                int marker = data[at++];
                if (marker == 0xd9 || marker == 0xda) break;
                int length = Word(at);
                if (length < 2 || length > data.Length - at) break;
                if (marker == 0xe1 && length >= 16 && Integer(at + 2) == 0x45786966 && Word(at + 6) == 0)
                    orientation = ReadOrientation(data, at + 8, at + length);
                if (marker >= 0xc0 && marker <= 0xc2 && length >= 8)
                    return new PhotoInfo(Word(at + 5), Word(at + 3), orientation, false);
                at += length;
            }
            throw new InvalidDataException("Invalid JPEG header");
        }

        private static int ReadOrientation(byte[] data, int start, int end)
        {
            bool little = data[start] == 0x49;
            int Word(int n) => little ? data[n] + 256 * data[n+1] : data[n+1] + 256 * data[n];
            if (data[start] != data[start+1] || (!little && data[start] != 0x4d) || Word(start + 2) != 42 ||
                Word(start + (little ? 6 : 4)) != 0) return 1;
            int table = start + Word(start + (little ? 4 : 6));
            if (table + 2 > end) return 1;
            int count = Word(table);
            for (int i = table + 2; count-- > 0 && i + 12 <= end; i += 12)
            {
                if (Word(i) != 0x112 || Word(i + 2) != 3) continue;
                int n = Word(i + 8);
                return n >= 1 && n <= 8 ? n : 1;
            }
            return 1;
        }

        // Unity texture rows start at the bottom, EXIF axes start at the top.
        public int RotatedIndex(int x, int y, int width, int height)
        {
            int u = width - 1 - x, v = height - 1 - y;
            switch (Orientation)
            {
                case 2: return y * width + u;
                case 3: return v * width + u;
                case 4: return v * width + x;
                case 5: return u * height + v;
                case 6: return u * height + y;
                case 7: return x * height + y;
                case 8: return x * height + v;
                default: return y * width + x;
            }
        }
    }
}
