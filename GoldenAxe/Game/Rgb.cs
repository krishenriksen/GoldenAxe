namespace GoldenAxe;

public sealed record Rgb(byte R, byte G, byte B)
{
    public static readonly Rgb Black = new(0, 0, 0), White = new(255, 255, 255);
    public int Bgra => unchecked((int)0xff000000) | R << 16 | G << 8 | B;
    public double Luminosity() => (0.299 * R + 0.587 * G + 0.114 * B) / 255;
}

internal static class ColorExtensions
{
    public static Rgb Lerp(this double t, Rgb a, Rgb b) =>
        new((byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));
}
