using System;
using System.IO;
using System.Text;

namespace Erth.EditorTools {
    /// <summary>float 샘플(-1~1) → 16비트 PCM WAV 바이트. 범위를 넘는 값은 잘라낸다.</summary>
    public static class WavEncoder {
        private const int BytesPerSample = 2;

        public static byte[] Encode(float[] samples, int channels, int sampleRate) {
            using (var stream = new MemoryStream(44 + samples.Length * BytesPerSample))
            using (var w = new BinaryWriter(stream)) {
                int dataBytes = samples.Length * BytesPerSample;
                w.Write(Encoding.ASCII.GetBytes("RIFF"));
                w.Write(36 + dataBytes);
                w.Write(Encoding.ASCII.GetBytes("WAVE"));
                w.Write(Encoding.ASCII.GetBytes("fmt "));
                w.Write(16);
                w.Write((short)1);
                w.Write((short)channels);
                w.Write(sampleRate);
                w.Write(sampleRate * channels * BytesPerSample);
                w.Write((short)(channels * BytesPerSample));
                w.Write((short)(BytesPerSample * 8));
                w.Write(Encoding.ASCII.GetBytes("data"));
                w.Write(dataBytes);
                foreach (float s in samples) {
                    w.Write((short)Math.Round(Math.Max(-1f, Math.Min(1f, s)) * short.MaxValue));
                }
                w.Flush();
                return stream.ToArray();
            }
        }
    }
}
