using System;
using System.IO;
using System.Text;

namespace Orbit.Core
{
    public sealed class CodeBuffer
    {
        public const int Limit = 32000;
        public const string FileName = "Beacon.cs";
        public const string Sample =
            "using UnityEngine;\n\n" +
            "public class Beacon : MonoBehaviour\n" +
            "{\n" +
            "    public float speed = 24f;\n\n" +
            "    void Update()\n" +
            "    {\n" +
            "        // TODO: pause on selection\n" +
            "        float step = speed * Time.deltaTime;\n" +
            "        transform.Rotate(0, step, 0);\n" +
            "    }\n" +
            "}";

        private readonly string path;
        private string saved;
        public string Text { get; set; }
        public bool Dirty => saved != Text;
        public int Lines => Text.Length == 0 ? 0 : Text.Split('\n').Length;

        public CodeBuffer() => Text = Sample;

        public CodeBuffer(string directory)
        {
            path = Path.Combine(directory, FileName);
            if (File.Exists(path))
            {
                saved = File.ReadAllText(path);
                if (saved.Length > Limit)
                    throw new InvalidDataException("Saved file exceeds the editor limit.");
            }
            Text = saved ?? Sample;
        }

        public void Save()
        {
            if (path == null) throw new InvalidOperationException("No storage attached.");
            if (Text.Length > Limit)
                throw new InvalidDataException("File exceeds the editor limit.");
            string temp = path + ".tmp";
            File.WriteAllText(temp, Text, new UTF8Encoding(false));
            if (File.Exists(path))
                File.Replace(temp, path, null);
            else
                File.Move(temp, path);
            saved = Text;
        }

        public string Summary => $"{Lines} lines  /  {Text.Length} chars";

        public string Review()
        {
            string[] lines = Text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                int index = lines[i].IndexOf("TODO", StringComparison.OrdinalIgnoreCase);
                if (index >= 0)
                    return $"Line {i + 1} has an open task.\n{lines[i].Substring(index).Trim()}";
            }
            return "No TODO markers found in the buffer.";
        }
    }
}
