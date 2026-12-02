using WwvbDecoder.Host.Bridge;
using WwvbDecoder.Host.Chrome;

namespace WwvbDecoder.Host.Tests.Chrome;

public class TitleBarTests
{
    [Fact]
    public void Apply_NoWindow_ReportsFailureWithoutThrowing()
    {
        TitleBar.Apply(0, TitleBarColors.For(Theme.Dark)).ShouldBeFalse();
    }
}
