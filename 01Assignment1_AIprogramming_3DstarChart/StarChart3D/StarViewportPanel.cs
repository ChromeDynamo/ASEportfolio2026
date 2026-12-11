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
    private StarCollection? _starCollection;
    private readonly List<ProjectedStar> _projectedBuffer = new(4096);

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

        DrawHudOverlay(g, _projectedBuffer.Count);
    }

    private void BuildProjectedStars()
    {
        _projectedBuffer.Clear();
        if (_starCollection is null)
        {
            return;
        }

        // Precompute camera basis once per frame instead of normalizing per star.
        Vector3 eye = Camera.EyePosition;
        Vector3 forward = Camera.Forward;
        Vector3 right = Vector3.Normalize(Vector3.Cross(forward, Vector3.UnitZ));
        Vector3 up = Vector3.Normalize(Vector3.Cross(right, forward));

        float fovRadians = Camera.FieldOfViewDegrees * (MathF.PI / 180f);
        float focalLength = (Height * 0.5f) / MathF.Tan(fovRadians * 0.5f);
        float halfW = Width * 0.5f;
        float halfH = Height * 0.5f;

        foreach (Star star in _starCollection.Stars)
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
            Color color = ComputeDistanceBrightness(camZ, star.AbsoluteMagnitude);

            _projectedBuffer.Add(new ProjectedStar(star, new PointF(sx, sy), camZ, radius, color));
        }
    }

    private static float ComputeStarRadius(Star star, float camZ)
    {
        float intrinsic = Math.Clamp(3.2f - (float)star.AbsoluteMagnitude * 0.16f, 1.0f, 5.0f);
        float perspective = Math.Clamp(26f / MathF.Max(camZ, 3.5f), 0.5f, 1.9f);
        return Math.Clamp(intrinsic * perspective, 1.0f, 6.5f);
    }

    private static Color ComputeDistanceBrightness(float camZ, double absMag)
    {
        int alpha = (int)Math.Clamp(255f - camZ * 0.28f - (float)absMag * 6f, 110f, 255f);
        return Color.FromArgb(alpha, 235, 242, 255);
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
        string hud =
            $"Visible Stars: {visibleCount:N0} / {_starCollection?.Count ?? 0:N0}   |   " +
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
