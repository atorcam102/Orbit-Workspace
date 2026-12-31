using System;
using System.IO;

namespace Orbit.Core
{
    // A card only stores an opaque ID. Titles and picker paths are never used as file names.
    public static class LocalMedia
    {
        public static bool ValidId(string id) =>
            id != null && id.Length == 32 && Guid.TryParseExact(id, "N", out var value) && value != Guid.Empty;

        private static string FilePath(string root, string id, bool voice)
        {
            if (!ValidId(id)) throw new InvalidDataException("Invalid media ID");
            return Path.Combine(root, "OrbitMedia", id + (voice ? ".wav" : ".img"));
        }

        public static string Write(string root, byte[] bytes, bool voice)
        {
            string id = Guid.NewGuid().ToString("N");
            string name = FilePath(root, id, voice);
            Directory.CreateDirectory(Path.GetDirectoryName(name));
            string temp = name + ".tmp";
            try
            {
                using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    stream.Write(bytes, 0, bytes.Length);
                File.Move(temp, name);
                return id;
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }

        public static byte[] Read(string root, string id, bool voice, int limit)
        {
            using (var stream = File.OpenRead(FilePath(root, id, voice)))
            {
                if (stream.Length < 1 || stream.Length > limit) throw new InvalidDataException("Invalid size");
                var bytes = new byte[(int)stream.Length];
                for (int i = 0; i < bytes.Length;)
                {
                    int read = stream.Read(bytes, i, bytes.Length - i);
                    if (read == 0) throw new EndOfStreamException();
                    i += read;
                }
                return bytes;
            }
        }

        public static void Remove(string root, string id, bool voice) => File.Delete(FilePath(root, id, voice));

        public static bool FileError(Exception ex) => ex is IOException || ex is InvalidDataException ||
            ex is UnauthorizedAccessException || ex is System.Security.SecurityException;
    }
}
