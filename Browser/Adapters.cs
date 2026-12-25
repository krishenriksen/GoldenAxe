using System;
using System.IO;

// The build step converts PNGs to a width/height header and straight RGBA bytes.
namespace SkiaSharp
{
    internal readonly record struct SKColor(byte Red, byte Green, byte Blue, byte Alpha)
    {
        public static explicit operator uint(SKColor c) => (uint)(c.Alpha << 24 | c.Red << 16 | c.Green << 8 | c.Blue);
    }
    internal sealed class SKCodec(Stream stream) : IDisposable
    {
        internal Stream Data => stream;
        internal (int Width, int Height) Info { get; } = ReadHeader(stream);
        static (int, int) ReadHeader(Stream s) { using var r = new BinaryReader(s, System.Text.Encoding.UTF8, true); return (r.ReadInt32(), r.ReadInt32()); }
        public static SKCodec Create(Stream s) => new(s);
        public void Dispose() { }
    }
    internal sealed class SKBitmap : IDisposable
    {
        public int Width, Height;
        public SKColor[] Pixels;
        public static SKBitmap Decode(string path)
        {
            using var s = File.OpenRead(path);
            return Decode(SKCodec.Create(s));
        }
        public static SKBitmap Decode(SKCodec c)
        {
            var (w, h) = c.Info;
            var p = new SKColor[w * h];
            c.Data.ReadExactly(System.Runtime.InteropServices.MemoryMarshal.AsBytes(p.AsSpan()));
            return new() { Width = w, Height = h, Pixels = p };
        }
        public void Dispose() { }
    }
}
