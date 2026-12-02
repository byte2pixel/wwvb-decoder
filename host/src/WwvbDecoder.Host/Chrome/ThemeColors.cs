using System.Globalization;
using WwvbDecoder.Host.Bridge;

namespace WwvbDecoder.Host.Chrome;

/// <summary>
/// The page's colors that the window shows around and before the page: the title bar and the
/// loading view. Each is a CSS color, <c>#rrggbb</c>, as <c>ui/src/index.css</c> has it.
/// </summary>
/// <param name="Background">The page's <c>--background</c>.</param>
/// <param name="Bar">The app bar's <c>--bar</c>.</param>
/// <param name="Foreground">The page's <c>--foreground</c>.</param>
/// <param name="Signal">The signal's <c>--signal</c>.</param>
public sealed record ThemeColors(string Background, string Bar, string Foreground, string Signal)
{
    /// <summary>
    /// The colors of <paramref name="theme"/>. A test holds them to <c>index.css</c>.
    /// </summary>
    /// <param name="theme">The page's theme.</param>
    public static ThemeColors For(Theme theme) =>
        theme switch
        {
            Theme.Dark => new("#0b0e13", "#0f1319", "#e8ecf2", "#4cc2ff"),
            Theme.Light => new("#eef1f5", "#ffffff", "#111827", "#0b6bcb"),
            _ => throw new ArgumentOutOfRangeException(nameof(theme), theme, "Unknown theme."),
        };

    /// <summary>The red, green, and blue of a CSS color, <c>#rrggbb</c>.</summary>
    /// <param name="css">The color.</param>
    public static (byte R, byte G, byte B) Rgb(string css)
    {
        int rgb = int.Parse(css.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return ((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
    }
}
