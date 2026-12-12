using System.Numerics;

namespace StarChart3D;

/// <summary>
/// Renders a classic Elite-inspired 3D elliptical scanner radar at the bottom-center of the viewport,
/// projecting nearby stars relative to the active camera/ship plane with vertical elevation stalks.
/// </summary>
public sealed class ScannerRadarRenderer
{
    private const float ScannerRangeLightYears = 30f;
    private const int MaxRadarBlips = 28;

    private readonly List<(StarRenderCache.Entry Entry, float DistSq)> _nearbyBuffer = new(64);
    private readonly SolidBrush _bgBrush = new(Color.FromArgb(145, 8, 14, 24));
    private readonly SolidBrush _blipBrush = new(Color.White);
    private readonly Pen _rimPen = new(Color.FromArgb(140, 80, 185, 235), 1.4f);
    private readonly Pen _gridPen = new(Color.FromArgb(55, 80, 165, 220), 1f);
    private readonly Pen _stalkPen = new(Color.FromArgb(145, 130, 210, 245), 1.1f);
    private readonly Pen _targetRingPen = new(Color.FromArgb(220, 255, 215, 95), 1.3f);
    private readonly Font _labelFont = new("Consolas", 7.5f, FontStyle.Bold);
    private readonly SolidBrush _labelBrush = new(Color.FromArgb(180, 130, 215, 245));

    /// <summary>
    /// Renders the 3D scanner dish centered near the bottom edge of the viewport.
    /// </summary>
    public void Render(
        Graphics g,
        Camera3D camera,
        StarRenderCache renderCache,
        bool properNamesOnly,
        Vector3 referenceOriginLy,
        Star? highlightedTarget,
        int viewportWidth,
        int viewportHeight)
    {
        if (viewportWidth < 420 || viewportHeight < 260)
        {
            return;
        }

        const float rx = 112f;
        const float ry = 38f;
        float cx = viewportWidth * 0.5f;
        float cy = viewportHeight - 82f;

        g.FillEllipse(_bgBrush, cx - rx, cy - ry, rx * 2f, ry * 2f);
        g.DrawEllipse(_rimPen, cx - rx, cy - ry, rx * 2f, ry * 2f);
        g.DrawEllipse(_gridPen, cx - rx * 0.5f, cy - ry * 0.5f, rx, ry);
        g.DrawLine(_gridPen, cx - rx, cy, cx + rx, cy);
        g.DrawLine(_gridPen, cx, cy - ry, cx, cy + ry);

        // Draw ship/camera forward FOV wedge on the radar plane
        g.DrawLine(_gridPen, cx, cy, cx - 34f, cy - ry * 0.9f);
        g.DrawLine(_gridPen, cx, cy, cx + 34f, cy - ry * 0.9f);

        CollectNearbyStars(renderCache.GetEntries(properNamesOnly), referenceOriginLy);
        camera.GetBasis(out _, out Vector3 forward, out Vector3 right, out Vector3 up);

        float maxRangeSq = ScannerRangeLightYears * ScannerRangeLightYears;

        for (int i = 0; i < _nearbyBuffer.Count; i++)
        {
            (StarRenderCache.Entry entry, float distSq) = _nearbyBuffer[i];
            if (distSq > maxRangeSq || distSq < 1e-4f)
            {
                continue;
            }

            Vector3 rel = entry.PositionLy - referenceOriginLy;
            float localX = Math.Clamp(Vector3.Dot(rel, right) / ScannerRangeLightYears, -1f, 1f);
            float localZ = Math.Clamp(Vector3.Dot(rel, forward) / ScannerRangeLightYears, -1f, 1f);
            float localY = Math.Clamp(Vector3.Dot(rel, up) / ScannerRangeLightYears, -1f, 1f);

            // Clamp radial distance inside ellipse boundary
            float radial = MathF.Sqrt(localX * localX + localZ * localZ);
            if (radial > 0.96f)
            {
                localX *= 0.96f / radial;
                localZ *= 0.96f / radial;
            }

            float baseX = cx + localX * (rx - 8f);
            float baseY = cy - localZ * (ry - 6f);
            float blipY = baseY - localY * 26f;

            _stalkPen.Color = Color.FromArgb(135, entry.BaseColor.R, entry.BaseColor.G, entry.BaseColor.B);
            g.DrawLine(_stalkPen, baseX, baseY, baseX, blipY);

            _blipBrush.Color = entry.BaseColor;
            g.FillRectangle(_blipBrush, baseX - 2f, blipY - 2f, 4f, 4f);

            if (highlightedTarget is not null && entry.Star.Id == highlightedTarget.Id)
            {
                g.DrawEllipse(_targetRingPen, baseX - 5f, blipY - 5f, 10f, 10f);
            }
        }

        // Center blip representing current ship / camera origin
        _blipBrush.Color = Color.White;
        g.FillEllipse(_blipBrush, cx - 2.5f, cy - 2.5f, 5f, 5f);
        g.DrawString($"SCANNER ({ScannerRangeLightYears:F0} ly)", _labelFont, _labelBrush, cx - 44f, cy + ry + 3f);
    }

    /// <summary>
    /// Releases cached GDI+ resources owned by this renderer.
    /// </summary>
    public void DisposeResources()
    {
        _bgBrush.Dispose();
        _blipBrush.Dispose();
        _rimPen.Dispose();
        _gridPen.Dispose();
        _stalkPen.Dispose();
        _targetRingPen.Dispose();
        _labelFont.Dispose();
        _labelBrush.Dispose();
    }

    private void CollectNearbyStars(ReadOnlySpan<StarRenderCache.Entry> entries, Vector3 origin)
    {
        _nearbyBuffer.Clear();
        float maxRangeSq = ScannerRangeLightYears * ScannerRangeLightYears;

        for (int i = 0; i < entries.Length; i++)
        {
            ref readonly StarRenderCache.Entry entry = ref entries[i];
            float distSq = Vector3.DistanceSquared(origin, entry.PositionLy);
            if (distSq <= maxRangeSq && distSq > 1e-4f)
            {
                _nearbyBuffer.Add((entry, distSq));
            }
        }

        if (_nearbyBuffer.Count > MaxRadarBlips)
        {
            _nearbyBuffer.Sort((a, b) => a.DistSq.CompareTo(b.DistSq));
            _nearbyBuffer.RemoveRange(MaxRadarBlips, _nearbyBuffer.Count - MaxRadarBlips);
        }
    }
}
