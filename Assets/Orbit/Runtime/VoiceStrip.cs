using Orbit.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Orbit.Runtime
{
    internal sealed class VoiceStrip : VisualElement
    {
        private readonly float[] peaks;
        private int progress = -1;

        public VoiceStrip(VoiceWave wave)
        {
            peaks = wave?.Peaks(48);
            pickingMode = PickingMode.Ignore;
            AddToClassList("voice-strip");
            generateVisualContent += Draw;
        }

        public void Seek(float ratio)
        {
            int value = ratio < 0 ? -1 : Mathf.RoundToInt(Mathf.Clamp01(ratio) * 48);
            if (value == progress) return;
            progress = value;
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            float w = contentRect.width / 48, y = contentRect.height * .5f;
            if (w <= 0 || y <= 0) return;
            p.lineWidth = Mathf.Min(8, w * .62f);
            p.lineCap = LineCap.Round;
            for (int i = 0; i < 48; ++i)
            {
                float h = peaks == null ? 1f : 1f + Mathf.Sqrt(peaks[i]) * (y - 5);
                float x = w * (i + .5f);
                p.strokeColor = i < progress ? new Color32(255,244,238,255) :
                    new Color32(255,162,165,(byte)(peaks != null && progress < 0 ? 255 : 128));
                p.BeginPath();
                p.MoveTo(new Vector2(x, y - h));
                p.LineTo(new Vector2(x, y + h));
                p.Stroke();
            }
        }
    }
}
