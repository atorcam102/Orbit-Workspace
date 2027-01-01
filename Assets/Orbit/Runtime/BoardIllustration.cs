using Orbit.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Orbit.Runtime
{
    // Small illustrations drawn at panel resolution, with no external image dependencies.
    internal sealed class BoardIllustration : VisualElement
    {
        private readonly CardKind kind;

        public BoardIllustration(CardKind kind)
        {
            this.kind = kind;
            pickingMode = PickingMode.Ignore;
            AddToClassList("choice-art");
            generateVisualContent += Draw;
        }

        private void Draw(MeshGenerationContext ctx)
        {
            float s = Mathf.Min(contentRect.width, contentRect.height) / 160f;
            if (s <= 0) return;
            var p = ctx.painter2D;
            p.lineJoin = LineJoin.Round;
            p.lineCap = LineCap.Round;
            Vector2 Point(float x, float y) => contentRect.center + new Vector2(x - 80, y - 80) * s;
            Color Ink(int hex, byte a = 255) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, a);
            void Path(Color color, float weight, params float[] xy)
            {
                p.BeginPath();
                p.MoveTo(Point(xy[0], xy[1]));
                for (int i = 2; i < xy.Length; i += 2) p.LineTo(Point(xy[i], xy[i + 1]));
                if (weight == 0) { p.ClosePath(); p.fillColor = color; p.Fill(); }
                else { p.lineWidth = s * weight; p.strokeColor = color; p.Stroke(); }
            }
            void Disk(float x, float y, float radius, Color color, float width = 0)
            {
                p.BeginPath();
                p.Arc(Point(x, y), radius * s, 0, 360);
                if (width > 0) { p.lineWidth = width * s; p.strokeColor = color; p.Stroke(); }
                else { p.fillColor = color; p.Fill(); }
            }
            void Sheet(float x, float y, float w, float h, float radius, Color color)
            {
                p.fillColor = color;
                p.BeginPath();
                p.MoveTo(Point(x + radius, y));
                p.ArcTo(Point(x+w, y), Point(x+w, y+h), radius*s);
                p.ArcTo(Point(x+w, y+h), Point(x, y+h), radius*s);
                p.ArcTo(Point(x, y+h), Point(x, y), radius*s);
                p.ArcTo(Point(x, y), Point(x+w, y), radius*s);
                p.ClosePath();
                p.Fill();
            }
            var shade = Ink(0x101324, 76);
            switch (kind)
            {
                case CardKind.Note:
                    Sheet(22, 33, 113, 109, 16, shade);
                    Sheet(20, 28, 110, 108, 15, Ink(0xd69142));
                    Sheet(28, 21, 112, 108, 15, Ink(0xffdf8d));
                    Sheet(28, 21, 112, 106, 15, Ink(0xffedb5));
                    Path(Ink(0xffdf8d), 0, 28,61, 140,61, 140,90, 103,129, 42,129, 31,122, 28,114);
                    Path(Ink(0xeeb458), 0, 104,129, 140,90, 140,114, 136,124, 127,129);
                    Path(Ink(0xb87534,90), 0, 92,129, 103,92, 140,90, 104,129);
                    Path(Ink(0xfff4ce), 0, 102,128, 102,103, 105,95, 112,90, 140,90);
                    Path(Ink(0xb4782d), 6, 48,76, 80,76);
                    Path(Ink(0xb4782d), 6, 48,94, 70,94);
                    Sheet(66, 11, 35, 18, 5, Ink(0xf7a272,220));
                    break;
                case CardKind.List:
                    Sheet(32, 27, 105, 121, 17, shade);
                    Sheet(29, 21, 105, 121, 17, Ink(0x359a8e));
                    Sheet(29, 16, 105, 120, 17, Ink(0x9aecd5));
                    Sheet(37, 23, 89, 104, 12, Ink(0xe8fff5));
                    Sheet(58, 10, 47, 21, 8, Ink(0x269889));
                    Sheet(61, 10, 41, 15, 6, Ink(0x49c7ab));
                    for (int i = 0; i < 3; i++)
                    {
                        float y = 51 + i * 27;
                        if (i < 2)
                        {
                            Disk(57, y, 10, Ink(0x219780));
                            Path(Color.white, 3, 52,y, 56,y+4, 62,y-4);
                        }
                        else Disk(57, y, 8, Ink(0x83bfaf), 3);
                        Path(Ink(0x43867a), 5, 77,y, i == 2 ? 98 : 111,y);
                    }
                    break;
                case CardKind.Photo:
                    Sheet(22, 30, 120, 115, 18, shade);
                    Sheet(20, 24, 120, 113, 18, Ink(0xb875a5));
                    Sheet(20, 18, 120, 114, 18, Ink(0xffe6f4));
                    Sheet(29, 27, 102, 83, 11, Ink(0xe4acda));
                    Disk(100, 54, 15, Ink(0xffebaa));
                    Path(Ink(0x9357a3), 0, 29,93,61,55,96,98,96,110,37,110,29,104);
                    Path(Ink(0x603e83), 0, 55,110,102,72,131,96,131,104,123,110);
                    break;
                case CardKind.Calendar:
                    Sheet(22, 32, 118, 112, 23, shade);
                    Sheet(21, 26, 118, 110, 22, Ink(0xc67655));
                    Sheet(21, 20, 118, 109, 22, Ink(0xff906a));
                    Sheet(21, 48, 118, 81, 18, Ink(0xfff0de));
                    Path(Ink(0xfff0de), 0, 21,47,139,47,139,72,21,72);
                    for (int j = 0; j < 2; j++) Path(Ink(0xffdfbf), 9, 50+j*60,14,50+j*60,32);
                    for (int j = 0; j < 12; j++)
                        Disk(44+j%4*24, 65+j/4*23, j == 6 ? 10 : 4.8f, Ink(j == 6 ? 0xf4795a : 0xbc8567));
                    break;
                case CardKind.Habit:
                    Disk(80, 87, 60, shade);
                    Disk(80, 82, 61, Ink(0x399b80));
                    Disk(80, 77, 61, Ink(0x8befbe));
                    Disk(80, 77, 47, Ink(0xdcffdf));
                    Path(Ink(0x23795c), 11, 55,76,73,94,105,58);
                    Disk(129, 35, 18, Ink(0xffdf82));
                    Path(Ink(0xfffae7), 5, 129,27,129,43);
                    Path(Ink(0xfffae7), 5, 121,35,137,35);
                    break;
                case CardKind.Time:
                    Disk(80, 86, 62, shade);
                    Disk(80, 80, 62, Ink(0x5684c0));
                    Disk(80, 75, 62, Ink(0x93caff));
                    Disk(80, 75, 52, Ink(0xe9f8ff));
                    for (int j = 0; j < 12; ++j)
                        Disk(80+43*Mathf.Sin(j*Mathf.PI/6),75+43*Mathf.Cos(j*Mathf.PI/6),3,Ink(0x618bbc));
                    Path(Ink(0x274771), 7, 57,63,80,75,107,55);
                    Path(Ink(0xe17859), 4, 80,75,80,107);
                    Disk(80,75,6,Ink(0x334a6a));
                    break;
                case CardKind.Voice:
                    Sheet(22, 31, 119, 111, 32, shade);
                    Sheet(20, 25, 120, 110, 32, Ink(0xb45366));
                    Sheet(20, 19, 120, 110, 32, Ink(0xffadb2));
                    Sheet(27, 24, 106, 96, 27, Ink(0xffd5ce));
                    int[] heights = {6, 18, 30, 11, 24, 14, 5};
                    for (int i = 0; i < heights.Length; i++)
                        Path(Ink(0xa84661), 7, 41+13*i,72-heights[i], 41+13*i,72+heights[i]);
                    break;
                default:
                    Disk(80, 90, 55, shade);
                    Path(Ink(0x9684db), 12, 80,16, 80,35);
                    Path(Ink(0xe6dfff), 13, 69,15, 91,15);
                    Path(Ink(0xaca1f5), 10, 120,36, 127,43);
                    Disk(80, 86, 56, Ink(0x8977c9));
                    Disk(80, 82, 56, Ink(0xc9bbff));
                    Disk(80, 82, 46, Ink(0x443b72));
                    Disk(80, 82, 44, Ink(0x352e58));
                    for (int j = 0; j < 12; ++j)
                    {
                        float x = Mathf.Sin(j * Mathf.PI / 6), y = Mathf.Cos(j * Mathf.PI / 6);
                        Path(Ink(0xe5daff), 3, 80+35*x,82+35*y, 80+39*x,82+39*y);
                    }
                    Path(Ink(0xf4eeff), 6, 80,56, 80,82, 100,94);
                    Disk(80, 82, 6, Ink(0xe3d7ff));
                    break;
            }
        }
    }
}
