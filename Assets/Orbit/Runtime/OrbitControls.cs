using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Orbit.Runtime
{
    internal enum Mark
    {
        None, Orbit, Library, Sliders, Check, Back, Forward, Down, Up, Play, Pause, Reset, List,
        Clock, Edit, Plus, Minus, Delete, Close, Copy, Volume, Muted, Eye, Center, Keyboard,
        Sun, Moon, Mountain, Save, Smiley, Arrow, Hand, Pin, Card, More, Note, Tray, Bell, Locate, Layers, Mic, Stop,
        Widgets, Time, Calendar, Habit, Photo
    }

    // All icons use the same 24-unit coordinates. They follow the control's foreground color.
    internal sealed class OrbitIcon : VisualElement
    {
        private Mark symbol;

        public OrbitIcon(Mark icon)
        {
            AddToClassList("glyph");
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            Set(icon);
        }

        public void Set(Mark icon)
        {
            if (symbol == icon) return;
            symbol = icon;
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext ctx)
        {
            float s = Mathf.Min(contentRect.width, contentRect.height) / 24;
            if (s <= 0 || symbol == Mark.None) return;
            var p = ctx.painter2D;
            p.strokeColor = p.fillColor = resolvedStyle.color;
            p.lineWidth = s * 1.94f;
            p.lineCap = LineCap.Round;
            p.lineJoin = LineJoin.Round;
            Vector2 Point(float x, float y) => new Vector2(s * x, s * y);
            void Line(params float[] path)
            {
                p.BeginPath();
                p.MoveTo(Point(path[0], path[1]));
                for (int i = 2; i < path.Length; i += 2) p.LineTo(Point(path[i], path[i + 1]));
                p.Stroke();
            }
            void Circle(float x, float y, float r, bool fill = false)
            {
                p.BeginPath();
                p.Arc(Point(x, y), r * s, 0, 360);
                if (fill) p.Fill();
                else p.Stroke();
            }
            void Arc(float x, float y, float r, float start, float end)
            {
                p.BeginPath();
                p.Arc(Point(x, y), r * s, start, end);
                p.Stroke();
            }
            switch (symbol)
            {
                case Mark.Photo:
                    Line(2,4,22,4,22,20,2,20,2,4);
                    Line(2,17,8,11,12,15,16,12,22,18);
                    Circle(16,8,1.8f,true);
                    break;
                case Mark.Widgets:
                    Line(3,3,10,3,10,11,3,11,3,3); Line(3,15,10,15,10,21,3,21,3,15);
                    Circle(17,6,3); Line(14,13,21,13,21,21,14,21,14,13);
                    break;
                case Mark.Time: Circle(12,12,9); Line(12,6,12,12,16,14); break;
                case Mark.Calendar:
                    Line(3,5,21,5,21,21,3,21,3,5); Line(3,10,21,10); Line(7,3,7,7); Line(17,3,17,7);
                    Circle(8,15,1.3f,true); Circle(13,15,1.3f,true);
                    break;
                case Mark.Habit:
                    Arc(12,12,9,20,325); Line(8,11,12,15,21,6);
                    break;
                case Mark.Mic:
                    Arc(12,6,3,180,360); Line(9,6,9,12); Line(15,6,15,12); Arc(12,12,3,0,180);
                    Arc(12,12,6.6f,0,180); Line(12,19,12,22); Line(9,22,15,22);
                    break;
                case Mark.Stop:
                    Line(5,5,19,5,19,19,5,19,5,5);
                    break;
                case Mark.Bell:
                    Line(3,17,5,14,5,10,6,6,9,3,12,2,15,3,18,6,19,10,19,14,21,17,3,17);
                    Arc(12,19,2.4f,15,165);
                    break;
                case Mark.Locate:
                    Circle(12,12,7.2f); Circle(12,12,2.4f,true);
                    Line(12,1,12,5); Line(12,19,12,23); Line(1,12,5,12); Line(19,12,23,12);
                    break;
                case Mark.Layers:
                    Line(2,7,12,2,22,7,12,12,2,7);
                    Line(2,12,12,17,22,12); Line(2,17,12,22,22,17);
                    break;
                case Mark.Orbit:
                    Circle(12, 12, 7.7f);
                    p.BeginPath();
                    p.MoveTo(Point(16, 5));
                    p.BezierCurveTo(Point(31, -1), Point(18, 15), Point(5, 19));
                    p.BezierCurveTo(Point(-2, 21), Point(2, 14), Point(5, 11));
                    p.Stroke();
                    Circle(19.2f, 16, 2.1f, true);
                    break;
                case Mark.Library:
                    for (int i = 0; i < 4; i++)
                    {
                        float x = 3 + (i % 2) * 11, y = 3 + (i / 2) * 11;
                        Line(x,y, x+7,y, x+7,y+7, x,y+7, x,y);
                    }
                    break;
                case Mark.Sliders:
                    Line(3,7, 6,7); Circle(9,7,2.7f); Line(12,7, 21,7);
                    Line(3,17, 12,17); Circle(15,17,2.7f); Line(18,17, 21,17);
                    break;
                case Mark.Check: p.lineWidth = s*2.6f; Line(4,12, 9.5f,17.5f, 20,6); break;
                case Mark.Back: Line(15.5f,5, 8.5f,12, 15.5f,19); break;
                case Mark.Forward: Line(8.5f,5, 15.5f,12, 8.5f,19); break;
                case Mark.Arrow: Line(3,12, 21,12); Line(14,5, 21,12, 14,19); break;
                case Mark.Up: Line(5,15,12,8,19,15); break;
                case Mark.Down: Line(5,9,12,16,19,9); break;
                case Mark.Play:
                    p.BeginPath(); p.MoveTo(Point(6,4)); p.LineTo(Point(20,12));
                    p.LineTo(Point(6,20)); p.ClosePath(); p.Fill(); p.Stroke(); break;
                case Mark.Pause: p.lineWidth = 4*s; Line(8,5,8,19); Line(16,5,16,19); break;
                case Mark.Reset: Arc(12,12,9,-146,170); Line(3,3,3,8,8,8); break;
                case Mark.List:
                    for (int j = 5; j <= 19; j += 7) { Circle(4,j,1.35f,true); Line(9,j,21,j); }
                    break;
                case Mark.Clock: Circle(12,12,9); Line(12,6,12,12,16,14); break;
                case Mark.Note:
                    Line(4,3,20,3,20,14,13,21,4,21,4,3);
                    Line(13,21,13,14,20,14); Line(8,8,16,8); break;
                case Mark.Tray:
                    Line(3,10,6,4,18,4,21,10,21,20,3,20,3,10);
                    Line(3,11,8,11,9,14,15,14,16,11,21,11); break;
                case Mark.More:
                    for (int i = 5; i <= 19; i += 7) Circle(i,12,1.8f,true);
                    break;
                case Mark.Pin:
                    Line(13,2,22,11,19,12,14,16,14,20,4,10,8,10,12,5,13,2);
                    Line(9,15,3,21); break;
                case Mark.Card:
                    Line(3,5,21,5,21,19,3,19,3,5);
                    Circle(8,10,1.3f,true); Line(6,16,10,13,13,15,16,11,19,15); break;
                case Mark.Edit:
                    Line(4,15,16,3,21,8,9,20,3,21,4,15); Line(13,6,18,11); break;
                case Mark.Plus: Line(12,4,12,20); Line(4,12,20,12); break;
                case Mark.Minus: Line(4,12,20,12); break;
                case Mark.Close: Line(5,5,19,19); Line(5,19,19,5); break;
                case Mark.Delete:
                    Line(3,6,21,6); Line(9,6,9,3,15,3,15,6);
                    Line(5,6,6,21,18,21,19,6); Line(10,10,10,17); Line(14,10,14,17); break;
                case Mark.Copy: Line(8,8,21,8,21,21,8,21,8,8); Line(5,16,3,16,3,3,16,3,16,5); break;
                case Mark.Volume:
                case Mark.Muted:
                    Line(3,9,7,9,12,4,12,20,7,15,3,15,3,9);
                    if (symbol == Mark.Volume) { Arc(11,12,6,-36,36); Arc(11,12,10,-39,39); }
                    else { Line(16,9,22,15); Line(16,15,22,9); }
                    break;
                case Mark.Center:
                    Circle(12,12,7); Circle(12,12,2,true);
                    Line(2,12,5,12); Line(19,12,22,12); Line(12,2,12,5); Line(12,19,12,22); break;
                case Mark.Eye:
                    p.BeginPath(); p.MoveTo(Point(2,12));
                    p.BezierCurveTo(Point(6,3), Point(18,3), Point(22,12));
                    p.BezierCurveTo(Point(18,21), Point(6,21), Point(2,12)); p.Stroke();
                    Circle(12,12,3); break;
                case Mark.Keyboard:
                    Line(2,5,22,5,22,19,2,19,2,5); Line(8,16,16,16);
                    for (int k = 6; k <= 18; k += 4) { Circle(k,9,1,true); Circle(k,12,1,true); }
                    break;
                case Mark.Sun:
                    Circle(12,12,4);
                    for (int k = 0; k < 8; k++)
                    {
                        float x = Mathf.Cos(k * Mathf.PI / 4), y = Mathf.Sin(k * Mathf.PI / 4);
                        Line(12+7*x,12+7*y,12+10*x,12+10*y);
                    }
                    break;
                case Mark.Moon:
                    p.BeginPath(); p.MoveTo(Point(9,3)); p.BezierCurveTo(Point(-4,8),Point(5,28),Point(20,17));
                    p.BezierCurveTo(Point(12,18),Point(6,12),Point(9,3)); p.Stroke(); break;
                case Mark.Mountain: Line(2,19,9,6,17,19,2,19); Line(13,12,16,8,22,19,17,19); break;
                case Mark.Save: Line(4,4,16,4,20,8,20,20,4,20,4,4); Line(8,19,8,13,16,13,16,19); Line(9,5,9,9,15,9,15,5); break;
                case Mark.Smiley: Circle(12,12,9); Circle(9,10,1,true); Circle(15,10,1,true); Arc(12,12,5,27,153); break;
                case Mark.Hand:
                    Line(8,19,4,13,6,11,9,14,9,4,12,4,12,10,18,10,20,13,18,20,10,20,8,19); break;
            }
        }
    }

    internal sealed class Control : Button
    {
        private readonly OrbitIcon glyph;
        private readonly Label caption;
        private Mark? lastIcon;

        public Control(VisualElement parent, string id, Mark icon, string label, Action action,
            string style = null) : base(action)
        {
            name = id;
            AddToClassList("action");
            if (style != null) AddToClassList(style);
            glyph = new OrbitIcon(icon);
            Add(glyph);
            caption = Ui.Label(this, label, "caption");
            Set(icon, label);
            parent.Add(this);
        }

        public void Set(Mark icon, string label)
        {
            if (lastIcon == icon && caption.text == label) return;
            lastIcon = icon;
            glyph.Set(icon);
            glyph.style.display = icon == Mark.None ? DisplayStyle.None : DisplayStyle.Flex;
            caption.text = label;
            caption.style.display = string.IsNullOrEmpty(label) ? DisplayStyle.None : DisplayStyle.Flex;
            EnableInClassList("solo", string.IsNullOrEmpty(label));
            EnableInClassList("text-only", icon == Mark.None);
        }
    }
}
