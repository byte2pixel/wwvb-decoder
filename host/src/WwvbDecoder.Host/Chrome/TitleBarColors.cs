using WwvbDecoder.Host.Bridge;

namespace WwvbDecoder.Host.Chrome;

/// <summary>
/// How the window's title bar looks for one of the page's themes, so that it runs into the
/// app bar below it. Colors are Win32 <c>COLORREF</c> values, which hold the bytes as
/// <c>0x00BBGGRR</c>.
/// </summary>
/// <param name="DarkMode">True for light caption buttons on a dark bar.</param>
/// <param name="Caption">The bar's color.</param>
/// <param name="Text">The title's color.</param>
public readonly record struct TitleBarColors(bool DarkMode, uint Caption, uint Text)
{
    /// <summary>
    /// The title bar for <paramref name="theme"/>: the app bar's color behind the page's text.
    /// </summary>
    /// <param name="theme">The page's theme.</param>
    public static TitleBarColors For(Theme theme)
    {
        ThemeColors colors = ThemeColors.For(theme);
        return new(theme == Theme.Dark, ColorRef(colors.Bar), ColorRef(colors.Foreground));
    }

    private static uint ColorRef(string css)
    {
        (byte r, byte g, byte b) = ThemeColors.Rgb(css);
        return (uint)(r | (g << 8) | (b << 16));
    }
}
