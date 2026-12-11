using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Numerics;

namespace StarChart3D;

/// <summary>
/// Double-buffered 3D viewport control that projects and renders stars from a <see cref="StarCollection"/>
/// using a <see cref="Camera3D"/> perspective camera.
/// </summary>
public sealed class StarViewportPanel : Panel
{
    private const int MaxLabelsPerFrame = 85;

    private StarCollection? _starCollection;
    private bool _properNamesOnly;
    private bool _showStarNames = true;
    private readonly List<ProjectedStar> _projectedBuffer = new(4096);
    private readonly List<RectangleF> _placedLabelBounds = new(MaxLabelsPerFrame);

    /// <summary>
    /// Initializes a new instance of the <see cref="StarViewportPanel"/> class.
    /// </summary>
    public StarViewportPanel()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.UserPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw,
            true);

        BackColor = Color.FromArgb(6, 8, 16);
    }

    /// <summary>
    /// Gets the active 3D camera used to project the star field.
    /// </summary>
    public Camera3D Camera { get; } = new();

    /// <summary>
    /// Gets or sets the star collection rendered by this viewport.
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public StarCollection? StarCollection
    {
        get => _starCollection;
        set
        {
            _starCollection = value;
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether stars without an explicit proper name are filtered out.
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ProperNamesOnly
    {
        get => _properNamesOnly;
        set
        {
            if (_properNamesOnly == value)
            {
                return;
            }
            _properNamesOnly = value;
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether star name labels are drawn in the 3D viewport.
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ShowStarNames
    {
        get => _showStarNames;
        set
        {
            if (_showStarNames == value)
            {
                return;
            }
            _showStarNames = value;
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);

        if (_starCollection is null || Width <= 0 || Height <= 0)
        {
            return;
        }

        DrawOriginCrosshair(g);
        BuildProjectedStars();

        // Draw far-to-near so closer bright stars render cleanly on top of distant background stars.
        _projectedBuffer.Sort((a, b) => b.Depth.CompareTo(a.Depth));

        using var coreBrush = new SolidBrush(Color.White);
        using var haloBrush = new SolidBrush(Color.FromArgb(70, 180, 210, 255));

        foreach (ProjectedStar item in _projectedBuffer)
        {
            float r = item.Radius;
            if (r >= 2.2f)
            {
                float haloRadius = r * 2.1f;
                haloBrush.Color = Color.FromArgb(Math.Min(75, item.Color.A / 3), item.Color.R, item.Color.G, item.Color.B);
                g.FillEllipse(
                    haloBrush,
                    item.Screen.X - haloRadius,
                    item.Screen.Y - haloRadius,
                    haloRadius * 2f,
                    haloRadius * 2f);
            }

            coreBrush.Color = item.Color;
            g.FillEllipse(
                coreBrush,
                item.Screen.X - r,
                item.Screen.Y - r,
                r * 2f,
                r * 2f);
        }

        if (_showStarNames)
        {
            DrawStarLabels(g);
        }

        DrawSpectralLegend(g);
        DrawHudOverlay(g, _projectedBuffer.Count);
    }

    private void BuildProjectedStars()
    {
        _projectedBuffer.Clear();
        if (_starCollection is null)
        {
            return;
        }

        Vector3 eye = Camera.EyePosition;
        Vector3 forward = Camera.Forward;
        Vector3 right = Vector3.Normalize(Vector3.Cross(forward, Vector3.UnitZ));
        Vector3 up = Vector3.Normalize(Vector3.Cross(right, forward));

        float fovRadians = Camera.FieldOfViewDegrees * (MathF.PI / 180f);
        float focalLength = (Height * 0.5f) / MathF.Tan(fovRadians * 0.5f);
        float halfW = Width * 0.5f;
        float halfH = Height * 0.5f;

        foreach (Star star in _starCollection.GetStars(_properNamesOnly))
        {
            Vector3 delta = star.PositionLightYears - eye;
            float camZ = Vector3.Dot(delta, forward);
            if (camZ <= 0.1f)
            {
                continue;
            }

            float camX = Vector3.Dot(delta, right);
            float camY = Vector3.Dot(delta, up);

            float sx = halfW + (camX / camZ) * focalLength;
            float sy = halfH - (camY / camZ) * focalLength;

            if (sx < -32f || sx > Width + 32f || sy < -32f || sy > Height + 32f)
            {
                continue;
            }

            float radius = ComputeStarRadius(star, camZ);
            Color color = ComputeSpectralDisplayColor(star, camZ);

            _projectedBuffer.Add(new ProjectedStar(star, new PointF(sx, sy), camZ, radius, color));
        }
    }

    private void DrawStarLabels(Graphics g)
    {
        _placedLabelBounds.Clear();

        // Prioritize Sol, proper-named stars, then nearest/brightest stars to prevent text clutter.
        List<ProjectedStar> labelCandidates = _projectedBuffer
            .Where(p => p.Screen.X >= 8f && p.Screen.X <= Width - 80f && p.Screen.Y >= 8f && p.Screen.Y <= Height - 40f)
            .OrderByDescending(p => p.Star.Id == 0 ? 10_000f : 0f)
            .ThenByDescending(p => p.Star.HasProperName ? 1_000f : 0f)
            .ThenBy(p => p.Depth + (float)p.Star.AbsoluteMagnitude * 2.5f)
            .Take(MaxLabelsPerFrame * 4)
            .ToList();

        using var labelFont = new Font("Segoe UI", 8.25f, FontStyle.Regular);
        using var solFont = new Font("Segoe UI", 8.75f, FontStyle.Bold);
        using var properBrush = new SolidBrush(Color.FromArgb(225, 225, 240, 255));
        using var catalogueBrush = new SolidBrush(Color.FromArgb(165, 165, 195, 225));
        using var solBrush = new SolidBrush(Color.FromArgb(255, 255, 230, 140));

        int drawn = 0;
        foreach (ProjectedStar item in labelCandidates)
        {
            if (drawn >= MaxLabelsPerFrame)
            {
                break;
            }

            Font font = item.Star.Id == 0 ? solFont : labelFont;
            string text = item.Star.DisplayName;
            SizeF size = g.MeasureString(text, font);

            float lx = item.Screen.X + item.Radius + 4f;
            float ly = item.Screen.Y - size.Height * 0.5f;
            var rect = new RectangleF(lx - 2f, ly - 1f, size.Width + 4f, size.Height + 2f);

            if (OverlapsExistingLabel(rect))
            {
                continue;
            }

            Brush brush = item.Star.Id == 0
                ? solBrush
                : (item.Star.HasProperName ? properBrush : catalogueBrush);

            g.DrawString(text, font, brush, lx, ly);
            _placedLabelBounds.Add(rect);
            drawn++;
        }
    }

    private bool OverlapsExistingLabel(RectangleF candidate)
    {
        foreach (RectangleF existing in _placedLabelBounds)
        {
            if (existing.IntersectsWith(candidate))
            {
                return true;
            }
        }
        return false;
    }

    private static float ComputeStarRadius(Star star, float camZ)
    {
        float intrinsic = Math.Clamp(3.2f - (float)star.AbsoluteMagnitude * 0.16f, 1.0f, 5.0f);
        float perspective = Math.Clamp(26f / MathF.Max(camZ, 3.5f), 0.5f, 1.9f);
        return Math.Clamp(intrinsic * perspective, 1.0f, 6.5f);
    }

    private static Color ComputeSpectralDisplayColor(Star star, float camZ)
    {
        Color baseColor = SpectralColorMapper.GetBaseColor(star);
        int alpha = (int)Math.Clamp(255f - camZ * 0.25f - (float)star.AbsoluteMagnitude * 5f, 125f, 255f);
        return Color.FromArgb(alpha, baseColor.R, baseColor.G, baseColor.B);
    }

    private void DrawSpectralLegend(Graphics g)
    {
        const float boxX = 12f;
        const float boxY = 12f;
        const float rowHeight = 18f;
        float boxWidth = 178f;
        float boxHeight = 26f + SpectralColorMapper.LegendEntries.Count * rowHeight;

        using var bgBrush = new SolidBrush(Color.FromArgb(150, 12, 16, 28));
        using var borderPen = new Pen(Color.FromArgb(90, 100, 130, 180));
        using var titleFont = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        using var itemFont = new Font("Segoe UI", 8.25f, FontStyle.Regular);
        using var textBrush = new SolidBrush(Color.FromArgb(220, 220, 235, 250));
        using var swatchBrush = new SolidBrush(Color.White);

        g.FillRectangle(bgBrush, boxX, boxY, boxWidth, boxHeight);
        g.DrawRectangle(borderPen, boxX, boxY, boxWidth, boxHeight);
        g.DrawString("Spectral Classes", titleFont, textBrush, boxX + 8f, boxY + 6f);

        float y = boxY + 25f;
        foreach ((_, string label, Color color) in SpectralColorMapper.LegendEntries)
        {
            swatchBrush.Color = color;
            g.FillEllipse(swatchBrush, boxX + 10f, y + 3f, 9f, 9f);
            g.DrawString(label, itemFont, textBrush, boxX + 25f, y);
            y += rowHeight;
        }
    }

    private void DrawOriginCrosshair(Graphics g)
    {
        if (!Camera.TryProject(Vector3.Zero, Width, Height, out PointF originScreen, out _))
        {
            return;
        }

        using var pen = new Pen(Color.FromArgb(80, 100, 180, 255), 1f);
        g.DrawLine(pen, originScreen.X - 10f, originScreen.Y, originScreen.X + 10f, originScreen.Y);
        g.DrawLine(pen, originScreen.X, originScreen.Y - 10f, originScreen.X, originScreen.Y + 10f);
    }

    private void DrawHudOverlay(Graphics g, int visibleCount)
    {
        using var font = new Font("Consolas", 9.5f);
        using var brush = new SolidBrush(Color.FromArgb(200, 170, 200, 240));
        string filterMode = _properNamesOnly ? "Proper Names Only" : "All Stars";
        int totalInMode = _properNamesOnly ? _starCollection?.ProperNamedCount ?? 0 : _starCollection?.Count ?? 0;
        string hud =
            $"Visible: {visibleCount:N0} / {totalInMode:N0} ({filterMode})   |   " +
            $"Cam Dist: {Camera.Distance:F1} ly   |   Target: ({Camera.Target.X:F1}, {Camera.Target.Y:F1}, {Camera.Target.Z:F1}) ly";
        g.DrawString(hud, font, brush, 14f, Height - 28f);
    }

    private readonly record struct ProjectedStar(
        Star Star,
        PointF Screen,
        float Depth,
        float Radius,
        Color Color);
}
