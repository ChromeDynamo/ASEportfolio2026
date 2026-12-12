namespace StarChart3D;

/// <summary>
/// Generates deterministic, human-readable astronomical catalogue names for stars
/// that lack an explicit proper name in the HYG dataset.
/// </summary>
public static class CatalogueNameGenerator
{
    /// <summary>
    /// Generates a catalogue designation for a single <see cref="Star"/> using standard
    /// astronomical precedence: Bayer, Flamsteed, normalized Bf, Gliese, Hipparcos,
    /// Henry Draper, Harvard Revised, and finally the HYG identifier.
    /// </summary>
    /// <param name="star">The star to generate a catalogue name for.</param>
    /// <returns>A non-empty astronomical catalogue designation.</returns>
    public static string Generate(Star star)
    {
        ArgumentNullException.ThrowIfNull(star);

        string componentSuffix = star.Component is >= 2 and <= 26
            ? $" {(char)('A' + star.Component - 1)}"
            : string.Empty;

        if (!string.IsNullOrWhiteSpace(star.Constellation))
        {
            if (!string.IsNullOrWhiteSpace(star.Bayer))
            {
                return $"{star.Bayer.Trim()} {star.Constellation.Trim()}{componentSuffix}";
            }

            if (!string.IsNullOrWhiteSpace(star.Flamsteed))
            {
                return $"{star.Flamsteed.Trim()} {star.Constellation.Trim()}{componentSuffix}";
            }
        }

        if (!string.IsNullOrWhiteSpace(star.Bf))
        {
            string normalizedBf = NormalizeWhitespace(star.Bf);
            return string.IsNullOrEmpty(componentSuffix) || normalizedBf.EndsWith(componentSuffix.Trim(), StringComparison.Ordinal)
                ? normalizedBf
                : $"{normalizedBf}{componentSuffix}";
        }

        if (!string.IsNullOrWhiteSpace(star.Gl))
        {
            return NormalizeWhitespace(star.Gl);
        }

        if (star.Hip.HasValue)
        {
            return $"HIP {star.Hip.Value}";
        }

        if (star.Hd.HasValue)
        {
            return $"HD {star.Hd.Value}";
        }

        if (star.Hr.HasValue)
        {
            return $"HR {star.Hr.Value}";
        }

        return $"HYG {star.Id}";
    }

    /// <summary>
    /// Assigns <see cref="Star.CatalogueName"/> for every star in the supplied sequence,
    /// disambiguating any rare duplicate designations using Hipparcos or HYG identifiers.
    /// </summary>
    /// <param name="stars">The stars to assign catalogue names to.</param>
    public static void AssignCatalogueNames(IEnumerable<Star> stars)
    {
        ArgumentNullException.ThrowIfNull(stars);

        var starList = stars.ToList();
        var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        foreach (Star star in starList)
        {
            string candidate = Generate(star);
            star.CatalogueName = candidate;
            counts[candidate] = counts.GetValueOrDefault(candidate) + 1;
        }

        foreach (Star star in starList)
        {
            if (counts.TryGetValue(star.CatalogueName, out int occurrences) && occurrences > 1)
            {
                string disambiguator = star.Hip.HasValue ? $"HIP {star.Hip.Value}" : $"HYG {star.Id}";
                star.CatalogueName = $"{star.CatalogueName} ({disambiguator})";
            }
        }
    }

    private static string NormalizeWhitespace(string input)
    {
        string[] tokens = input.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return string.Join(' ', tokens);
    }
}
