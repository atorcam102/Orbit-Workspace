using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace Orbit.Runtime
{
    internal static class CoverArt
    {
        private static readonly string[] Artwork = { null, "tea", "bag", "tidy", "coffee", "move", "custom" };

        public static void Draw(VisualElement parent, int cover, string title, bool small)
        {
            if (cover > 0 && cover < Artwork.Length)
            {
                parent.style.backgroundImage = Resources.Load<Texture2D>("Artwork/" + Artwork[cover]);
                return;
            }

            // Stable colors across launches, with no photo collection or external service.
            uint seed = 0;
            foreach (char c in title.ToUpperInvariant()) seed = unchecked(seed * 31 + c);
            float hue = (seed % 360) / 360f;
            var baseColor = Color.HSVToRGB(hue, .45f, .97f);
            var edge = Color.HSVToRGB((hue + .12f) % 1, .6f, .64f);
            parent.AddToClassList("initials");
            parent.generateVisualContent += ctx =>
            {
                var p = ctx.painter2D;
                float r = Mathf.Min(parent.contentRect.width * .32f, parent.contentRect.height * .36f);
                if (r <= 0) return;
                Vector2 c = parent.contentRect.center;
                void Spot(float x, float y, float size, Color tint)
                {
                    p.fillColor = tint;
                    p.BeginPath();
                    p.Arc(c + r * new Vector2(x, y), size * r, 0, 360);
                    p.Fill();
                }
                Spot(0, .09f, 1.17f, new Color(baseColor.r, baseColor.g, baseColor.b, .12f));
                Spot(0, .03f, 1, edge);
                Spot(-.015f, -.06f, .965f, baseColor);
                Spot(-.19f, -.29f, .68f, new Color(1,1,1,.12f));
                p.strokeColor = new Color(.97f, .99f, 1, .88f);
                p.lineWidth = r * .044f;
                p.BeginPath();
                p.MoveTo(c + r * new Vector2(-1, .22f));
                p.BezierCurveTo(c + r * new Vector2(-2, 1.74f), c + r * new Vector2(1.95f, .04f),
                    c + r * new Vector2(1.3f, -.71f));
                p.LineTo(c + r * new Vector2(.92f, -.7f));
                p.Stroke();
                Spot(1.28f, -.66f, .103f, Color.white);
                Spot(-.95f, -.85f, .076f, Color.white);
                Spot(-1.22f, -.5f, .04f, Color.white);
            };
            var words = title.Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries);
            string initials = words.Length == 0 ? "O" : StringInfo.GetNextTextElement(words[0]);
            if (words.Length > 1) initials += StringInfo.GetNextTextElement(words[words.Length - 1]);
            Ui.Label(parent, initials.ToUpperInvariant(), small ? "initials-small" : "initials-large");
        }
    }
}
