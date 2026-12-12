using System.Numerics;

namespace StarChart3D;

/// <summary>
/// Renders a 3D heliocentric equatorial sector grid with concentric light-year distance rings
/// and cardinal Right Ascension axes in the z = 0 plane.
/// </summary>
public sealed class SectorGridRenderer
{
    private static readonly float[] RingRadiiLightYears = [10f, 25f, 50f, 100f];
    private const int RingSegments = 64;

    private readonly Pen _ringPen = new(Color.FromArgb(46, 85, 145, 210), 1f);
    private readonly Pen _axisPen = new(Color.FromArgb(60, 110, 175, 240), 1f);
    private readonly SolidBrush _labelBrush = new(Color.FromArgb(135, 130, 185, 235));
    private readonly Font _labelFont = new("Consolas", 8f, FontStyle.Regular);

    /// <summary>
    /// Renders concentric light-year rings and cardinal RA axes onto the 3D viewport.
    /// </summary>
    public void Render(Graphics g, Camera3D camera, int viewportWidth, int viewportHeight)
    {
        if (viewportWidth <= 0 || viewportHeight <= 0)
        {
            return;
        }

        // Draw concentric distance rings centered on Sol (0, 0, 0).
        foreach (float radius in RingRadiiLightYears)
        {
            PointF? prev = null;
            for (int i = 0; i <= RingSegments; i++)
            {
                float angle = (i / (float)RingSegments) * MathF.Tau;
                var worldPt = new Vector3(MathF.Cos(angle) * radius, MathF.Sin(angle) * radius, 0f);
                if (camera.TryProject(worldPt, viewportWidth, viewportHeight, out PointF screenPt, out _))
                {
                    if (prev.HasValue)
                    {
                        g.DrawLine(_ringPen, prev.Value, screenPt);
                    }
                    prev = screenPt;
                }
                else
                {
                    prev = null;
                }
            }

            if (camera.TryProject(new Vector3(radius, 0f, 0f), viewportWidth, viewportHeight, out PointF labelPt, out _))
            {
                g.DrawString($"{radius:F0} ly", _labelFont, _labelBrush, labelPt.X + 4f, labelPt.Y + 2f);
            }
        }

        // Draw cardinal Right Ascension axes (0h/+X, 6h/+Y, 12h/-X, 18h/-Y).
        DrawAxisSegment(g, camera, viewportWidth, viewportHeight, new Vector3(-100f, 0f, 0f), new Vector3(100f, 0f, 0f));
        DrawAxisSegment(g, camera, viewportWidth, viewportHeight, new Vector3(0f, -100f, 0f), new Vector3(0f, 100f, 0f));

        DrawAxisLabel(g, camera, viewportWidth, viewportHeight, new Vector3(104f, 0f, 0f), "RA 0h");
        DrawAxisLabel(g, camera, viewportWidth, viewportHeight, new Vector3(0f, 104f, 0f), "RA 6h");
        DrawAxisLabel(g, camera, viewportWidth, viewportHeight, new Vector3(-104f, 0f, 0f), "RA 12h");
        DrawAxisLabel(g, camera, viewportWidth, viewportHeight, new Vector3(0f, -104f, 0f), "RA 18h");
    }

    /// <summary>
    /// Releases cached GDI+ resources owned by this renderer.
    /// </summary>
    public void DisposeResources()
    {
        _ringPen.Dispose();
        _axisPen.Dispose();
        _labelBrush.Dispose();
        _labelFont.Dispose();
    }

    private void DrawAxisSegment(Graphics g, Camera3D camera, int w, int h, Vector3 a, Vector3 b)
    {
        const int steps = 16;
        PointF? prev = null;
        for (int i = 0; i <= steps; i++)
        {
            Vector3 p = Vector3.Lerp(a, b, i / (float)steps);
            if (camera.TryProject(p, w, h, out PointF screenPt, out _))
            {
                if (prev.HasValue)
                {
                    g.DrawLine(_axisPen, prev.Value, screenPt);
                }
                prev = screenPt;
            }
            else
            {
                prev = null;
            }
        }
    }

    private void DrawAxisLabel(Graphics g, Camera3D camera, int w, int h, Vector3 pos, string text)
    {
        if (camera.TryProject(pos, w, h, out PointF screenPt, out _))
        {
            g.DrawString(text, _labelFont, _labelBrush, screenPt.X + 3f, screenPt.Y - 6f);
        }
    }
}
