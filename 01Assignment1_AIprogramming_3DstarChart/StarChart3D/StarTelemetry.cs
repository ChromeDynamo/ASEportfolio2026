using System.Numerics;

namespace StarChart3D;

/// <summary>
/// Computes derived astrophysical telemetry (solar luminosity ratio, effective surface temperature,
/// and catalogue cross-references) for display in the star inspector panel.
/// </summary>
public static class StarTelemetry
{
    private const double SolarAbsoluteMagnitude = 4.83;

    /// <summary>
    /// Estimates visual luminosity relative to Sol ($L / L_\odot$) from absolute visual magnitude.
    /// </summary>
    public static double EstimateLuminositySolar(double absoluteMagnitude) =>
        Math.Pow(10.0, 0.4 * (SolarAbsoluteMagnitude - absoluteMagnitude));

    /// <summary>
    /// Estimates stellar effective temperature (Kelvin) using Ballesteros' formula from the B-V colour index,
    /// returning <c>null</c> if <paramref name="colorIndex"/> is unavailable.
    /// </summary>
    public static double? EstimateTemperatureKelvin(double? colorIndex)
    {
        if (!colorIndex.HasValue || double.IsNaN(colorIndex.Value))
        {
            return null;
        }

        double bv = Math.Clamp(colorIndex.Value, -0.4, 2.5);
        return 4600.0 * (1.0 / (0.92 * bv + 1.7) + 1.0 / (0.92 * bv + 0.62));
    }

    /// <summary>
    /// Formats a multi-line astronomical telemetry summary for the supplied <see cref="Star"/>,
    /// including spectral class, effective temperature, solar luminosity, visual/absolute magnitude,
    /// heliocentric distance/coordinates, and catalogue cross-references.
    /// </summary>
    public static string FormatSummary(Star star)
    {
        ArgumentNullException.ThrowIfNull(star);

        string spec = string.IsNullOrWhiteSpace(star.SpectralClass) ? "?" : star.SpectralClass;
        double lum = EstimateLuminositySolar(star.AbsoluteMagnitude);
        string lumText = lum >= 100.0 ? $"{lum:F0} L☉" : (lum >= 0.01 ? $"{lum:F2} L☉" : $"{lum:E1} L☉");

        double? temp = EstimateTemperatureKelvin(star.ColorIndex);
        string tempText = temp.HasValue ? $"{temp.Value:F0} K" : "N/A";

        var refs = new List<string>();
        if (!string.IsNullOrWhiteSpace(star.Constellation)) refs.Add(star.Constellation);
        if (star.Hip.HasValue) refs.Add($"HIP {star.Hip.Value}");
        if (star.Hd.HasValue) refs.Add($"HD {star.Hd.Value}");
        if (!string.IsNullOrWhiteSpace(star.Gl)) refs.Add(star.Gl);
        string refLine = refs.Count > 0 ? string.Join(" | ", refs) : $"HYG {star.Id}";

        Vector3 posLy = star.PositionLightYears;
        return
            $"Spec: {spec} | Temp: ~{tempText} | Lum: {lumText}\n" +
            $"Mag: {star.Magnitude:F2} (Abs {star.AbsoluteMagnitude:F2}) | Sol Dist: {star.DistanceLightYears:F2} ly\n" +
            $"RA {star.RightAscension:F2}h | Dec {star.Declination:+0.0;-0.0;0.0}° | XYZ ({posLy.X:F1}, {posLy.Y:F1}, {posLy.Z:F1}) ly\n" +
            $"Refs: {refLine}";
    }
}
