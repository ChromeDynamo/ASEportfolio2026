using System.Globalization;
using System.Numerics;
using System.Text;

namespace StarChart3D;

/// <summary>
/// Loads, validates, and indexes a collection of <see cref="Star"/> records from a local HYG CSV file.
/// </summary>
public sealed class StarCollection
{
    private const double UnknownParallaxSentinelParsecs = 99999.0;

    private readonly List<Star> _stars = [];

    /// <summary>
    /// Initializes an empty <see cref="StarCollection"/>.
    /// </summary>
    public StarCollection()
    {
    }

    /// <summary>
    /// Initializes a <see cref="StarCollection"/> and immediately loads star data from the specified CSV file.
    /// </summary>
    /// <param name="csvFilePath">Path to the local HYG star dataset CSV file.</param>
    public StarCollection(string csvFilePath)
    {
        LoadFromCsv(csvFilePath);
    }

    /// <summary>
    /// Gets the read-only list of loaded stars.
    /// </summary>
    public IReadOnlyList<Star> Stars => _stars;

    /// <summary>
    /// Gets the total number of loaded stars.
    /// </summary>
    public int Count => _stars.Count;

    /// <summary>
    /// Gets the count of stars that have an explicit proper name in the catalogue.
    /// </summary>
    public int ProperNamedCount => _stars.Count(s => s.HasProperName);

    /// <summary>
    /// Gets the number of data rows skipped during the most recent load (for example, unknown parallax or malformed rows).
    /// </summary>
    public int SkippedRowCount { get; private set; }

    /// <summary>
    /// Resolves the directory containing bundled star catalogue CSV files.
    /// </summary>
    public static string DefaultDataDirectory => Path.Combine(AppContext.BaseDirectory, "Data");

    /// <summary>
    /// Resolves the default bundled dataset path (<c>Data/hyg_stars.csv</c>) relative to the application base directory.
    /// </summary>
    public static string DefaultDataPath => Path.Combine(DefaultDataDirectory, "hyg_stars.csv");

    /// <summary>
    /// Returns the paths of all <c>.csv</c> star datasets found in <see cref="DefaultDataDirectory"/>, ordered by file name.
    /// </summary>
    public static IReadOnlyList<string> GetAvailableDatasetPaths()
    {
        if (!Directory.Exists(DefaultDataDirectory))
        {
            return Array.Empty<string>();
        }

        return Directory
            .GetFiles(DefaultDataDirectory, "*.csv", SearchOption.TopDirectoryOnly)
            .OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>
    /// Loads the default bundled HYG dataset from <see cref="DefaultDataPath"/>.
    /// </summary>
    /// <returns>A populated <see cref="StarCollection"/>.</returns>
    public static StarCollection LoadDefault() => new(DefaultDataPath);

    /// <summary>
    /// Reads and parses star records from the specified HYG CSV file, replacing any previously loaded stars.
    /// </summary>
    /// <param name="csvFilePath">Path to the CSV file.</param>
    /// <exception cref="FileNotFoundException">Thrown when the specified CSV file does not exist.</exception>
    /// <exception cref="FormatException">Thrown when required HYG columns are missing from the CSV header.</exception>
    public void LoadFromCsv(string csvFilePath)
    {
        if (string.IsNullOrWhiteSpace(csvFilePath) || !File.Exists(csvFilePath))
        {
            throw new FileNotFoundException("Star dataset CSV file was not found.", csvFilePath);
        }

        _stars.Clear();
        SkippedRowCount = 0;

        using var reader = new StreamReader(csvFilePath, Encoding.UTF8);
        string? headerLine = reader.ReadLine();
        if (string.IsNullOrWhiteSpace(headerLine))
        {
            throw new FormatException("Star dataset CSV file is empty or missing a header row.");
        }

        Dictionary<string, int> columns = BuildColumnMap(ParseCsvLine(headerLine));
        ValidateRequiredColumns(columns);

        while (reader.ReadLine() is { } line)
        {
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            List<string> fields = ParseCsvLine(line);
            if (!TryParseStar(fields, columns, out Star? star) || star is null)
            {
                SkippedRowCount++;
                continue;
            }

            _stars.Add(star);
        }

        CatalogueNameGenerator.AssignCatalogueNames(_stars);
    }

    /// <summary>
    /// Returns all stars, optionally filtering to only those with an explicit proper name.
    /// </summary>
    /// <param name="properNamesOnly">If true, returns only stars with <see cref="Star.HasProperName"/> equal to true.</param>
    /// <returns>Matching stars in collection order.</returns>
    public IEnumerable<Star> GetStars(bool properNamesOnly = false) =>
        properNamesOnly ? _stars.Where(s => s.HasProperName) : _stars;

    /// <summary>
    /// Returns the nearest stars to the specified 3D position in light-years.
    /// </summary>
    /// <param name="originLightYears">Reference position in light-years.</param>
    /// <param name="count">Maximum number of nearest stars to return.</param>
    /// <param name="exclude">Optional star to exclude (e.g., the star currently occupied).</param>
    /// <returns>Stars ordered by ascending Euclidean distance from <paramref name="originLightYears"/>.</returns>
    public IReadOnlyList<Star> GetNearestStars(Vector3 originLightYears, int count, Star? exclude = null)
    {
        if (count <= 0)
        {
            return Array.Empty<Star>();
        }

        return _stars
            .Where(s => !ReferenceEquals(s, exclude))
            .OrderBy(s => Vector3.DistanceSquared(originLightYears, s.PositionLightYears))
            .Take(count)
            .ToList();
    }

    /// <summary>
    /// Finds a star by its unique HYG identifier.
    /// </summary>
    /// <param name="id">The HYG identifier.</param>
    /// <returns>The matching <see cref="Star"/>, or <c>null</c> if not found.</returns>
    public Star? FindById(int id) => _stars.FirstOrDefault(s => s.Id == id);

    /// <summary>
    /// Finds the first star whose proper name, catalogue name, or display name matches the supplied query (case-insensitive).
    /// </summary>
    /// <param name="name">Star name to search for.</param>
    /// <returns>The matching <see cref="Star"/>, or <c>null</c> if not found.</returns>
    public Star? FindByName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        string trimmed = name.Trim();
        return _stars.FirstOrDefault(s =>
            s.ProperName.Equals(trimmed, StringComparison.OrdinalIgnoreCase) ||
            s.CatalogueName.Equals(trimmed, StringComparison.OrdinalIgnoreCase) ||
            s.DisplayName.Equals(trimmed, StringComparison.OrdinalIgnoreCase));
    }

    private static Dictionary<string, int> BuildColumnMap(List<string> headers)
    {
        var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < headers.Count; i++)
        {
            string key = headers[i].Trim();
            if (!string.IsNullOrEmpty(key) && !map.ContainsKey(key))
            {
                map[key] = i;
            }
        }
        return map;
    }

    private static void ValidateRequiredColumns(Dictionary<string, int> columns)
    {
        string[] required = ["id", "proper", "ra", "dec", "dist", "mag", "spect", "x", "y", "z"];
        foreach (string col in required)
        {
            if (!columns.ContainsKey(col))
            {
                throw new FormatException($"Required HYG column '{col}' was not found in CSV header.");
            }
        }
    }

    private static bool TryParseStar(List<string> fields, Dictionary<string, int> columns, out Star? star)
    {
        star = null;

        if (!TryGetInt(fields, columns, "id", out int id) ||
            !TryGetDouble(fields, columns, "ra", out double ra) ||
            !TryGetDouble(fields, columns, "dec", out double dec) ||
            !TryGetDouble(fields, columns, "dist", out double dist) ||
            !TryGetDouble(fields, columns, "x", out double x) ||
            !TryGetDouble(fields, columns, "y", out double y) ||
            !TryGetDouble(fields, columns, "z", out double z) ||
            !TryGetDouble(fields, columns, "mag", out double mag))
        {
            return false;
        }

        if (dist < 0 || dist >= UnknownParallaxSentinelParsecs || double.IsNaN(dist) || double.IsInfinity(dist))
        {
            return false;
        }

        TryGetDouble(fields, columns, "absmag", out double absMag);
        int comp = TryGetInt(fields, columns, "comp", out int parsedComp) && parsedComp > 0 ? parsedComp : 1;

        star = new Star
        {
            Id = id,
            Hip = TryGetNullableInt(fields, columns, "hip"),
            Hd = TryGetNullableInt(fields, columns, "hd"),
            Hr = TryGetNullableInt(fields, columns, "hr"),
            Gl = GetString(fields, columns, "gl"),
            Bf = GetString(fields, columns, "bf"),
            ProperName = GetString(fields, columns, "proper"),
            RightAscension = ra,
            Declination = dec,
            DistanceParsecs = dist,
            X = x,
            Y = y,
            Z = z,
            Magnitude = mag,
            AbsoluteMagnitude = absMag,
            SpectralClass = GetString(fields, columns, "spect"),
            ColorIndex = TryGetNullableDouble(fields, columns, "ci"),
            Bayer = GetString(fields, columns, "bayer"),
            Flamsteed = GetString(fields, columns, "flam"),
            Constellation = GetString(fields, columns, "con"),
            Component = comp
        };

        return true;
    }

    private static string GetString(List<string> fields, Dictionary<string, int> columns, string key)
    {
        if (!columns.TryGetValue(key, out int idx) || idx >= fields.Count)
        {
            return string.Empty;
        }
        return fields[idx].Trim();
    }

    private static bool TryGetInt(List<string> fields, Dictionary<string, int> columns, string key, out int value)
    {
        value = 0;
        if (!columns.TryGetValue(key, out int idx) || idx >= fields.Count)
        {
            return false;
        }
        return int.TryParse(fields[idx].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }

    private static int? TryGetNullableInt(List<string> fields, Dictionary<string, int> columns, string key) =>
        TryGetInt(fields, columns, key, out int value) ? value : null;

    private static bool TryGetDouble(List<string> fields, Dictionary<string, int> columns, string key, out double value)
    {
        value = 0;
        if (!columns.TryGetValue(key, out int idx) || idx >= fields.Count)
        {
            return false;
        }
        return double.TryParse(fields[idx].Trim(), NumberStyles.Float | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
    }

    private static double? TryGetNullableDouble(List<string> fields, Dictionary<string, int> columns, string key) =>
        TryGetDouble(fields, columns, key, out double value) ? value : null;

    /// <summary>
    /// Parses a single RFC-4180 CSV line while respecting quoted fields and escaped double quotes.
    /// </summary>
    private static List<string> ParseCsvLine(string line)
    {
        var result = new List<string>();
        var current = new StringBuilder();
        bool inQuotes = false;

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];

            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < line.Length && line[i + 1] == '"')
                    {
                        current.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    current.Append(c);
                }
            }
            else if (c == '"')
            {
                inQuotes = true;
            }
            else if (c == ',')
            {
                result.Add(current.ToString());
                current.Clear();
            }
            else
            {
                current.Append(c);
            }
        }

        result.Add(current.ToString());
        return result;
    }
}
