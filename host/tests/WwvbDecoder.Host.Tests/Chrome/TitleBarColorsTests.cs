using WwvbDecoder.Host.Bridge;
using WwvbDecoder.Host.Chrome;

namespace WwvbDecoder.Host.Tests.Chrome;

public class TitleBarColorsTests
{
    [Fact]
    public void For_Dark_IsDarkModeWithThePagesBarAndForeground()
    {
        // #0f1319 and #e8ecf2 with their bytes as 0x00BBGGRR
        TitleBarColors.For(Theme.Dark).ShouldBe(new TitleBarColors(true, 0x0019130F, 0x00F2ECE8));
    }

    [Fact]
    public void For_Light_IsLightModeWithThePagesBarAndForeground()
    {
        // #ffffff and #111827 with their bytes as 0x00BBGGRR
        TitleBarColors
            .For(Theme.Light)
            .ShouldBe(new TitleBarColors(false, 0x00FFFFFF, 0x00271811));
    }

    [Fact]
    public void For_UnknownTheme_Throws()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => TitleBarColors.For((Theme)2));
    }
}
