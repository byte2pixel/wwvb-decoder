using System.Diagnostics;
using System.Runtime.InteropServices;

namespace WwvbDecoder.Host.Chrome;

/// <summary>
/// Colors a window's title bar through the Desktop Window Manager.
/// </summary>
public static partial class TitleBar
{
    private const int UseImmersiveDarkMode = 20;
    private const int CaptionColor = 35;
    private const int TextColor = 36;

    /// <summary>
    /// Gives the window's title bar <paramref name="colors"/>. Never throws: an attribute that
    /// Windows refuses is logged and left, as Windows 10 refuses the two colors.
    /// </summary>
    /// <param name="hwnd">The window's handle.</param>
    /// <param name="colors">The look to give it.</param>
    /// <returns>True when Windows took all three attributes.</returns>
    public static bool Apply(nint hwnd, TitleBarColors colors)
    {
        bool dark = Set(hwnd, UseImmersiveDarkMode, colors.DarkMode ? 1u : 0u);
        bool caption = Set(hwnd, CaptionColor, colors.Caption);
        bool text = Set(hwnd, TextColor, colors.Text);
        return dark && caption && text;
    }

    private static bool Set(nint hwnd, int attribute, uint value)
    {
        int result = DwmSetWindowAttribute(hwnd, attribute, ref value, sizeof(uint));
        if (result < 0)
        {
            Trace.TraceWarning(
                "DwmSetWindowAttribute({0}) failed with 0x{1:X8}.",
                attribute,
                result
            );
            return false;
        }

        return true;
    }

    [LibraryImport("dwmapi.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial int DwmSetWindowAttribute(
        nint hwnd,
        int attribute,
        ref uint value,
        int size
    );
}
