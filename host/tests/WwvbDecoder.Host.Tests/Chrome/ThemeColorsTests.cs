using System.IO;
using System.Text.RegularExpressions;
using WwvbDecoder.Host.Bridge;
using WwvbDecoder.Host.Chrome;

namespace WwvbDecoder.Host.Tests.Chrome;

public class ThemeColorsTests
{
    [Theory]
    [InlineData(Theme.Light, ":root")]
    [InlineData(Theme.Dark, ".dark")]
    public void For_IsWhatThePageSays(Theme theme, string selector)
    {
        // Arrange: the theme's block in the page's stylesheet
        string block = Block(File.ReadAllText(IndexCss()), selector);

        // Act
        ThemeColors colors = ThemeColors.For(theme);

        // Assert
        colors.ShouldBe(
            new ThemeColors(
                Variable(block, "background"),
                Variable(block, "bar"),
                Variable(block, "foreground"),
                Variable(block, "signal")
            )
        );
    }

    [Fact]
    public void For_UnknownTheme_Throws()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => ThemeColors.For((Theme)2));
    }

    [Fact]
    public void Rgb_ReadsRedGreenAndBlueInThatOrder()
    {
        ThemeColors.Rgb("#0b6bcb").ShouldBe(((byte)0x0b, (byte)0x6b, (byte)0xcb));
    }

    private static string IndexCss()
    {
        for (
            DirectoryInfo? directory = new(AppContext.BaseDirectory);
            directory is not null;
            directory = directory.Parent
        )
        {
            string path = Path.Combine(directory.FullName, "ui", "src", "index.css");
            if (File.Exists(path))
            {
                return path;
            }
        }

        throw new FileNotFoundException("ui/src/index.css was not found above the tests.");
    }

    private static string Block(string css, string selector)
    {
        int start = css.IndexOf("\n" + selector + " {", StringComparison.Ordinal);
        start.ShouldBeGreaterThanOrEqualTo(0, selector);
        int end = css.IndexOf("\n}", start, StringComparison.Ordinal);
        return css[start..end];
    }

    private static string Variable(string block, string name)
    {
        Match match = Regex.Match(
            block,
            $@"--{name}:\s*(#[0-9a-f]{{6}});",
            RegexOptions.None,
            TimeSpan.FromSeconds(1)
        );
        match.Success.ShouldBeTrue(name);
        return match.Groups[1].Value;
    }
}
