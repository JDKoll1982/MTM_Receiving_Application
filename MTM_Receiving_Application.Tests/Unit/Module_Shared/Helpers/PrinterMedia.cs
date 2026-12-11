namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Helpers;

/// <summary>
/// The media this application prints on. The geometry probes need a printer configured for one of these;
/// on anything else the driver reports an area the app never asks for, and the probe would be measuring
/// the machine rather than the code.
/// </summary>
public static class PrinterMedia
{
    /// <summary>Landscape sheet dimensions in millimetres.</summary>
    public static readonly (string Name, float WidthMillimeters, float HeightMillimeters)[] Supported =
    [
        ("8.5 x 11 sheet", 279.4f, 215.9f),
        ("6 x 4 thermal label", 152.4f, 101.6f),
        ("8.5 x 11 thick label", 279.4f, 215.9f),
    ];

    /// <summary>True when a measured page matches one of the media the application prints on.</summary>
    /// <param name="widthMillimeters">The measured width.</param>
    /// <param name="heightMillimeters">The measured height.</param>
    public static bool IsSupported(float widthMillimeters, float heightMillimeters) =>
        System.Array.Exists(
            Supported,
            media =>
                System.Math.Abs(media.WidthMillimeters - widthMillimeters) <= 0.5f
                && System.Math.Abs(media.HeightMillimeters - heightMillimeters) <= 0.5f
        );
}
