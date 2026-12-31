using System;
using UnityEngine.UIElements;

namespace Orbit.Runtime
{
    // Every key is a real world-space button, reachable with the same hand ray as the rest of the UI.
    internal static class PanelKeyboard
    {
        public static void Add(SpatialPanel panel, string initial, int limit, string space, Action<string> write)
        {
            var keys = Ui.Box(panel.Body, "panel-keys");
            string input = initial;
            bool caps = input.Length == 0;
            bool symbols = false;
            Draw();

            void Draw()
            {
                keys.Clear();
                panel.InvalidateButtons();
                string[] rows = symbols ? new[] { "1234567890", "áéíóúü¡!¿?", ".,-+:/()@" }
                    : new[] { "qwertyuiop", "asdfghjklñ", "zxcvbnm" };
                foreach (string chars in rows)
                {
                    var row = Ui.Box(keys, "keys");
                    foreach (char ch in chars)
                    {
                        string key = (caps ? char.ToUpperInvariant(ch) : ch).ToString();
                        new Control(row, "key-" + ch, Mark.None, key, () => Append(key));
                    }
                }
                var last = Ui.Box(keys, "keys");
                new Control(last, "caps", Mark.Up, "", () => { caps = !caps; Draw(); })
                    .EnableInClassList("selected", caps);
                new Control(last, "symbols", Mark.None, symbols ? "ABC" : "123", () => { symbols = !symbols; Draw(); });
                new Control(last, "space", Mark.None, space, () => Append(" "), "space");
                new Control(last, "erase", Mark.Back, "", () =>
                {
                    int length = input.Length;
                    if (length == 0) return;
                    input = input.Substring(0, length > 1 && char.IsSurrogatePair(input, length - 2) ? length - 2 : length - 1);
                    write(input);
                });
            }

            void Append(string character)
            {
                if (input.Length >= limit) return;
                input += character;
                write(input);
                if (!caps) return;
                caps = false;
                Draw();
            }
        }
    }
}
