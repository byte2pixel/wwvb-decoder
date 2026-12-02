using WwvbDecoder.Core;
using WwvbDecoder.Host.Bridge;

namespace WwvbDecoder.Host.Services;

/// <summary>
/// The settings of the host.
/// </summary>
/// <param name="Source">The source kind.</param>
/// <param name="Port">The port.</param>
/// <param name="Capture">The capture filename.</param>
/// <param name="Speed">The speed.</param>
/// <param name="Noise">The noise.</param>
/// <param name="ReducedCarrierLevel">The reduced carrier level.</param>
/// <param name="Running">Whether the host is running.</param>
/// <param name="Theme">The page's theme. Optional in the file, which was written without it
/// before the theme was remembered, and dark when it is missing.</param>
public sealed record HostSettings(
    SourceKind Source,
    string? Port,
    string? Capture,
    double Speed,
    double Noise,
    PinLevel ReducedCarrierLevel,
    bool Running,
    Theme Theme = Theme.Dark
)
{
    /// <summary>
    /// The default settings.
    /// </summary>
    public static HostSettings Default =>
        new(SourceKind.Synthetic, null, null, 1.0, 0.0, PinLevel.High, false);
}
