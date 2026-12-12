using System.Numerics;

namespace StarChart3D;

/// <summary>
/// Represents a single star loaded from the HYG v4.1 stellar catalogue,
/// storing astronomical identifiers, coordinates in parsecs and light-years,
/// apparent/absolute magnitudes, and spectral classification data.
/// </summary>
public sealed class Star
{
    /// <summary>
    /// Conversion factor from parsecs to light-years (1 parsec ≈ 3.26156 light-years).
    /// </summary>
    public const double ParsecsToLightYears = 3.26156;

    /// <summary>
    /// Unique HYG database identifier (0 represents Sol).
    /// </summary>
    public int Id { get; init; }

    /// <summary>
    /// Hipparcos catalogue identifier, if assigned.
    /// </summary>
    public int? Hip { get; init; }

    /// <summary>
    /// Henry Draper catalogue identifier, if assigned.
    /// </summary>
    public int? Hd { get; init; }

    /// <summary>
    /// Harvard Revised (Bright Star) catalogue identifier, if assigned.
    /// </summary>
    public int? Hr { get; init; }

    /// <summary>
    /// Gliese catalogue designation (e.g., "Gl 65A"), if assigned.
    /// </summary>
    public string Gl { get; init; } = string.Empty;

    /// <summary>
    /// Raw Bayer-Flamsteed designation string from HYG, if assigned.
    /// </summary>
    public string Bf { get; init; } = string.Empty;

    /// <summary>
    /// Traditional proper name of the star (e.g., "Sol", "Sirius"), or empty if unnamed.
    /// </summary>
    public string ProperName { get; init; } = string.Empty;

    /// <summary>
    /// Generated or resolved astronomical catalogue designation for stars without a proper name.
    /// </summary>
    public string CatalogueName { get; set; } = string.Empty;

    /// <summary>
    /// Gets a value indicating whether the star has an explicit proper name in the dataset.
    /// </summary>
    public bool HasProperName => !string.IsNullOrWhiteSpace(ProperName);

    /// <summary>
    /// Gets the preferred display name: <see cref="ProperName"/> if present, otherwise <see cref="CatalogueName"/>,
    /// falling back to the HYG identifier if no catalogue name has been assigned yet.
    /// </summary>
    public string DisplayName => HasProperName
        ? ProperName
        : (!string.IsNullOrWhiteSpace(CatalogueName) ? CatalogueName : $"HYG {Id}");

    /// <summary>
    /// Right Ascension in decimal hours (0 to 24).
    /// </summary>
    public double RightAscension { get; init; }

    /// <summary>
    /// Declination in decimal degrees (-90 to +90).
    /// </summary>
    public double Declination { get; init; }

    /// <summary>
    /// Heliocentric distance in parsecs.
    /// </summary>
    public double DistanceParsecs { get; init; }

    /// <summary>
    /// Gets the heliocentric distance in light-years.
    /// </summary>
    public double DistanceLightYears => DistanceParsecs * ParsecsToLightYears;

    /// <summary>
    /// Heliocentric equatorial Cartesian X coordinate in parsecs.
    /// </summary>
    public double X { get; init; }

    /// <summary>
    /// Heliocentric equatorial Cartesian Y coordinate in parsecs.
    /// </summary>
    public double Y { get; init; }

    /// <summary>
    /// Heliocentric equatorial Cartesian Z coordinate in parsecs.
    /// </summary>
    public double Z { get; init; }

    /// <summary>
    /// Gets the 3D heliocentric position vector converted to light-years for 3D rendering and navigation.
    /// </summary>
    public Vector3 PositionLightYears => new(
        (float)(X * ParsecsToLightYears),
        (float)(Y * ParsecsToLightYears),
        (float)(Z * ParsecsToLightYears));

    /// <summary>
    /// Apparent visual magnitude (smaller or negative values are brighter).
    /// </summary>
    public double Magnitude { get; init; }

    /// <summary>
    /// Absolute visual magnitude at 10 parsecs.
    /// </summary>
    public double AbsoluteMagnitude { get; init; }

    /// <summary>
    /// Morgan-Keenan spectral classification string (e.g., "G2V", "K3V", "dM5.5e").
    /// </summary>
    public string SpectralClass { get; init; } = string.Empty;

    /// <summary>
    /// B-V color index, if available in the dataset.
    /// </summary>
    public double? ColorIndex { get; init; }

    /// <summary>
    /// Bayer Greek-letter abbreviation (e.g., "Alp", "Tau"), if present.
    /// </summary>
    public string Bayer { get; init; } = string.Empty;

    /// <summary>
    /// Flamsteed number string (e.g., "61", "52"), if present.
    /// </summary>
    public string Flamsteed { get; init; } = string.Empty;

    /// <summary>
    /// Three-letter IAU constellation abbreviation (e.g., "Cet", "Cyg").
    /// </summary>
    public string Constellation { get; init; } = string.Empty;

    /// <summary>
    /// Multi-star system component index (1 for primary, 2+ for companions).
    /// </summary>
    public int Component { get; init; } = 1;

    /// <inheritdoc />
    public override string ToString() =>
        $"{DisplayName} ({(string.IsNullOrWhiteSpace(SpectralClass) ? "?" : SpectralClass)}, {DistanceLightYears:F2} ly, mag {Magnitude:F2})";
}
