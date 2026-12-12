namespace StarChart3D;

/// <summary>
/// Maps Morgan-Keenan spectral classifications (and B-V colour indices when spectral text is absent)
/// to representative stellar RGB colours and spectral categories.
/// </summary>
public static class SpectralColorMapper
{
    /// <summary>
    /// Legend entries representing the primary stellar spectral categories displayed in the viewport.
    /// </summary>
    public static readonly IReadOnlyList<(string Code, string Label, Color Color)> LegendEntries =
    [
        ("O", "O (Blue >30,000K)", Color.FromArgb(145, 175, 255)),
        ("B", "B (Blue-White)", Color.FromArgb(175, 200, 255)),
        ("A", "A (White)", Color.FromArgb(215, 228, 255)),
        ("F", "F (Yellow-White)", Color.FromArgb(248, 246, 230)),
        ("G", "G (Yellow, e.g. Sol)", Color.FromArgb(255, 240, 170)),
        ("K", "K (Orange)", Color.FromArgb(255, 198, 125)),
        ("M", "M (Red Dwarf/Giant)", Color.FromArgb(255, 140, 95)),
        ("D", "D (White Dwarf)", Color.FromArgb(195, 242, 255))
    ];

    /// <summary>
    /// Extracts the primary spectral class letter from an HYG spectral string,
    /// skipping dwarf/subdwarf prefixes such as <c>dM5.5e</c> or <c>sdM4</c>.
    /// </summary>
    /// <param name="spectralClass">Raw spectral classification string from HYG.</param>
    /// <returns>Uppercase spectral class character, or <c>'?'</c> if unavailable.</returns>
    public static char ExtractPrimaryClass(string? spectralClass)
    {
        if (string.IsNullOrWhiteSpace(spectralClass))
        {
            return '?';
        }

        string s = spectralClass.Trim();

        // Handle subdwarf ("sdM4") and dwarf ("dM5.5e") prefixes before inspecting the temperature letter.
        if (s.StartsWith("sd", StringComparison.OrdinalIgnoreCase) && s.Length > 2)
        {
            s = s[2..];
        }
        else if ((s[0] == 'd' || s[0] == 'D') && s.Length > 1 && "OBAFGKM".Contains(char.ToUpperInvariant(s[1])))
        {
            // "dM5.5e" is a dwarf M star; "DA2" is a white dwarf ('D' followed by 'A'/'B'/'Z' etc. vs dwarf prefix).
            if (s[0] == 'd')
            {
                s = s[1..];
            }
        }

        foreach (char ch in s)
        {
            char upper = char.ToUpperInvariant(ch);
            if ("OBAFGKMDWCRNS".Contains(upper))
            {
                return upper;
            }
        }

        return '?';
    }

    /// <summary>
    /// Resolves the base display colour for a <see cref="Star"/> using its spectral class,
    /// falling back to its B-V <see cref="Star.ColorIndex"/> if spectral class is missing.
    /// </summary>
    /// <param name="star">The star to colour.</param>
    /// <returns>Base RGB <see cref="Color"/> (alpha 255).</returns>
    public static Color GetBaseColor(Star star)
    {
        ArgumentNullException.ThrowIfNull(star);

        return ExtractPrimaryClass(star.SpectralClass) switch
        {
            'O' => Color.FromArgb(145, 175, 255),
            'B' => Color.FromArgb(175, 200, 255),
            'A' => Color.FromArgb(215, 228, 255),
            'F' => Color.FromArgb(248, 246, 230),
            'G' => Color.FromArgb(255, 240, 170),
            'K' => Color.FromArgb(255, 198, 125),
            'M' => Color.FromArgb(255, 140, 95),
            'D' => Color.FromArgb(195, 242, 255),
            'W' => Color.FromArgb(135, 205, 255),
            'C' or 'R' or 'N' or 'S' => Color.FromArgb(255, 115, 85),
            _ => FromColorIndex(star.ColorIndex)
        };
    }

    private static Color FromColorIndex(double? ci)
    {
        if (!ci.HasValue || double.IsNaN(ci.Value))
        {
            return Color.FromArgb(210, 220, 235);
        }

        return ci.Value switch
        {
            < -0.15 => Color.FromArgb(155, 185, 255),
            < 0.15 => Color.FromArgb(210, 225, 255),
            < 0.45 => Color.FromArgb(248, 246, 230),
            < 0.80 => Color.FromArgb(255, 240, 170),
            < 1.35 => Color.FromArgb(255, 198, 125),
            _ => Color.FromArgb(255, 140, 95)
        };
    }
}
