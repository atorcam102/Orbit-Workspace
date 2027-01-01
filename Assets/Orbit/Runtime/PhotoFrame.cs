using System;
using System.IO;
using Orbit.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Orbit.Runtime
{
    internal static class PhotoFrame
    {
        public static Texture2D Load(byte[] bytes)
        {
            var info = PhotoInfo.Inspect(bytes);
            if (info.Width > PhotoInfo.LongEdge || info.Height > PhotoInfo.LongEdge)
                throw new InvalidDataException("Invalid stored photo");
            return Decode(bytes);
        }

        private static Texture2D Decode(byte[] bytes)
        {
            var image = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!image.LoadImage(bytes, true)) throw new InvalidDataException("Cannot decode image");
                return image;
            }
            catch { Object.Destroy(image); throw; }
        }

        // Keep only a display-sized copy, without the original file name, GPS tags or other EXIF data.
        public static byte[] Prepare(byte[] original)
        {
            var info = PhotoInfo.Inspect(original);
            var source = Decode(original);
            try { return Render(source, info); }
            finally { Object.Destroy(source); }
        }

        public static byte[] Example() => Render(Resources.Load<Texture2D>("Artwork/coffee"), default);

        private static byte[] Render(Texture2D input, PhotoInfo info)
        {
            if (input == null) throw new InvalidDataException("Missing image");
            float ratio = Mathf.Min(1, (float)PhotoInfo.LongEdge / Mathf.Max(input.width, input.height));
            int width = Mathf.Max(1, Mathf.RoundToInt(input.width * ratio));
            int height = Mathf.Max(1, Mathf.RoundToInt(input.height * ratio));
            var previous = RenderTexture.active;
            Texture2D reduced = null, rotated = null;
            RenderTexture target = null;
            try
            {
                target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
                Graphics.Blit(input, target);
                RenderTexture.active = target;
                reduced = new Texture2D(width, height, TextureFormat.RGBA32, false);
                reduced.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
                reduced.Apply(false);
                var frame = reduced;
                if (info.Orientation > 1)
                {
                    bool swap = info.Orientation >= 5;
                    rotated = new Texture2D(swap ? height : width, swap ? width : height, TextureFormat.RGBA32, false);
                    var pixels = reduced.GetPixels32();
                    var output = new Color32[pixels.Length];
                    for (int y = 0; y < height; ++y)
                        for (int x = 0; x < width; ++x)
                            output[info.RotatedIndex(x, y, width, height)] = pixels[y * width + x];
                    rotated.SetPixels32(output);
                    rotated.Apply(false);
                    frame = rotated;
                }
                var bytes = info.Png || info.Orientation == 0 ? frame.EncodeToPNG() : frame.EncodeToJPG(90);
                PhotoInfo.Inspect(bytes);
                return bytes;
            }
            finally
            {
                RenderTexture.active = previous;
                if (target != null) RenderTexture.ReleaseTemporary(target);
                Object.Destroy(rotated);
                Object.Destroy(reduced);
            }
        }

        public static bool Failed(Exception error) => LocalMedia.FileError(error) ||
            error is UnityException || error is ArgumentException;
    }
}
