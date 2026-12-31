using System;
using System.IO;

namespace Orbit.Core
{
    // Only the canonical mono PCM16 files written here are accepted. This is not a general WAV importer.
    public sealed class VoiceWave
    {
        public const int Limit = 30, Rate = 24000, MaxBytes = 44 + 2 * Limit * 96000;
        public readonly int Frequency;
        public readonly float[] Samples;
        public float Seconds => Samples.Length / (float)Frequency;

        private VoiceWave(int frequency, float[] samples)
        {
            Frequency = frequency;
            Samples = samples;
        }

        private static bool Valid(int rate, int frames) =>
            rate >= 8000 && rate <= 96000 && frames >= rate / 4 && frames <= Limit * rate;

        public static VoiceWave Capture(int rate, int channels, float[] input)
        {
            if (input == null || channels < 1 || channels > 8 || input.Length % channels != 0 ||
                !Valid(rate, input.Length / channels)) throw new InvalidDataException("Invalid recording");
            var mono = new float[input.Length / channels];
            for (int i = 0; i < mono.Length; ++i)
            {
                float sum = 0;
                for (int c = 0; c < channels; ++c)
                {
                    float sample = input[channels * i + c];
                    if (!float.IsNaN(sample)) sum += Math.Max(-1f, Math.Min(1f, sample));
                }
                mono[i] = sum / channels;
            }
            return new VoiceWave(rate, mono);
        }

        public byte[] Encode()
        {
            int size = 2 * Samples.Length;
            using (var stream = new MemoryStream(44 + size))
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(0x46464952); // RIFF
                writer.Write(36 + size);
                writer.Write(0x45564157); // WAVE
                writer.Write(0x20746d66); // fmt
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(Frequency);
                writer.Write(2 * Frequency);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write(0x61746164); // data
                writer.Write(size);
                foreach (float sample in Samples) writer.Write((short)Math.Round(sample * 32767));
                return stream.ToArray();
            }
        }

        public static VoiceWave Decode(byte[] bytes)
        {
            if (bytes == null || bytes.Length < 44 || bytes.Length > MaxBytes || bytes.Length % 2 != 0)
                throw new InvalidDataException("Bad audio length");
            using (var reader = new BinaryReader(new MemoryStream(bytes, false)))
            {
                if (reader.ReadInt32() != 0x46464952 || reader.ReadInt32() != bytes.Length - 8 ||
                    reader.ReadInt32() != 0x45564157 || reader.ReadInt32() != 0x20746d66 ||
                    reader.ReadInt32() != 16 || reader.ReadInt16() != 1 || reader.ReadInt16() != 1)
                    throw new InvalidDataException("Bad WAV header");
                int rate = reader.ReadInt32(), frames = (bytes.Length - 44) / 2;
                if (!Valid(rate, frames) || reader.ReadInt32() != 2 * rate || reader.ReadInt16() != 2 ||
                    reader.ReadInt16() != 16 || reader.ReadInt32() != 0x61746164 ||
                    reader.ReadInt32() != frames * 2) throw new InvalidDataException("Bad WAV format");
                var samples = new float[frames];
                for (int i = 0; i < frames; i++) samples[i] = reader.ReadInt16() / 32768f;
                return new VoiceWave(rate, samples);
            }
        }

        public float[] Peaks(int count)
        {
            var peaks = new float[count];
            for (int i = 0; i < Samples.Length; ++i)
            {
                int n = (int)((long)i * count / Samples.Length);
                peaks[n] = Math.Max(peaks[n], Math.Abs(Samples[i]));
            }
            return peaks;
        }
    }
}
