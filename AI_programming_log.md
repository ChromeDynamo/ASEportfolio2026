# AI Programming Log — Component 1 (3D Star Chart)

This log records all programming prompts, AI-generated code/decisions, and **critical engineering reviews** (bugs, limitations, misconceptions, and fixes) at each step of development.

---

## Phase 0 — Project Setup & Architecture Selection

**Timestamp:** 2026-12-04  
**Branch:** `main`

### Prompt 1 — Choosing a C# 3D UI Framework
> What are my C# UI/3D framework options in `.NET 10` for Component 1 (WinForms custom 3D, WPF `Viewport3D`, WinForms + OpenTK/MonoGame), and which is fastest and easiest to code, debug, and explain?

### AI Response Summary
- Compared three `.NET` Windows desktop approaches:
  1. **WinForms + Custom 3D Projection Engine (`System.Numerics` + Double-Buffered GDI+)** — Zero external NuGet/OpenGL setup, direct control over 3D-to-2D perspective projection, easy screen-space star labels, click hit-testing, dust streaks, and HUD overlays.
  2. **WPF (`Viewport3D` + 2D `Canvas` overlay)** — Native XAML UI, but `Viewport3D` struggles with thousands of individual 3D spheres unless batched into a single `MeshGeometry3D` and still requires manual 2D projection for crisp star text labels.
  3. **WinForms + OpenTK (`GLControl`) / MonoGame** — GPU shaders and meshes, but adds OpenGL shader/buffer boilerplate and font atlas complexity.
- Selected **WinForms (`net10.0-windows`) + Custom `System.Numerics` 3D Engine**.

### Engineering Critique & Verification
- **SDK Verification:** Checked `VisualStudioProjects.md` in `LeedsBeckettUniversityASE/ASEresources`, which explicitly specifies *"Make sure your project uses .net10 or greater"*. Verified `dotnet --info` shows `.NET SDK 10.0.403` and `Microsoft.WindowsDesktop.App 10.0.14` installed locally, so `TargetFramework` was set to `net10.0-windows` rather than `net8.0-windows`.
- **Critique of WinForms GDI+ Choice:** While GDI+ is CPU-bound compared to OpenGL, rendering 2,000–10,000 stars as projected 2D circles/glows with `BufferedGraphics` / double-buffering easily sustains interactive frame rates and keeps the rendering pipeline completely transparent for code walkthroughs and Feature 4 extensions (spaceship wireframe/polygons, cockpit HUD, route overlays). If we later add solid shaded 3D models in Feature 4, we must implement painter's-algorithm depth sorting (`z`-sorting) manually since GDI+ has no hardware depth buffer.

---

### Prompt 2 — Initial Project Skeleton (`StarChart3D`)
> Scaffold a clean `.NET 10` WinForms solution inside `01Assignment1_AIprogramming_3DstarChart` with `GenerateDocumentationFile` enabled for DocFX, and verify it builds.

### Generated Files
- `01Assignment1_AIprogramming_3DstarChart/StarChart3D.sln`
- `01Assignment1_AIprogramming_3DstarChart/StarChart3D/StarChart3D.csproj`
- `01Assignment1_AIprogramming_3DstarChart/StarChart3D/Program.cs`
- `01Assignment1_AIprogramming_3DstarChart/StarChart3D/MainForm.cs`

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0-windows</TargetFramework>
    <Nullable>enable</Nullable>
    <UseWindowsForms>true</UseWindowsForms>
    <ImplicitUsings>enable</ImplicitUsings>
    <GenerateDocumentationFile>true</GenerateDocumentationFile>
    <AssemblyName>StarChart3D</AssemblyName>
    <RootNamespace>StarChart3D</RootNamespace>
  </PropertyGroup>
</Project>
```

```csharp
// Program.cs
namespace StarChart3D;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}

// MainForm.cs
namespace StarChart3D;

public class MainForm : Form
{
    public MainForm()
    {
        Text = "3D Star Chart - ASE Component 1";
        Size = new Size(1280, 800);
        MinimumSize = new Size(960, 600);
        BackColor = Color.Black;
        StartPosition = FormStartPosition.CenterScreen;
    }
}
```

### Engineering Critique & Issues Encountered
- **DocFX Compatibility:** Enabled `<GenerateDocumentationFile>true</GenerateDocumentationFile>` and XML doc comments on `Program` and `MainForm` immediately so there are no missing-XML-doc surprises when DocFX builds from `docfx.json`.
- **Environment Build Issue:** Running `dotnet build` inside a restricted environment failed during automatic NuGet restore due to `NuGet.Config` read permissions under `AppData\Roaming\NuGet`. Running `dotnet restore` once followed by `dotnet build --no-restore` resolved this cleanly with 0 warnings and 0 errors.
- **Template Preservation:** Kept `.gitkeep` and the placeholder lines in `README.md` (`Name`, `Group`, `Course`, `Tutor`, YouTube links) intact so personal details can be filled in prior to final submission without breaking any template requirements.

---

## Feature 1 — The Star Chart (`feature1-create-star-chart`)

### Commit 1 — Curated HYG Dataset & `Star.cs` Data Model

**Timestamp:** 2026-12-07  
**Branch:** `feature1-create-star-chart`

#### Prompt 3 — Curate Local HYG Star CSV & Create `Star.cs`
> Create a local CSV dataset from `hygdata_v41.csv` containing at least 2,000 real stars (excluding unknown-distance `100000` pc sentinels) configured to copy to the build output directory, and write `Star.cs` in C# to represent all relevant star fields, catalogue identifiers, and both parsec and light-year 3D coordinates.

#### Generated Code (`Star.cs` & `.csproj` update)
Added `Data/hyg_stars.csv` (10,306 stars, 2.86 MB) with `<CopyToOutputDirectory>PreserveNewest</CopyToOutputDirectory>` in `StarChart3D.csproj`, and created `Star.cs`:

```csharp
using System.Numerics;

namespace StarChart3D;

public sealed class Star
{
    public const double ParsecsToLightYears = 3.26156;

    public int Id { get; init; }
    public int? Hip { get; init; }
    public int? Hd { get; init; }
    public int? Hr { get; init; }
    public string Gl { get; init; } = string.Empty;
    public string Bf { get; init; } = string.Empty;
    public string ProperName { get; init; } = string.Empty;
    public string CatalogueName { get; set; } = string.Empty;

    public bool HasProperName => !string.IsNullOrWhiteSpace(ProperName);

    public string DisplayName => HasProperName
        ? ProperName
        : (!string.IsNullOrWhiteSpace(CatalogueName) ? CatalogueName : $"HYG {Id}");

    public double RightAscension { get; init; }
    public double Declination { get; init; }
    public double DistanceParsecs { get; init; }
    public double DistanceLightYears => DistanceParsecs * ParsecsToLightYears;
    public double X { get; init; }
    public double Y { get; init; }
    public double Z { get; init; }

    public Vector3 PositionLightYears => new(
        (float)(X * ParsecsToLightYears),
        (float)(Y * ParsecsToLightYears),
        (float)(Z * ParsecsToLightYears));

    public double Magnitude { get; init; }
    public double AbsoluteMagnitude { get; init; }
    public string SpectralClass { get; init; } = string.Empty;
    public double? ColorIndex { get; init; }
    public string Bayer { get; init; } = string.Empty;
    public string Flamsteed { get; init; } = string.Empty;
    public string Constellation { get; init; } = string.Empty;
    public int Component { get; init; } = 1;
}
```

#### Engineering Critique & Decisions
- **Separating `ProperName`, `CatalogueName`, and `HasProperName`:** A common AI mistake is overwriting `Name` directly with the generated catalogue name during CSV loading. If you overwrite `ProperName`, Feature 2's requirement to *"filter stars without proper name"* becomes impossible to implement reliably. Keeping `ProperName` immutable (`init`) and computing `HasProperName` solely from `ProperName` preserves filtering accuracy.
- **Nullable Catalogue IDs (`int? Hip`, `Hd`, `Hr`):** In `hyg_stars.csv`, nearby red dwarfs like Gl 65A (`id=118079`) have empty `hip`, `hd`, and `hr` columns. Using `int` with `0` as a default would risk colliding or appearing valid; `int?` explicitly models missing catalogue numbers.
- **Precision (`double` vs `float`):** Kept astronomical coordinates (`X`, `Y`, `Z`, `DistanceParsecs`, `RightAscension`, `Declination`) as `double` to preserve full HYG precision for distance/bearing/path calculations in Feature 3, while exposing `PositionLightYears` as `System.Numerics.Vector3` (`float`) for fast 3D camera projection.
- **Verification:** `dotnet build --no-restore StarChart3D.sln` succeeded with 0 warnings and 0 errors.

---

### Commit 2 — Catalogue Name Generation (`CatalogueNameGenerator.cs`)

**Timestamp:** 2026-12-07  
**Branch:** `feature1-create-star-chart`

#### Prompt 4 — Generate Catalogue Names for Unnamed Stars
> Implement `CatalogueNameGenerator.cs` to generate readable astronomical catalogue designations for stars without proper names, using HYG fields (`Bayer`, `Flamsteed`, `Constellation`, `Bf`, `Gl`, `Hip`, `Hd`, `Hr`, `Id`) and preventing duplicate names in binary systems.

#### Generated Code (`CatalogueNameGenerator.cs`)
```csharp
public static class CatalogueNameGenerator
{
    public static string Generate(Star star)
    {
        ArgumentNullException.ThrowIfNull(star);

        string componentSuffix = star.Component is >= 2 and <= 26
            ? $" {(char)('A' + star.Component - 1)}"
            : string.Empty;

        if (!string.IsNullOrWhiteSpace(star.Constellation))
        {
            if (!string.IsNullOrWhiteSpace(star.Bayer))
                return $"{star.Bayer.Trim()} {star.Constellation.Trim()}{componentSuffix}";

            if (!string.IsNullOrWhiteSpace(star.Flamsteed))
                return $"{star.Flamsteed.Trim()} {star.Constellation.Trim()}{componentSuffix}";
        }

        if (!string.IsNullOrWhiteSpace(star.Bf))
        {
            string normalizedBf = NormalizeWhitespace(star.Bf);
            return string.IsNullOrEmpty(componentSuffix) || normalizedBf.EndsWith(componentSuffix.Trim(), StringComparison.Ordinal)
                ? normalizedBf
                : $"{normalizedBf}{componentSuffix}";
        }

        if (!string.IsNullOrWhiteSpace(star.Gl))
            return NormalizeWhitespace(star.Gl);

        if (star.Hip.HasValue) return $"HIP {star.Hip.Value}";
        if (star.Hd.HasValue)  return $"HD {star.Hd.Value}";
        if (star.Hr.HasValue)  return $"HR {star.Hr.Value}";

        return $"HYG {star.Id}";
    }
}
```
*(Also includes `AssignCatalogueNames(IEnumerable<Star>)` to detect and disambiguate any duplicate generated designations using `HIP` or `HYG` IDs.)*

#### Engineering Critique & Decisions
- **Why not just return `star.Bf` directly?** Inspecting the real HYG CSV showed `bf` contains uneven padding (`"61    Cyg"`) and concatenated Flamsteed+Bayer tokens (`"52Tau Cet"`). Preferring structured `Bayer`/`Flamsteed` + `Constellation` produces cleaner labels (`"Tau Cet"`, `"61 Cyg"`), while `NormalizeWhitespace` cleans any fallback `Bf` strings.
- **Binary Star Name Collisions:** In HYG, both components of 61 Cygni (`id=103879`, `comp=1` and `id=103883`, `comp=2`) share `flam="61"`, `con="Cyg"`. Without checking `Component` and adding a second-pass uniqueness disambiguator in `AssignCatalogueNames`, both stars would display identically as `"61 Cyg"` in lists and 3D labels.
- **Verification:** `dotnet build --no-restore StarChart3D.sln` succeeded with 0 warnings and 0 errors.

---

### Commit 3 — `StarCollection.cs` & Runtime Data Verification

**Timestamp:** 2026-12-07  
**Branch:** `feature1-create-star-chart`

#### Prompt 5 — Implement `StarCollection.cs` and Verify Data Loading
> Create `StarCollection.cs` to read `Data/hyg_stars.csv` into `Star` objects, assign catalogue names via `CatalogueNameGenerator`, support filtering proper-named vs all stars and nearest-star queries, and verify the loaded dataset at runtime.

#### Generated Code (`StarCollection.cs`, `MainForm.cs`, `Program.cs`)

```csharp
// StarCollection.cs
using System.Globalization;
using System.Numerics;
using System.Text;

namespace StarChart3D;

public sealed class StarCollection
{
    private const double UnknownParallaxSentinelParsecs = 99999.0;
    private readonly List<Star> _stars = [];

    public StarCollection() { }

    public StarCollection(string csvFilePath)
    {
        LoadFromCsv(csvFilePath);
    }

    public IReadOnlyList<Star> Stars => _stars;
    public int Count => _stars.Count;
    public int ProperNamedCount => _stars.Count(s => s.HasProperName);
    public int SkippedRowCount { get; private set; }

    public static string DefaultDataPath => Path.Combine(AppContext.BaseDirectory, "Data", "hyg_stars.csv");
    public static StarCollection LoadDefault() => new(DefaultDataPath);

    public void LoadFromCsv(string csvFilePath)
    {
        if (string.IsNullOrWhiteSpace(csvFilePath) || !File.Exists(csvFilePath))
            throw new FileNotFoundException("Star dataset CSV file was not found.", csvFilePath);

        _stars.Clear();
        SkippedRowCount = 0;

        using var reader = new StreamReader(csvFilePath, Encoding.UTF8);
        string? headerLine = reader.ReadLine();
        if (string.IsNullOrWhiteSpace(headerLine))
            throw new FormatException("Star dataset CSV file is empty or missing a header row.");

        Dictionary<string, int> columns = BuildColumnMap(ParseCsvLine(headerLine));
        ValidateRequiredColumns(columns);

        while (reader.ReadLine() is { } line)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;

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

    public IEnumerable<Star> GetStars(bool properNamesOnly = false) =>
        properNamesOnly ? _stars.Where(s => s.HasProperName) : _stars;

    public IReadOnlyList<Star> GetNearestStars(Vector3 originLightYears, int count, Star? exclude = null)
    {
        if (count <= 0) return Array.Empty<Star>();

        return _stars
            .Where(s => !ReferenceEquals(s, exclude))
            .OrderBy(s => Vector3.DistanceSquared(originLightYears, s.PositionLightYears))
            .Take(count)
            .ToList();
    }

    public Star? FindById(int id) => _stars.FirstOrDefault(s => s.Id == id);

    public Star? FindByName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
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
                map[key] = i;
        }
        return map;
    }

    private static void ValidateRequiredColumns(Dictionary<string, int> columns)
    {
        string[] required = ["id", "proper", "ra", "dec", "dist", "mag", "spect", "x", "y", "z"];
        foreach (string col in required)
        {
            if (!columns.ContainsKey(col))
                throw new FormatException($"Required HYG column '{col}' was not found in CSV header.");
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
            return false;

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
                    if (i + 1 < line.Length && line[i + 1] == '"') { current.Append('"'); i++; }
                    else inQuotes = false;
                }
                else current.Append(c);
            }
            else if (c == '"') inQuotes = true;
            else if (c == ',') { result.Add(current.ToString()); current.Clear(); }
            else current.Append(c);
        }

        result.Add(current.ToString());
        return result;
    }
}
```

*(Also updated `MainForm.cs` to load `StarCollection.LoadDefault()` and display the loaded star count in the top status bar—with 3D star rendering deferred to Feature 2—and added `--verify-data` in `Program.cs` for headless CLI verification.)*

#### Engineering Critique & Bugs Avoided
1. **Brittle Hardcoded Column Indices:** Typical AI-generated CSV parsers hardcode indices such as `values[6]` or `values[12]`. If columns are reordered or a different HYG snapshot is used, the parser silently misreads data. Mapping header column names dynamically via `Dictionary<string, int>` and validating required columns prevents silent corruption.
2. **Naive `line.Split(',')` Bug:** Star fields or notes containing quoted commas (such as `"Campbell's Hydrogen Star"` or quoted designations) shift all subsequent columns under naive `Split(',')`. Writing a state-machine `ParseCsvLine` handles quotes and escaped `""` safely.
3. **Locale-Sensitive Parsing Bug:** Calling `double.Parse(s)` without `CultureInfo.InvariantCulture` breaks on European locales where `,` is the decimal separator. All numeric parsing uses `CultureInfo.InvariantCulture`.
4. **Working Directory vs. `AppContext.BaseDirectory`:** Loading `"Data/hyg_stars.csv"` as a bare relative path fails when launched from a different working directory (e.g., `dotnet run` or a shortcut). Resolving via `Path.Combine(AppContext.BaseDirectory, "Data", "hyg_stars.csv")` avoids `FileNotFoundException`.
5. **Runtime Verification Output (`dotnet run -- --verify-data`):**
   - `Loaded stars: 10306 (Proper-named: 461, Skipped: 0)`
   - `Sol: Sol (G2V, 0.00 ly, mag -26.70)`
   - `Tau Ceti (unnamed in HYG proper): Tau Cet (G8V, 11.91 ly, mag 3.49)`
   - `61 Cyg A: 61 Cyg (K5V, 11.37 ly, mag 5.20)` / `61 Cyg B: 61 Cyg B (K7V, 11.41 ly, mag 6.05)`
   - Nearest 5 stars verified: Proxima Centauri (4.23 ly), Toliman (4.32 ly), Rigil Kentaurus (4.32 ly), Barnard's Star (5.95 ly), Wolf 359 (7.80 ly).

---

## Feature 2 — 3D Visualising the Star Chart (`feature2-visualising-star-chart`)

### Commit 1 — 3D Perspective Camera & Point/Shape Star Rendering

**Timestamp:** 2026-12-11  
**Branch:** `feature2-visualising-star-chart`

#### Prompt 6 — Create `Camera3D.cs` and `StarViewportPanel.cs` to Render Stars in 3D
> Implement a 3D perspective camera (`Camera3D.cs`) and a double-buffered WinForms viewport (`StarViewportPanel.cs`) that projects all loaded stars from light-year coordinates onto screen space, scales star size by depth and absolute magnitude, and renders them in `MainForm.cs`.

#### Generated Code (`Camera3D.cs`, `StarViewportPanel.cs`, `MainForm.cs`)
```csharp
// Camera3D.cs
using System.Numerics;

namespace StarChart3D;

public sealed class Camera3D
{
    private const float MinDistanceLightYears = 0.5f;
    private const float MaxDistanceLightYears = 2500f;
    private const float MaxPitchRadians = 1.48f;

    public Vector3 Target { get; set; } = Vector3.Zero;
    public float Yaw { get; set; } = 0.6f;
    public float Pitch { get; private set; } = 0.35f;
    public float Distance { get; private set; } = 40f;
    public float FieldOfViewDegrees { get; set; } = 60f;

    public Vector3 EyePosition => Target + BackwardVector * Distance;
    public Vector3 Forward => -BackwardVector;
    public Vector3 Right => Vector3.Normalize(Vector3.Cross(Forward, Vector3.UnitZ));
    public Vector3 Up => Vector3.Normalize(Vector3.Cross(Right, Forward));

    private Vector3 BackwardVector
    {
        get
        {
            float cosPitch = MathF.Cos(Pitch);
            float sinPitch = MathF.Sin(Pitch);
            float cosYaw = MathF.Cos(Yaw);
            float sinYaw = MathF.Sin(Yaw);
            return Vector3.Normalize(new Vector3(cosPitch * cosYaw, cosPitch * sinYaw, sinPitch));
        }
    }

    public void Rotate(float deltaYawRadians, float deltaPitchRadians)
    {
        Yaw += deltaYawRadians;
        Pitch = Math.Clamp(Pitch + deltaPitchRadians, -MaxPitchRadians, MaxPitchRadians);
    }

    public void ZoomByFactor(float zoomFactor)
    {
        if (zoomFactor <= 0f || float.IsNaN(zoomFactor)) return;
        Distance = Math.Clamp(Distance * zoomFactor, MinDistanceLightYears, MaxDistanceLightYears);
    }

    public void Pan(float rightDelta, float upDelta, float forwardDelta = 0f)
    {
        Target += Right * rightDelta + Up * upDelta + Forward * forwardDelta;
    }

    public void Reset()
    {
        Target = Vector3.Zero;
        Yaw = 0.6f;
        Pitch = 0.35f;
        Distance = 40f;
    }

    public bool TryProject(Vector3 worldPosition, int viewportWidth, int viewportHeight, out PointF screenPoint, out float depthLightYears)
    {
        screenPoint = PointF.Empty;
        depthLightYears = 0f;
        if (viewportWidth <= 0 || viewportHeight <= 0) return false;

        Vector3 forward = Forward;
        Vector3 right = Vector3.Normalize(Vector3.Cross(forward, Vector3.UnitZ));
        Vector3 up = Vector3.Normalize(Vector3.Cross(right, forward));

        Vector3 delta = worldPosition - EyePosition;
        float camZ = Vector3.Dot(delta, forward);
        if (camZ <= 0.1f) return false;

        float camX = Vector3.Dot(delta, right);
        float camY = Vector3.Dot(delta, up);
        float fovRadians = FieldOfViewDegrees * (MathF.PI / 180f);
        float focalLength = (viewportHeight * 0.5f) / MathF.Tan(fovRadians * 0.5f);

        float sx = viewportWidth * 0.5f + (camX / camZ) * focalLength;
        float sy = viewportHeight * 0.5f - (camY / camZ) * focalLength;
        if (sx < -64f || sx > viewportWidth + 64f || sy < -64f || sy > viewportHeight + 64f) return false;

        screenPoint = new PointF(sx, sy);
        depthLightYears = camZ;
        return true;
    }
}
```

```csharp
// StarViewportPanel.cs (core projection & paint loop)
protected override void OnPaint(PaintEventArgs e)
{
    base.OnPaint(e);
    Graphics g = e.Graphics;
    g.SmoothingMode = SmoothingMode.AntiAlias;
    g.Clear(BackColor);

    if (_starCollection is null || Width <= 0 || Height <= 0) return;

    DrawOriginCrosshair(g);
    BuildProjectedStars();
    _projectedBuffer.Sort((a, b) => b.Depth.CompareTo(a.Depth));

    using var coreBrush = new SolidBrush(Color.White);
    using var haloBrush = new SolidBrush(Color.FromArgb(70, 180, 210, 255));

    foreach (ProjectedStar item in _projectedBuffer)
    {
        float r = item.Radius;
        if (r >= 2.2f)
        {
            float haloRadius = r * 2.1f;
            g.FillEllipse(haloBrush, item.Screen.X - haloRadius, item.Screen.Y - haloRadius, haloRadius * 2f, haloRadius * 2f);
        }
        coreBrush.Color = item.Color;
        g.FillEllipse(coreBrush, item.Screen.X - r, item.Screen.Y - r, r * 2f, r * 2f);
    }

    DrawHudOverlay(g, _projectedBuffer.Count);
}
```

#### Engineering Critique & Decisions
1. **Avoiding Per-Star Vector Re-normalization:** Calling `Camera.TryProject()` inside a 10,306-star loop would recompute `EyePosition`, `Forward`, `Right`, `Up`, and `MathF.Tan` 10,306 times per frame. Precomputing the camera basis once in `BuildProjectedStars()` eliminates redundant trigonometry and keeps GDI+ redraws responsive.
2. **Gimbal-Flip Prevention:** Pitch is clamped to `±1.48` radians (~±85°) because `Vector3.Cross(Forward, Vector3.UnitZ)` becomes degenerate (zero length) if the camera looks straight up/down along the Z pole.
3. **Apparent Magnitude vs. Absolute Magnitude in 3D:** Using raw `Magnitude` (apparent brightness as seen from Earth) would make Sol (`-26.7`) dominate the screen even from 1,000 ly away, while dim nearby red dwarfs would look tiny even right beside the camera. Using `AbsoluteMagnitude` combined with `1 / camZ` perspective attenuation behaves consistently regardless of where the camera flies.
4. **WinForms Dock Z-Order Bug Avoided:** In `MainForm.cs`, `Controls.Add(_viewport)` (`DockStyle.Fill`) is added *before* `Controls.Add(_statusLabel)` (`DockStyle.Top`). Reversing that order causes `_statusLabel` to overlap the top 36 pixels of the viewport.
5. **`.NET 10` WinForms Analyzer Error (`WFO1000`) Caught & Fixed:** The first build failed with `error WFO1000: Property 'StarCollection' does not configure the code serialization for its property content`. In .NET 9/10 WinForms, custom `Control` properties that hold runtime domain data must be decorated with `[Browsable(false)]` and `[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]` so the WinForms designer does not attempt to serialize them.
6. **Verification:** Re-ran `dotnet build --no-restore StarChart3D.sln`, which succeeded with 0 warnings and 0 errors.

---

### Commit 2 — Star Name Labels & Proper-Name Filtering

**Timestamp:** 2026-12-11  
**Branch:** `feature2-visualising-star-chart`

#### Prompt 7 — Render Star Names and Filter Stars Without Proper Names
> Add 3D-projected star name labels (`StarViewportPanel.cs`) with overlap avoidance so labels remain legible, and add UI toggles in `MainForm.cs` to toggle star name labels and filter out stars that do not have an explicit proper name.

#### Generated Code (`StarViewportPanel.cs` label & filter additions, `MainForm.cs`)
```csharp
// Added to StarViewportPanel.cs
[Browsable(false)]
[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
public bool ProperNamesOnly
{
    get => _properNamesOnly;
    set { if (_properNamesOnly == value) return; _properNamesOnly = value; Invalidate(); }
}

[Browsable(false)]
[DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
public bool ShowStarNames
{
    get => _showStarNames;
    set { if (_showStarNames == value) return; _showStarNames = value; Invalidate(); }
}

private void DrawStarLabels(Graphics g)
{
    _placedLabelBounds.Clear();

    List<ProjectedStar> labelCandidates = _projectedBuffer
        .Where(p => p.Screen.X >= 8f && p.Screen.X <= Width - 80f && p.Screen.Y >= 8f && p.Screen.Y <= Height - 40f)
        .OrderByDescending(p => p.Star.Id == 0 ? 10_000f : 0f)
        .ThenByDescending(p => p.Star.HasProperName ? 1_000f : 0f)
        .ThenBy(p => p.Depth + (float)p.Star.AbsoluteMagnitude * 2.5f)
        .Take(MaxLabelsPerFrame * 4)
        .ToList();

    // ... measures string bounds and checks OverlapsExistingLabel(rect) before drawing
}
```

#### Engineering Critique & Decisions
1. **Preventing Unreadable Label Overlap:** Drawing text for all ~10,000 projected stars produces an illegible white blur. Limiting labels to `MaxLabelsPerFrame` (85) prioritized by Sol → proper-named stars → closest/brightest stars and rejecting bounding-box collisions keeps the chart readable at interactive frame rates.
2. **Visual Distinction Between Proper & Catalogue Names:** Proper-named stars render in brighter white-blue (`Alpha = 225`), Sol renders in bold warm gold, and catalogue-named stars render in softer steel-blue (`Alpha = 165`) so real historical names stand out immediately when all 10,306 stars are visible.
3. **Why `ProperNamesOnly` Filters at `StarCollection.GetStars(_properNamesOnly)`:** Filtering before 3D projection avoids wasting matrix/dot-product math and sorting on 9,845 hidden stars when the filter is enabled.
4. **Verification:** `dotnet build --no-restore StarChart3D.sln` succeeded with 0 errors (2 `CS8602` nullable warnings in `MainForm.cs`, resolved in Commit 3).

---

### Commit 3 — Spectral Class Colouring & Legend (`SpectralColorMapper.cs`)

**Timestamp:** 2026-12-11  
**Branch:** `feature2-visualising-star-chart`

#### Prompt 8 — Render Stars in Spectral Class Colour and Fix `CS8602` Warnings
> Create `SpectralColorMapper.cs` to map HYG spectral classes (including `sd`/`d` prefixes, white dwarfs `D`, and B-V `ColorIndex` fallbacks) to star colours, render a spectral legend overlay in `StarViewportPanel.cs`, and resolve the `CS8602` nullable warnings in `MainForm.cs`.

#### Generated Code (`SpectralColorMapper.cs`)
```csharp
public static class SpectralColorMapper
{
    public static char ExtractPrimaryClass(string? spectralClass)
    {
        if (string.IsNullOrWhiteSpace(spectralClass)) return '?';
        string s = spectralClass.Trim();

        if (s.StartsWith("sd", StringComparison.OrdinalIgnoreCase) && s.Length > 2)
            s = s[2..];
        else if (s[0] == 'd' && s.Length > 1 && "OBAFGKM".Contains(char.ToUpperInvariant(s[1])))
            s = s[1..];

        foreach (char ch in s)
        {
            char upper = char.ToUpperInvariant(ch);
            if ("OBAFGKMDWCRNS".Contains(upper)) return upper;
        }
        return '?';
    }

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
}
```

#### Engineering Critique & Bugs Fixed
1. **Naive `spect[0]` Misclassification Bug:** Simply reading `SpectralClass[0]` breaks on real HYG entries like `sdM4` (Barnard's Star) and `dM5.5e` (Gl 65A/B), and conflates lowercase `d` (dwarf prefix) with uppercase `D` (white dwarfs such as `DA2`). Stripping `sd` and lowercase `d` prefixes before scanning fixes this cleanly.
2. **B-V Color Index Fallback:** Stars lacking a spectral classification string fall back to `Star.ColorIndex` (`ci`) instead of losing colour differentiation.
3. **Fixing `CS8602` Nullable Compiler Warnings:** Commit 2 produced two `CS8602` warnings in `MainForm.cs` because `_viewport` was assigned *after* checkbox `CheckedChanged` lambdas referenced `_viewport`. Moving `_viewport` initialization ahead of `_topBar` event wiring eliminates the nullable warnings cleanly.
4. **Verification:** `dotnet build --no-restore StarChart3D.sln` succeeded with 0 warnings and 0 errors.

---

### Commit 4 — Mouse & Keyboard Zoom, Pan, and Scan Controls

**Timestamp:** 2026-12-11  
**Branch:** `feature2-visualising-star-chart`

#### Prompt 9 — Add Mouse and Keyboard Zoom, Pan, and Scan Controls
> Add interactive mouse (left-drag scan/orbit, right/middle/shift-drag pan, mouse wheel zoom) and smooth keyboard controls (arrow keys scan, `WASD`/`QE` pan, `+`/`-`/`PgUp`/`PgDn` zoom, `R` reset view) in `StarViewportPanel.cs` and `MainForm.cs`, plus a Reset View button and on-screen controls legend.

#### Generated Code (`StarViewportPanel.cs` input handlers & `MainForm.cs` `ProcessCmdKey`)
```csharp
// Continuous 60 Hz keyboard camera stepping in StarViewportPanel.cs
private void OnInputTimerTick(object? sender, EventArgs e)
{
    if (_pressedKeys.Count == 0) { _inputTimer.Stop(); return; }

    const float rotateStep = 0.032f;
    float panStep = MathF.Max(0.12f, Camera.Distance * 0.022f);
    bool changed = false;

    if (_pressedKeys.Contains(Keys.Left))  { Camera.Rotate(-rotateStep, 0f); changed = true; }
    if (_pressedKeys.Contains(Keys.Right)) { Camera.Rotate(rotateStep, 0f); changed = true; }
    if (_pressedKeys.Contains(Keys.Up))    { Camera.Rotate(0f, rotateStep); changed = true; }
    if (_pressedKeys.Contains(Keys.Down))  { Camera.Rotate(0f, -rotateStep); changed = true; }

    if (_pressedKeys.Contains(Keys.A)) { Camera.Pan(-panStep, 0f); changed = true; }
    if (_pressedKeys.Contains(Keys.D)) { Camera.Pan(panStep, 0f); changed = true; }
    if (_pressedKeys.Contains(Keys.W)) { Camera.Pan(0f, panStep); changed = true; }
    if (_pressedKeys.Contains(Keys.S)) { Camera.Pan(0f, -panStep); changed = true; }
    if (_pressedKeys.Contains(Keys.E)) { Camera.Pan(0f, 0f, panStep); changed = true; }
    if (_pressedKeys.Contains(Keys.Q)) { Camera.Pan(0f, 0f, -panStep); changed = true; }

    if (_pressedKeys.Contains(Keys.Oemplus) || _pressedKeys.Contains(Keys.Add) || _pressedKeys.Contains(Keys.PageUp))
        { Camera.ZoomByFactor(0.95f); changed = true; }
    if (_pressedKeys.Contains(Keys.OemMinus) || _pressedKeys.Contains(Keys.Subtract) || _pressedKeys.Contains(Keys.PageDown))
        { Camera.ZoomByFactor(1.052f); changed = true; }

    if (changed) Invalidate();
}
```

#### Engineering Critique & WinForms Bugs Avoided
1. **Arrow Keys Swallowed by WinForms Focus Navigation:** Without overriding `IsInputKey` on `StarViewportPanel` and `ProcessCmdKey` on `MainForm`, pressing arrow keys moves focus between toolbar checkboxes/buttons instead of scanning the 3D chart. Handling `ProcessCmdKey` + returning focus to `_viewport` after toolbar clicks keeps keyboard navigation responsive at all times.
2. **Stuttery OS Key-Repeat vs. 60 Hz Held-Key Timer:** Driving movement directly from `OnKeyDown` suffers from Windows' initial repeat delay (~500 ms) and cannot smoothly combine simultaneous keys (e.g., panning diagonally with `W+D` while zooming). Maintaining `_pressedKeys` with a 16 ms `Timer` (and clearing on `OnLostFocus`, plus proper timer disposal in `Dispose`) provides smooth motion.
3. **Exponential vs. Linear Zoom:** Subtracting a fixed `Distance -= 5f` feels sluggish at 500 ly and overshoots below zero near 2 ly. Multiplicative scaling (`Distance * 0.88f` per wheel notch) keeps zoom speed perceptually uniform from 0.5 ly to 2,500 ly.
4. **Verification:** `dotnet build --no-restore StarChart3D.sln` succeeded with 0 warnings and 0 errors.

---

### Commit 5 — Runtime Dataset Switcher (`bigstarchart.csv`, `hyg_stars.csv`, `starchart.csv`)

**Timestamp:** 2026-12-11  
**Branch:** `feature2-visualising-star-chart`

#### Prompt 10 — Support Switching Between Multiple Local HYG Datasets
> Two additional CSV datasets (`bigstarchart.csv` and `starchart.csv`) were added to `Data/`. Update the project and UI so all `.csv` datasets in `Data/` copy to output and users can switch freely between them at runtime.

#### Generated Changes (`StarChart3D.csproj`, `StarCollection.cs`, `MainForm.cs`, `Program.cs`)
- Changed `<Content Include="Data\hyg_stars.csv">` to `<Content Include="Data\*.csv">` in `StarChart3D.csproj`.
- Added `StarCollection.DefaultDataDirectory` and `StarCollection.GetAvailableDatasetPaths()` to discover all `.csv` files in `Data/`.
- Added a `Dataset:` `ComboBox` (`DropDownStyle.DropDownList`) in `MainForm.cs` that reloads `_starCollection.LoadFromCsv(...)`, refreshes the 3D viewport, updates the status bar (including skipped sentinel count), and restores focus to `_viewport`.

#### Engineering Critique & Data Findings
1. **Sentinel Filtering Verified on `starchart.csv`:** Inspecting the newly added files revealed that `starchart.csv` has 499 rows, of which 6 contain the `100000` parsec unknown-parallax sentinel, while `bigstarchart.csv` has 2,000 rows (88 proper-named, 1,912 unnamed) and `hyg_stars.csv` has 10,306 rows (461 proper-named, 9,845 unnamed). Because `StarCollection.TryParseStar` filters `dist >= 99999`, switching to `starchart.csv` cleanly loads 493 valid stars and reports `6 sentinel/invalid skipped` without rendering a distorted 100,000 pc shell.
2. **Dropdown Keyboard Conflict Guard:** In `MainForm.ProcessCmdKey`, arrow keys are only intercepted for 3D camera scanning when `!_datasetComboBox.DroppedDown`, ensuring normal keyboard navigation inside the dropdown list when open.

---

### Code Review & Architecture Q&A (Features 1 & 2)

**Timestamp:** 2026-12-11  
**Branch:** `feature2-visualising-star-chart`

#### Review Question 1 — *Why does `Camera3D` clamp `Pitch` instead of allowing full ±90° or 360° vertical rotation?*
- **Explanation:** In `Camera3D`, the camera's horizontal `Right` axis is computed via `Vector3.Normalize(Vector3.Cross(Forward, Vector3.UnitZ))`. If `Pitch` reaches `±90°` (`±π/2` radians), `Forward` aligns directly with `Vector3.UnitZ` `(0, 0, ±1)`. The cross product of two parallel vectors is the zero vector `(0, 0, 0)`, and normalizing `(0, 0, 0)` produces `NaN` coordinates—causing all projected screen coordinates to break—while rotating past `±90°` would abruptly invert the horizon (gimbal flip). Clamping `Pitch` to `±1.48` radians (~`±85°`) guarantees `Right` and `Up` remain valid orthonormal basis vectors.

#### Review Question 2 — *Why is `Vector3.DistanceSquared` used in `StarCollection.GetNearestStars` instead of `Vector3.Distance`?*
- **Explanation:** `Vector3.Distance` computes `MathF.Sqrt(...)` for every star in the collection. Since `sqrt(x)` is strictly increasing for non-negative numbers, comparing squared distances produces the exact same nearest-star ordering across all 10,306 stars without executing 10,306 square-root calls per sort. Actual `Sqrt` distance in light-years only needs to be calculated for the small subset of returned stars.

#### Review Question 3 — *UI Tweak Request: Switching Freely Between Multiple Datasets (`hyg_stars.csv`, `bigstarchart.csv`, `starchart.csv`)*
- **Review & Change:** Requested a toolbar control to switch between all three star CSV files in `Data/` without restarting or editing code. Added `StarCollection.GetAvailableDatasetPaths()` and the `Dataset:` `ComboBox` in `MainForm.cs` (Commit 5), with `ProcessCmdKey` updated so dropdown arrow-key navigation is preserved when open and focus returns to `_viewport` after selection.

#### Review Question 4 — *Why does `StarViewportPanel` sort `_projectedBuffer` far-to-near (`b.Depth.CompareTo(a.Depth)`) before drawing?*
- **Explanation:** WinForms GDI+ draws onto a 2D surface without a hardware Z-buffer (depth buffer). Sorting projected stars descending by `Depth` (`camZ`) implements the **painter's algorithm**: distant faint background stars are drawn first, and closer, brighter stars and their soft halos paint cleanly over them instead of being overwritten by stars behind them.

#### Review Question 5 — *Why did we precompute `eye`, `forward`, `right`, `up`, and `focalLength` in `BuildProjectedStars` instead of calling `Camera.TryProject()` inside the star loop?*
- **Explanation:** `Camera3D.TryProject()` recalculates `EyePosition`, `Forward`, `Right`, `Up`, `MathF.Cross`, `Vector3.Normalize`, and `MathF.Tan` on every call. Across 10,306 stars per frame, calling `TryProject()` inside the loop would repeat that vector and trigonometry math >10,000 times per repaint. Computing the camera basis once before the loop leaves only three dot products and two divisions per star.

#### Review Question 6 — *Why does `StarCollection` map header column names with `BuildColumnMap` and parse with `ParseCsvLine` instead of `line.Split(',')` and `values[7]`?*
- **Explanation:** Hardcoding magic column indices like `values[7]` breaks silently if columns are reordered or a slightly different CSV export is loaded, whereas `BuildColumnMap` looks up columns dynamically by header name and validates required columns up front. Similarly, naive `line.Split(',')` breaks whenever a quoted text field contains a comma; `ParseCsvLine` tracks quote state and escaped `""` pairs per RFC-4180.

#### Review Question 7 — *Why does `SpectralColorMapper` strip `sd` and lowercase `d` prefixes before picking the spectral letter?*
- **Explanation:** Real HYG entries use prefixes such as `sdM4` (Barnard's Star, subdwarf M) and `dM5.5e` (Gl 65A/B, dwarf M), while white dwarfs use uppercase `D` (`DA2`). Taking `spect[0]` naively would misclassify Barnard's Star as `S`-type and `dM5.5e` as a white dwarf. Stripping `sd` and lowercase `d` (when followed by `O/B/A/F/G/K/M`) preserves accurate red-dwarf vs. white-dwarf colouring.

#### Review Question 8 — *Why does `MainForm.Controls.Add` add `_viewport` (`DockStyle.Fill`) before `_topBar` (`DockStyle.Top`)?*
- **Explanation:** WinForms processes docked controls in reverse z-order (from the back of `Controls` toward index 0). Adding `_viewport` (`DockStyle.Fill`) first and `_topBar` (`DockStyle.Top`) second ensures WinForms reserves the top 42 pixels for `_topBar` first and fills the remaining client rectangle with `_viewport`, rather than letting `_topBar` overlap the top of the 3D viewport.

---

## Feature 3 — 3D Movement (`feature3-3d_movement`)

### Commit 1 — Initial Star System 3D Fly-In Animation (`StarFlightAnimator.cs`)

**Timestamp:** 2026-12-11  
**Branch:** `feature3-3d_movement`

#### Prompt 11 — Implement Smooth 3D Animation Towards the Initial Star System
> Create `StarFlightAnimator.cs` to animate the 3D camera smoothly toward the initial star system (`Sol`) on startup and dataset switch using cubic ease-in-out interpolation and frame-rate-independent delta timing, plus a Replay Intro button and active system reticle in `StarViewportPanel.cs`.

#### Generated Code (`StarFlightAnimator.cs` & `Camera3D.SetPose`)
```csharp
// StarFlightAnimator.cs
public sealed class StarFlightAnimator
{
    private Vector3 _startTarget;
    private Vector3 _endTarget;
    private float _startDistance;
    private float _endDistance;
    private float _startYaw;
    private float _endYaw;
    private float _startPitch;
    private float _endPitch;
    private bool _interpolateAngles;
    private float _durationSeconds;
    private float _elapsedSeconds;

    public bool IsAnimating { get; private set; }
    public float Progress => _durationSeconds > 0f ? Math.Clamp(_elapsedSeconds / _durationSeconds, 0f, 1f) : 1f;
    public Star? DestinationStar { get; private set; }
    public Vector3 CurrentVelocityLightYearsPerSec { get; private set; }

    public void StartIntroApproach(Star initialStar, Camera3D camera, float durationSeconds = 3.2f)
    {
        DestinationStar = initialStar;
        _startTarget = initialStar.PositionLightYears + new Vector3(-45f, -35f, 18f);
        _endTarget = initialStar.PositionLightYears;
        _startDistance = 240f;
        _endDistance = 18f;
        _startYaw = -0.35f;
        _endYaw = 0.6f;
        _startPitch = 0.65f;
        _endPitch = 0.32f;
        _interpolateAngles = true;
        _durationSeconds = Math.Max(0.4f, durationSeconds);
        _elapsedSeconds = 0f;
        IsAnimating = true;
        camera.SetPose(_startTarget, _startYaw, _startPitch, _startDistance);
    }

    public bool Update(float deltaSeconds, Camera3D camera)
    {
        if (!IsAnimating || deltaSeconds <= 0f) return false;

        Vector3 previousEye = camera.EyePosition;
        _elapsedSeconds = Math.Min(_elapsedSeconds + deltaSeconds, _durationSeconds);
        float eased = EaseInOutCubic(Progress);

        Vector3 target = Vector3.Lerp(_startTarget, _endTarget, eased);
        float distance = float.Lerp(_startDistance, _endDistance, eased);
        float yaw = _interpolateAngles ? float.Lerp(_startYaw, _endYaw, eased) : camera.Yaw;
        float pitch = _interpolateAngles ? float.Lerp(_startPitch, _endPitch, eased) : camera.Pitch;

        camera.SetPose(target, yaw, pitch, distance);
        CurrentVelocityLightYearsPerSec = (camera.EyePosition - previousEye) / Math.Max(deltaSeconds, 0.001f);

        if (_elapsedSeconds >= _durationSeconds)
        {
            IsAnimating = false;
            CurrentVelocityLightYearsPerSec = Vector3.Zero;
            return true;
        }
        return false;
    }

    private static float EaseInOutCubic(float t) =>
        t < 0.5f ? 4f * t * t * t : 1f - MathF.Pow(-2f * t + 2f, 3f) * 0.5f;
}
```

#### Engineering Critique & Decisions
1. **Frame-Rate-Independent `Stopwatch` Delta vs. Fixed `16 ms` Assumption:** WinForms `Timer` ticks are not guaranteed to fire every 16 ms when painting 10,306 stars. Measuring real elapsed time with `Stopwatch` (clamped to `[0.001, 0.1]` s) keeps animation duration consistent across varying CPU loads and prevents huge jumps if the window is dragged or paused.
2. **Unified Frame Timer & Power Efficiency:** Replaced the input-only timer with a single `_frameTimer` in `StarViewportPanel.cs` that automatically stops via `UpdateTimerActivity()` whenever no animation is running and no keys are held, avoiding idle CPU usage.
3. **Cubic Easing vs. Linear Interpolation:** Linear `Lerp` starts and stops with jarring velocity discontinuities; `EaseInOutCubic` smoothly accelerates away from deep space and decelerates cleanly into orbit around `Sol`.
4. **Verification:** `dotnet build --no-restore StarChart3D.sln` succeeded with 0 warnings and 0 errors.

---

### Commit 2 — 3D Space Dust Motion Animation (`SpaceDustField.cs`)

**Timestamp:** 2026-12-11  
**Branch:** `feature3-3d_movement`

#### Prompt 12 — Add 3D Dust Animation for Slow-Speed Motion Illusion
> Create `SpaceDustField.cs` to simulate 180 local 3D dust motes around the camera eye position with seamless spatial wrapping, smooth edge fading, and velocity-scaled streak lines during both ambient slow-speed cruise and active star-to-star flight, plus a `Space Dust` toggle in `MainForm.cs`.

#### Generated Code (`SpaceDustField.cs`)
```csharp
public sealed class SpaceDustField
{
    private const float HalfExtent = 12f;
    private const float BoxSize = HalfExtent * 2f;
    private const float IdleDriftSpeed = 1.8f;

    private readonly Vector3[] _offsets;
    private readonly float[] _brightness;

    public void Update(float deltaSeconds, Camera3D camera, Vector3 cameraDeltaLightYears)
    {
        if (deltaSeconds <= 0f) return;

        Vector3 relativeShift = -cameraDeltaLightYears - camera.Forward * (IdleDriftSpeed * deltaSeconds);
        for (int i = 0; i < _offsets.Length; i++)
        {
            Vector3 p = _offsets[i] + relativeShift;
            _offsets[i] = new Vector3(WrapAxis(p.X), WrapAxis(p.Y), WrapAxis(p.Z));
        }
    }

    public void Render(Graphics g, Camera3D camera, int viewportWidth, int viewportHeight, Vector3 flightVelocityLightYearsPerSec)
    {
        // Projects camera-relative dust offsets and draws 3D velocity-aligned streaks or soft motes
        // with boundary + depth alpha attenuation so particles never pop abruptly.
    }
}
```

#### Engineering Critique & Decisions
1. **Camera-Relative Wrapping Box vs. Static World Dust:** Fixed world-space dust particles around Sol disappear as soon as the user pans or flies 30 ly away. Storing offsets relative to `Camera.EyePosition` and wrapping across `[−12, +12]` ly ensures infinite continuous dust anywhere in the 3D star chart with fixed memory (`180` vectors).
2. **Edge-Fade Alpha Guard:** Without fading alpha near `±HalfExtent`, wrapping particles from back to front causes visible "popping" at the edges of the screen. Multiplying `edgeFade * depthFade` keeps transitions smooth.
3. **True 3D Projected Streaks vs. 2D Screen-Space Rain:** Projecting both `offset` and `offset + streakTailWorld` creates perspective-accurate radial streaks radiating from the flight vanishing point instead of flat 2D lines.
4. **Verification:** `dotnet build --no-restore StarChart3D.sln` succeeded with 0 warnings and 0 errors.

---

### Commit 3 — Local Stars Navigation List (`NavigationMath.cs` & Side Panel)

**Timestamp:** 2026-12-11  
**Branch:** `feature3-3d_movement`

#### Prompt 13 — Compute Local Stars with Distance, Bearing, and Path Angles
> Create `NavigationMath.cs` to compute the 8 nearest navigable local stars around the current star with distance in light-years, equatorial bearing in degrees (`0°–360°`), and vertical path angle in degrees (`-90°–+90°`), and display them in a docked navigation side panel in `MainForm.cs`.

#### Generated Code (`NavigationMath.cs`)
```csharp
public sealed record LocalStarRoute(
    Star Destination,
    double DistanceLightYears,
    double BearingDegrees,
    double PathDegrees);

public static class NavigationMath
{
    private const double RadiansToDegrees = 180.0 / Math.PI;

    public static LocalStarRoute CalculateRoute(Star origin, Star destination)
    {
        double dx = (destination.X - origin.X) * Star.ParsecsToLightYears;
        double dy = (destination.Y - origin.Y) * Star.ParsecsToLightYears;
        double dz = (destination.Z - origin.Z) * Star.ParsecsToLightYears;

        double planarDistance = Math.Sqrt(dx * dx + dy * dy);
        double distanceLy = Math.Sqrt(dx * dx + dy * dy + dz * dz);

        double bearing = planarDistance > 1e-9 ? Math.Atan2(dy, dx) * RadiansToDegrees : 0.0;
        if (bearing < 0.0) bearing += 360.0;

        double path = distanceLy > 1e-9 ? Math.Atan2(dz, planarDistance) * RadiansToDegrees : 0.0;
        return new LocalStarRoute(destination, distanceLy, bearing, path);
    }

    public static IReadOnlyList<LocalStarRoute> GetNearestRoutes(
        StarCollection collection, Star origin, int count = 8, bool properNamesOnly = false)
    {
        int clampedCount = Math.Clamp(count, 1, 25);
        Vector3 originPos = origin.PositionLightYears;

        return collection.GetStars(properNamesOnly)
            .Where(s => s.Id != origin.Id)
            .OrderBy(s => Vector3.DistanceSquared(originPos, s.PositionLightYears))
            .Take(clampedCount)
            .Select(s => CalculateRoute(origin, s))
            .ToList();
    }
}
```

#### Engineering Critique & Decisions
1. **`double` Precision in `NavigationMath` vs. `float` `Vector3`:** Although `GetNearestRoutes` uses `Vector3.DistanceSquared` for fast nearest-neighbor sorting, `CalculateRoute` computes `dx`, `dy`, `dz`, `Atan2`, and `Sqrt` from the raw `double` parsec coordinates to avoid single-precision rounding errors in bearings and distances.
2. **Co-located Zero-Planar-Distance Guard:** Checking `planarDistance > 1e-9` prevents `Atan2(0, 0)` ambiguity for stars directly along the polar Z axis or coincident coordinates.
3. **WinForms Dock Order with Right Panel:** Added `_viewport` (`DockStyle.Fill`) before `_navPanel` (`DockStyle.Right`) and `_topBar` (`DockStyle.Top`) so the 3D viewport occupies only the remaining client area cleanly without overlapping the side panel.
4. **Verification:** `dotnet build --no-restore StarChart3D.sln` succeeded with 0 warnings and 0 errors.

---

### Commit 4 — Click Local Star (or 3D Star) to Animate & Update Local Star List

**Timestamp:** 2026-12-11  
**Branch:** `feature3-3d_movement`

#### Prompt 14 — Click Local Star to Animate Flight and Refresh Navigation List
> Wire single-click selection on the Local Stars `ListView` (and direct click-to-pick in the 3D viewport) so clicking a star smoothly animates the 3D camera along a dashed trajectory reticle to the destination star and updates the local stars list upon arrival, plus add a `Return to Sol` button.

#### Generated Code (`StarViewportPanel.cs` click-picking & `MainForm.cs` event wiring)
```csharp
// StarViewportPanel.cs
public void FlyToStar(Star destination)
{
    ArgumentNullException.ThrowIfNull(destination);
    float jumpDistance = Vector3.Distance(Camera.Target, destination.PositionLightYears);
    float duration = Math.Clamp(1.2f + jumpDistance * 0.035f, 1.3f, 3.6f);
    _animator.StartFlightToStar(destination, Camera, arrivalDistanceLightYears: 8.5f, durationSeconds: duration);
    EnsureFrameTimerRunning();
    Invalidate();
}

private Star? PickStarAt(Point location)
{
    const float maxPickRadiusSq = 14f * 14f;
    Star? best = null;
    float bestScore = float.MaxValue;

    foreach (ProjectedStar item in _projectedBuffer)
    {
        float dx = item.Screen.X - location.X;
        float dy = item.Screen.Y - location.Y;
        float distSq = dx * dx + dy * dy;
        if (distSq <= maxPickRadiusSq)
        {
            float score = distSq + item.Depth * 0.01f;
            if (score < bestScore) { bestScore = score; best = item.Star; }
        }
    }
    return best;
}
```

#### Engineering Critique & Decisions
1. **Distinguishing Orbit Drag from Click-to-Select:** Both camera scanning and star picking use the left mouse button. Recording `_mouseDownPosition` and requiring `|dx| <= 4 && |dy| <= 4` on `MouseUp` ensures dragging to orbit the sky never accidentally triggers an unintended interstellar jump.
2. **Dynamic Flight Duration Scaling:** Using a fixed 2-second animation feels slow when hopping 1.3 ly from Toliman to Proxima Centauri and rushed when flying 100 ly. Scaling `duration` via `Math.Clamp(1.2f + jumpDistance * 0.035f, 1.3f, 3.6f)` keeps both short hops and long jumps smooth.
3. **Single-Click Navigation & Immediate Focus Return:** Using `MouseClick` with `HitTest(e.Location)` launches travel on a single click (in addition to `ItemActivate` for keyboard Enter), and refocusing `_viewport` keeps WASD/arrow camera controls active during flight.
4. **Verification:** `dotnet build --no-restore` succeeded with 0 warnings/errors, and `--verify-data` confirmed local star distances, bearings, and path angles around Sol.

---

### Code Review & Critique Q&A (Feature 3)

**Timestamp:** 2026-12-12  
**Branch:** `feature3-3d_movement`

#### Review Question 9 — *Now that `SpaceDustField` keeps `_frameTimer` repainting at 60 FPS, why are `DrawSpectralLegend`, `DrawControlsLegend`, `DrawHudOverlay`, and `DrawStarLabels` creating `new Font(...)`, `new Brush(...)`, and `new Pen(...)` inside `OnPaint` on every frame instead of caching them?*
- **Critique & Fix Applied:** That was a real GDI+ allocation inefficiency in the initial 60 FPS loop: allocating native Windows font/brush/pen handles inside `OnPaint` creates ~60 allocations per second per resource and increases GC pressure. Refactored `StarViewportPanel` to cache reusable `Font`, `SolidBrush`, and `Pen` fields once at construction and dispose all of them deterministically in `Dispose(bool disposing)`.

#### Review Question 10 — *In `SpaceDustField.WrapAxis`, what happens if the camera jumps a huge distance in one frame (like resetting from 1,000 ly away)—would a `while` loop spin many times instead of wrapping in $O(1)$ time with modulo math, and why is `Vector3 eye = camera.EyePosition;` still sitting unused in `Render`?*
- **Critique & Fix Applied:** Good catch on both counts. A `while (value > HalfExtent)` loop takes $O(\Delta / \text{BoxSize})$ iterations on large single-frame camera teleports (e.g., `ResetCamera()` from 1,000 ly away). Replaced `WrapAxis` with $O(1)$ modulo wrapping `value - BoxSize * MathF.Floor((value + HalfExtent) / BoxSize)` and removed the unused `eye` local variable (and `_ = eye;` suppression) from `SpaceDustField.Render`.

#### Review Question 11 — *Why does `NavigationMath.GetNearestRoutes` sort using `float` `Vector3.DistanceSquared` while `CalculateRoute` computes distance, bearing, and path using `double`? Could `float` precision ever affect closely spaced binary stars like `Gl 65A` and `Gl 65B`?*
- **Critique & Fix Applied:** Mixing `float` sorting (`Vector3.DistanceSquared`) with `double` distance calculation creates a subtle precision mismatch for binary pairs or distant clusters whose squared distances differ only beyond ~7 significant digits. Updated `NavigationMath.GetNearestRoutes` to sort directly using `double` squared Euclidean displacement (`dx * dx + dy * dy + dz * dz` in parsecs) so the ordering precision matches `CalculateRoute`.

#### Review Question 12 — *Why does `StartFlightToStar` set `_interpolateAngles = false` instead of rotating the camera toward the destination star, and what happens to `float.Lerp(_startYaw, _endYaw, eased)` if yaw angles cross $0 / 2\pi$?*
- **Explanation:** Setting `_interpolateAngles = false` during star-to-star jumps preserves free-look: the user can drag with the mouse or use arrow keys to scan the passing starfield and dust streaks while flying, without the animator fighting their camera angle. In `StartIntroApproach`, `_startYaw` (`-0.35` rad) and `_endYaw` (`+0.6` rad) are fixed constants that do not wrap across $2\pi$; however, if arbitrary user yaw angles were ever interpolated in future extensions, shortest-arc angular wrapping (`delta = ((end - start + PI) % 2PI) - PI`) would be required to prevent spinning the long way around.

#### Review Question 13 — *What happens if I fly to an unnamed star like `Gl 65A` and then turn on `Proper Names Only`, and how does `PickStarAt` avoid accidentally triggering a jump when I'm just dragging the mouse to rotate?*
- **Explanation:**
  - **Filter Interaction:** `_currentStar` remains `Gl 65A` (so the cyan reticle still marks your orbital position and the Local Stars list updates to show the 8 nearest proper-named neighbours around `Gl 65A`), while `StarCollection.GetStars(true)` hides the unnamed star dots from 3D projection and `PickStarAt` until you turn the filter off or fly to a proper-named star.
  - **Drag vs. Click Guard:** `OnMouseDown` records `_mouseDownPosition`, and `OnMouseUp` only invokes `PickStarAt` and `FlyToStar` if the left mouse button moved `<= 4` pixels in both X and Y (`Math.Abs(e.X - _mouseDownPosition.X) <= 4 && Math.Abs(e.Y - _mouseDownPosition.Y) <= 4`). Any camera orbit drag skips picking completely.

---

## Feature 4 — Additional Facilities (`feature4-additional-facilities`)

### Commit 1 — Elite-Style 6-DOF Spaceship Flight & 3D Starfighter Model

**Timestamp:** 2026-12-12  
**Branch:** `feature4-additional-facilities`

#### Prompt 15 — Build 3D Spaceship Model and 6-DOF Quaternion Free-Flight Mode
> Implement an Elite-inspired 3D spaceship flight extension: update `Camera3D.cs` to support custom 6-DOF chase-camera poses, create `SpaceshipFlightController.cs` (quaternion pitch/yaw/roll physics, throttle, boost) and `SpaceshipModel3D.cs` (3D starfighter mesh with back-face culling, painter's sorting, directional shading, and thruster plumes), and add a Flight Mode toggle + Flight HUD in `StarViewportPanel.cs` and `MainForm.cs`.

#### Generated Code (`SpaceshipFlightController.cs` & `SpaceshipModel3D.cs` excerpts)
```csharp
// SpaceshipFlightController.cs (quaternion 6-DOF attitude & chase camera)
if (pitchInput != 0f || yawInput != 0f || rollInput != 0f)
{
    Quaternion deltaRot =
        Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yawInput * TurnRateRadPerSec * deltaSeconds) *
        Quaternion.CreateFromAxisAngle(-Vector3.UnitY, pitchInput * TurnRateRadPerSec * deltaSeconds) *
        Quaternion.CreateFromAxisAngle(Vector3.UnitX, rollInput * RollRateRadPerSec * deltaSeconds);

    Orientation = Quaternion.Normalize(Orientation * deltaRot);
}

IsBoosting = pressedKeys.Contains(Keys.Space);
float targetSpeed = Throttle * MaxCruiseSpeedLyPerSec * (IsBoosting ? BoostMultiplier : 1f);
CurrentSpeed = float.Lerp(CurrentSpeed, targetSpeed, Math.Clamp(deltaSeconds * 6f, 0f, 1f));
Velocity = Forward * CurrentSpeed;
Position += Velocity * deltaSeconds;
```

```csharp
// SpaceshipModel3D.cs (back-face culling + flat shading + painter sort)
Vector3 normal = Vector3.Cross(vb - va, vc - va);
if (normal.LengthSquared() < 1e-8f) continue;
normal = Vector3.Normalize(normal);

Vector3 center = (va + vb + vc) / 3f;
if (Vector3.Dot(normal, eye - center) <= 0f) continue; // Back-face culling
```

#### Engineering Critique & Decisions
1. **Why Quaternions Instead of Euler Angles (`Yaw`/`Pitch`/`Roll`):** Orbit mode (`Camera3D`) clamps pitch to `±85°`, which is fine for orbiting a chart but ruins spaceflight loops and barrel rolls. Using `Quaternion` multiplication in the ship's local frame eliminates gimbal lock at the celestial poles and keeps `Quaternion.Normalize` drift-free.
2. **Seamless Orbit ↔ Flight Camera Handoff:** `SpaceshipFlightController.Engage` constructs the initial ship rotation matrix directly from the active `Camera3D` basis vectors (`Forward`, `-Right`, `Up`), preventing any jarring camera snap when pressing `F`.
3. **WinForms `Space` Key Guard:** In `ProcessCmdKey`, `Keys.Space` is intercepted when `FlightMode` is active so pressing Spacebar engages thruster boost even if a toolbar button briefly held focus.
4. **Verification:** `dotnet build --no-restore StarChart3D.sln` succeeded with 0 warnings and 0 errors.

---

### Commit 2 — A* Multi-Hop Jump Route Planner & Autopilot (`RoutePlanner.cs`)

**Timestamp:** 2026-12-12  
**Branch:** `feature4-additional-facilities`

#### Prompt 16 — Implement A* Star-Hopping Route Planner & Multi-Hop Auto-Pilot
> Create `RoutePlanner.cs` using A* search accelerated by a 3D spatial hash grid to find optimal multi-hop star routes within a configurable maximum jump range (light-years), render numbered 3D route legs in `StarViewportPanel.cs`, and add star search autocomplete + Auto-Pilot in `MainForm.cs`.

#### Generated Code (`RoutePlanner.cs` excerpt)
```csharp
public static class RoutePlanner
{
    private const double HopTiebreakerCostLightYears = 0.05;

    public static PlannedRouteResult? FindRoute(
        IEnumerable<Star> stars, Star origin, Star destination, double maxJumpRangeLightYears)
    {
        // Spatial hash grid with cell size = maxJumpRangeLightYears so neighbor lookup checks only 27 cells.
        double cellSize = maxJumpRangeLightYears;
        var grid = new Dictionary<(int Cx, int Cy, int Cz), List<int>>(n);
        // ... A* PriorityQueue<int, double> with admissible Euclidean heuristic Distance(coords[next], coords[goalIdx])
    }
}
```

#### Engineering Critique & Decisions
1. **$O(N^2)$ Brute-Force Search Avoided via 3D Spatial Hash Grid:** Scanning all 10,306 stars for neighbors on every A* node expansion would perform tens of millions of distance checks for long cross-chart routes. Partitioning stars into cubic cells of edge `maxJumpRangeLightYears` guarantees every reachable neighbor lies within the 27 (`3×3×3`) adjacent cells, cutting pathfinding time to a few milliseconds.
2. **Admissible Heuristic Guarantee:** Using Euclidean straight-line distance `h(v) = Distance(v, goal)` while `g(v)` accumulates actual leg lengths plus a small `0.05` ly per-hop tiebreaker ensures optimality and prefers fewer jumps when routes tie in distance.
3. **Keyboard Input Conflict Guard:** Typing `W/A/S/D` or numbers into `_searchTextBox` or `_jumpRangeInput` would trigger camera panning if `MainForm.OnKeyDown` intercepted all keys unconditionally. Checking `IsEditingInputControl()` keeps text search and numeric input clean while `Enter` triggers route planning.
4. **Verification:** `dotnet build --no-restore` succeeded with 0 warnings/errors and `--verify-data` confirmed `RoutePlanner.FindRoute` computes multi-hop paths from Sol to Sirius.

---

### Commit 3 — 3D Equatorial Sector Grid & Stellar Telemetry Inspector (`SectorGridRenderer.cs`, `StarTelemetry.cs`)

**Timestamp:** 2026-12-12  
**Branch:** `feature4-additional-facilities`

#### Prompt 17 — Add 3D Galactic Sector Grid and Astrophysical Telemetry Card
> Create `SectorGridRenderer.cs` to render concentric light-year distance rings (`10, 25, 50, 100 ly`) and cardinal RA axes (`0h, 6h, 12h, 18h`) in the `z = 0` equatorial plane (toggled via `G` or toolbar checkbox), and create `StarTelemetry.cs` to compute estimated luminosity ($L/L_\odot$), surface temperature (Ballesteros' formula), and catalogue cross-references for the current star panel.

#### Generated Code (`SectorGridRenderer.cs` & `StarTelemetry.cs` excerpts)
```csharp
// StarTelemetry.cs
public static double EstimateLuminositySolar(double absoluteMagnitude) =>
    Math.Pow(10.0, 0.4 * (4.83 - absoluteMagnitude));

public static double? EstimateTemperatureKelvin(double? colorIndex)
{
    if (!colorIndex.HasValue || double.IsNaN(colorIndex.Value)) return null;
    double bv = Math.Clamp(colorIndex.Value, -0.4, 2.5);
    return 4600.0 * (1.0 / (0.92 * bv + 1.7) + 1.0 / (0.92 * bv + 0.62));
}
```

#### Engineering Critique & Decisions
1. **Segmented Axis Lines vs. Single Endpoint Clipping:** Drawing an entire `(-100,0,0) -> (100,0,0)` axis with one `TryProject` call per endpoint drops the entire line whenever one endpoint lies behind the camera (`camZ <= 0.1f`). Subdividing the axis into 16 segments (`DrawAxisSegment`) keeps visible portions drawn smoothly when the camera orbits close to the origin.
2. **Clamping B-V Input Before Ballesteros Division:** Clamping `ci` to `[-0.4, 2.5]` guards against noisy negative/extreme values causing division near zero in `0.92 * bv + 0.62`.
3. **Deterministic Resource Cleanup:** Cached GDI+ pens/fonts/brushes in `SectorGridRenderer` are released via `DisposeResources()` from `StarViewportPanel.Dispose`.
4. **Verification:** `dotnet build --no-restore StarChart3D.sln` succeeded with 0 warnings and 0 errors.

---

### Commit 4 — Automated Verification Suite (`StarChart3D.Tests`) & Final Documentation

**Timestamp:** 2026-12-12  
**Branch:** `feature4-additional-facilities`

#### Prompt 18 — Add Automated Verification Suite and Update `README.md` Class Documentation
> Create a zero-dependency `StarChart3D.Tests` project inside `StarChart3D.sln` to verify all core behaviours across Features 1–4 (CSV loading, sentinel filtering, catalogue naming, spectral prefixes, camera clamping, navigation math, $O(1)$ dust wrapping, A* multi-hop routing, 6-DOF flight, and stellar telemetry) and update `README.md` with the final class architecture.

#### Engineering Critique & Build Issue Caught
1. **Build Failure (`MSB5021`) Without `<UseWindowsForms>true</UseWindowsForms>`:** The initial `StarChart3D.Tests.csproj` failed during multi-node MSBuild compilation (`warning MSB5021`) because the test suite references `System.Windows.Forms.Keys` (used by `SpaceshipFlightController.Update`) without enabling Windows Forms in the test `.csproj`. Adding `<UseWindowsForms>true</UseWindowsForms>` and building cleanly resolved this.
2. **Test Verification Output (`dotnet run --no-build --no-restore --project StarChart3D.Tests`):**
   - `Build succeeded. 0 Warning(s), 0 Error(s)`
   - `Summary: 32 passed, 0 failed.` (covering `hyg_stars.csv` 10,306 stars, `starchart.csv` 493 valid + 6 sentinel skips, `Tau Cet`, `61 Cyg B`, `sdM4`/`DA2` spectral mapping, `Camera3D` pole clamping, `Sol -> Proxima Centauri` bearing/path, `Sol -> Vega` multi-hop A* routing at 10 ly limit, `SpaceshipFlightController` quaternion flight, and `StarTelemetry` solar luminosity/temperature).

---

### Commit 5 — Rendering Pipeline Optimization (`StarRenderCache.cs` & Two-Tier GDI+ Rasterization)

**Timestamp:** 2026-12-12  
**Branch:** `feature4-additional-facilities`

#### Prompt 19 — Research and Apply Performance Optimizations to Minimize 3D Lag
> Profile and eliminate CPU/GDI+ rendering bottlenecks in the 60 FPS star chart viewport so exploring 10,306 stars stays smooth with minimal frame lag.

#### Bottlenecks Identified & Fixes Applied
1. **Eliminated 600,000+ Per-Second Spectral String Parses (`StarRenderCache.cs`):** Previously, `BuildProjectedStars()` called `SpectralColorMapper.GetBaseColor(star)` (trimming and parsing `SpectralClass` strings) and `StarCollection.GetStars()` (LINQ iterator) for every star on every frame. `StarRenderCache` precomputes `PositionLy`, `BaseColor`, `IntrinsicRadius`, `AbsMagAlphaBias`, and `LabelBasePriority` into contiguous `Entry[]` arrays once per dataset load.
2. **Two-Tier Rasterization & Selective Depth Sorting:** Previously, `OnPaint` sorted all ~10,000 projected stars and drew every 1 px star as an anti-aliased `FillEllipse`. Splitting into `_dimStarsBuffer` (`radius <= 1.55` px, drawn unsorted as fast `FillRectangle` pixels under `SmoothingMode.None` + `CompositingQuality.HighSpeed`) and `_brightStarsBuffer` (sorted far-to-near and drawn with `SmoothingMode.AntiAlias` + halos) eliminates ~90% of ellipse anti-aliasing and sorting overhead.
3. **Zero-LINQ Label Selection & Cached `MeasureString` Sizes:** Replaced per-frame LINQ sorting over 10,306 stars with pre-filtered `_labelCandidateBuffer` and cached `(Normal, Bold)` `SizeF` measurements in `_labelSizeCache` per star ID, eliminating repeated GDI+ `MeasureString` layout calls.
4. **Live FPS Telemetry:** Added smoothed frame-rate (`FPS`) readout to the HUD overlay.
5. **Verification:** `dotnet build --no-restore -m:1 StarChart3D.sln` succeeded (**0 warnings, 0 errors**) and `StarChart3D.Tests` passed **32 / 32**.

---

### Commit 6 — Upgraded 3D Starfighter Mesh, Animations, and VFX (`SpaceshipModel3D.cs`, `SpaceshipFlightController.cs`)

**Timestamp:** 2026-12-12  
**Branch:** `feature4-additional-facilities`

#### Prompt 20 — Upgrade 3D Spaceship Mesh with Animations, Wingtip Strobes, and Exhaust VFX
> Upgrade `SpaceshipModel3D.cs` to a 19-vertex / 34-face starfighter with tinted cockpit canopy, angled dorsal tail fins, pulsing port/starboard wingtip strobes, flickering multi-core plasma afterburners, and a fixed-size 3D exhaust trail particle buffer; add chase-camera bank lag and boost FOV stretch in `SpaceshipFlightController.cs`.

#### Engineering Critique & Decisions
1. **Fixed-Size Ring Buffer vs. `List<Particle>` Churn:** Using a preallocated `TrailParticle[64]` ring buffer (`_trailHead = (_trailHead + 1) % MaxTrailParticles`) eliminates heap allocations and `RemoveAt` shifts during high-speed afterburner flight.
2. **Cached GDI+ Pens/Brushes in `SpaceshipModel3D`:** Moved polygon fill brushes, edge pens, and thruster plume pens out of `Render` into cached fields disposed via `DisposeResources()`.
3. **Dynamic FOV & Chase Lag Feedback:** Smoothly widening `Camera.FieldOfViewDegrees` from `60°` to `69°` and banking the chase-camera up vector during turns provides clear visual speed/turning feedback without jarring jumps.
4. **Verification:** `dotnet build --no-restore -m:1 StarChart3D.sln` succeeded (**0 warnings, 0 errors**) and `StarChart3D.Tests` passed **32 / 32**.

---

### Commit 7 — True Auto-Pilot Camera Takeover & Spaceship Route-Contact Guidance

**Timestamp:** 2026-12-12  
**Branch:** `feature4-additional-facilities`

#### Prompt 21 — Implement Corridor-Aligned Auto-Pilot Camera and Proximity Route-Contact Follow
> Update `StarFlightAnimator.cs` so Auto-Pilot takes over camera yaw, pitch, distance, and FOV smoothly along the shortest angular arc looking down each jump corridor; add `RoutePlanner.TryFindContactWaypoint` and `SpaceshipFlightController.SteerToward` so flying the 3D spaceship within 2.5 ly of any planned route leg automatically locks on and follows the remaining waypoints.

#### Engineering Critique & Decisions
1. **Shortest-Arc Yaw Unwrapping (`WrapAngleRadians`):** Simply calling `float.Lerp(startYaw, targetYaw, eased)` causes the camera to spin >180° the wrong direction across `±π`. Normalizing the delta into `[-π, π]` guarantees the autopilot camera always slews via the shortest angular path.
2. **Segment Contact vs. Waypoint-Only Proximity:** Checking point-to-segment distance across every leg `[W_i, W_{i+1}]` (clamping projection `t` to `[0, 1]`) allows the spaceship to intercept and join a route anywhere along a jump corridor—not just right at a star node—while `t > 0.92f` avoids turning backward toward a waypoint already passed.
3. **Manual Override Cooldown:** Pressing any steering/stop key immediately breaks route lock and starts a 2.5-second re-capture cooldown so the ship is never immediately re-trapped by the corridor while turning away.
4. **Build Warning Caught (`CS8602`):** Wiring `_viewport.RouteGuidanceStatusChanged` before `_routeStatusLabel` was initialized triggered a `CS8602` possibly-null warning in Commit 7, resolved in Commit 8 by reordering event wiring after UI control creation.

---

### Commit 8 — Dark Aerospace UI Overhaul & Expanded Verification Tests

**Timestamp:** 2026-12-12  
**Branch:** `feature4-additional-facilities`

#### Prompt 22 — Polish Dark Aerospace UI, Fix `CS8602`, and Expand Automated Tests
> Upgrade `MainForm.cs` with a cohesive dark aerospace theme (bordered cards, custom owner-drawn dark `ListView` column headers and alternating rows, and refined command bar), fix the `CS8602` warning from Commit 7, and expand `StarChart3D.Tests` to cover `StarRenderCache`, `RoutePlanner.TryFindContactWaypoint`, and `StarFlightAnimator.WrapAngleRadians`.

#### Engineering Critique & Decisions
1. **Replacing WinForms Default White `ListView` Header:** Standard WinForms `ListView` ignores `BackColor` on column headers and renders a bright white OS header bar. Enabling `OwnerDraw = true` (`DrawColumnHeader`, `DrawItem`, `DrawSubItem`) delivers a consistent dark `#121A2A` aerospace aesthetic with spectral-coloured star names.
2. **Resolving Commit 7's `CS8602` Warning:** Moved `_viewport.FlightArrived`, `FlightModeChanged`, and `RouteGuidanceStatusChanged` subscriptions after `_routeStatusLabel` and `_flightModeCheckBox` instantiation so the compiler verifies all referenced UI fields are non-null.
3. **Verification:** `dotnet build --no-restore -m:1 StarChart3D.sln` succeeded with **0 warnings, 0 errors**, and `StarChart3D.Tests` passed **37 / 37** assertions.

---

### Commit 9 — Elite 3D Scanner Radar, Proximity Lock, Compass Arrow & HUD Polish (`ScannerRadarRenderer.cs`)

**Timestamp:** 2026-12-12  
**Branch:** `feature4-additional-facilities`

#### Prompt 23 — Add Elite 3D Scanner Radar, Free-Flight Proximity Detection, Wheel Throttle, Direct Go-To, and HUD Toggle
> Add `ScannerRadarRenderer.cs` for an Elite-style bottom-center 3D elliptical scanner radar with vertical star stalks, add throttled free-flight proximity detection (within 2.2 ly) to update the active system and local stars list while flying freely, render an off-screen directional compass arrow toward active targets, bind mouse wheel to throttle in Flight Mode, add a `Go To` button next to `Plan`, and add `H` / `HUD (H)` to toggle overlays cleanly.

#### Engineering Critique & Decisions
1. **Throttled Proximity Scanning (5 Hz vs. 60 Hz):** Scanning all 10,306 stars for nearest proximity every 16 ms during manual flight is unnecessary because stars are multiple light-years apart. Throttling `UpdateFreeFlightProximity` to 0.20 s intervals keeps CPU overhead near zero while still updating `ACTIVE STAR SYSTEM` and `LOCAL STARS` immediately upon flying close to a star.
2. **Off-Screen Compass Projection Behind Camera:** When a target star lies behind the camera (`camZ <= 0.1`), perspective division `camX / camZ` inverts signs and flips the screen direction. Computing the border arrow direction directly from `(camX, -camY)` in camera view space guarantees the edge arrow always points the shortest turn toward the target star.
3. **Verification:** `dotnet build --no-restore -m:1 StarChart3D.sln` succeeded (**0 warnings, 0 errors**) and `StarChart3D.Tests` passed **39 / 39** checks.

---

### Commit 10 — Input Lockouts During Autopilot / Route Lock & Route Direction Reversal

**Timestamp:** 2026-12-12  
**Branch:** `feature4-additional-facilities`

#### Prompt 24 — Block Camera Rotation During Autopilot, Block Ship Controls Under Route Lock, and Add Route Reversal
> Block mouse and keyboard camera rotation while autopilot/flight animation is running, block manual spaceship steering/throttle/boost when route-guidance lock is active (until arrival or Clear/`F`/`R`), and add `RoutePlanner.Reverse` with a `Reverse` button to flip any planned route's direction.

#### Engineering Critique & Decisions
1. **Preventing Camera Fighting During True Auto-Pilot:** Previously, dragging with the left mouse button or pressing arrow keys during `StarFlightAnimator` transit mutated `Camera.Yaw`/`Pitch` while `StarFlightAnimator` wasn't locking rotation, or allowed star clicks to interrupt mid-jump. Guarding `_isRotating`, `wasClick`, and arrow-key rotation checks with `!_animator.IsAnimating` keeps autopilot camera slewing smooth and uninterrupted.
2. **Enforcing Strict Route-Guidance Lock:** Previously, pressing `WASD` broke out of route guidance. Removing manual override inside `UpdateFlightWithRouteGuidance` and gating `OnMouseWheel` throttle behind `!_routeGuidanceLocked` enforces full ship control lockout while locked onto a route corridor, while still allowing deliberate abort via `Clear`, `F`, or `R`.
3. **Origin-Aware Reversed Autopilot:** When reversing a route (`Vega -> Sol`) while still at `Sol`, `StartRouteAutopilot` checks whether the current position matches `Waypoints[0]` so autopilot either flies `Waypoints[1..]` if already at the start or `Waypoints[0..]` if currently at the opposite end.
4. **Verification:** `dotnet build --no-restore -m:1 StarChart3D.sln` succeeded (**0 warnings, 0 errors**) and `StarChart3D.Tests` passed **42 / 42** assertions.

---

### Commit 11 — Sidebar Card Sizing Balance, Enriched Telemetry & Documentation Sync

**Timestamp:** 2026-12-12  
**Branch:** `feature4-additional-facilities`

#### Prompt 25 — Balance Active Star System vs. Local Stars Panel Sizing and Sync Documentation
> Fix the sidebar layout where the Active Star System telemetry card (`94 px`) clipped wrapped details while the Local Stars list (`DockStyle.Fill`) occupied excessive vertical space for only 8 rows, enrich `StarTelemetry.FormatSummary` with visual/absolute magnitudes and light-year XYZ coordinates, display the planned waypoint chain cleanly, and synchronize `README.md`, `index.md`, and XML doc comments.

#### Engineering Critique & Decisions
1. **Snug Sizing for Fixed-Count List vs. Variable Text Card:** Because `LOCAL STARS` strictly renders the 8 nearest neighbours, using `DockStyle.Fill` on `_localStarsListView` wasted ~200 px of vertical space below the 8th row while starving `_telemetryCard`. Assigning `_telemetryCard` `Height = 148`, `_localStarsListView` `DockStyle.Top` (`Height = 186`), and `_routePlannerCard` `DockStyle.Fill` with an anchored `_routeStatusLabel` eliminates telemetry clipping, keeps the 8-row list compact without scrollbars, and shows full multi-hop waypoint chains cleanly.
2. **Documentation Integrity Across Deliverables:** Synchronized class lists, control mappings, and verification counts (`42` assertions) in `README.md` and `index.md` without altering assignment marking placeholders.
3. **Verification:** `dotnet build --no-restore -m:1 StarChart3D.sln` succeeded (**0 warnings, 0 errors**) and `StarChart3D.Tests` passed **42 / 42** checks.
