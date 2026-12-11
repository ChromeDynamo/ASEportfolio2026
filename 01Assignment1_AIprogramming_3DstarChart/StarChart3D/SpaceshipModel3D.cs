using System.Drawing.Drawing2D;
using System.Numerics;

namespace StarChart3D;

/// <summary>
/// Renders an Elite-inspired 3D wedge starfighter mesh in chase-camera view using
/// back-face culling, painter's-algorithm depth sorting, flat directional shading,
/// wireframe panel edges, and throttle-reactive thruster plumes.
/// </summary>
public sealed class SpaceshipModel3D
{
    private const float ShipScale = 0.24f;

    // Ship-local vertices: +X = nose forward, +Y = port/left wing, +Z = dorsal up.
    private static readonly Vector3[] LocalVertices =
    [
        new( 1.65f,  0.00f,  0.00f), // 0: Nose tip
        new( 0.40f,  0.00f,  0.34f), // 1: Cockpit apex
        new(-0.35f,  0.00f,  0.30f), // 2: Dorsal spine aft
        new(-0.95f,  0.00f,  0.18f), // 3: Rear dorsal deck
        new(-0.95f, -0.42f,  0.14f), // 4: Starboard rear upper
        new(-0.95f,  0.42f,  0.14f), // 5: Port rear upper
        new(-0.85f, -1.35f, -0.05f), // 6: Starboard wingtip
        new(-0.85f,  1.35f, -0.05f), // 7: Port wingtip
        new(-0.95f, -0.45f, -0.18f), // 8: Starboard rear ventral
        new(-0.95f,  0.45f, -0.18f), // 9: Port rear ventral
        new( 0.25f,  0.00f, -0.16f)  // 10: Forward ventral keel
    ];

    private static readonly (int A, int B, int C, Color BaseColor)[] Faces =
    [
        // Dorsal hull & cockpit
        (0, 1, 6, Color.FromArgb(95, 118, 152)),
        (0, 7, 1, Color.FromArgb(105, 128, 165)),
        (1, 4, 6, Color.FromArgb(78, 96, 128)),
        (1, 7, 5, Color.FromArgb(88, 108, 142)),
        (1, 2, 4, Color.FromArgb(120, 155, 200)), // Canopy starboard
        (1, 5, 2, Color.FromArgb(130, 165, 215)), // Canopy port
        (2, 3, 4, Color.FromArgb(72, 90, 122)),
        (2, 5, 3, Color.FromArgb(76, 94, 126)),
        // Ventral hull
        (0, 6, 10, Color.FromArgb(55, 68, 92)),
        (0, 10, 7, Color.FromArgb(58, 72, 98)),
        (10, 6, 8, Color.FromArgb(48, 60, 82)),
        (10, 9, 7, Color.FromArgb(50, 62, 85)),
        (10, 8, 9, Color.FromArgb(45, 55, 76)),
        // Rear engine bulkhead
        (3, 5, 9, Color.FromArgb(42, 50, 68)),
        (3, 9, 8, Color.FromArgb(42, 50, 68)),
        (3, 8, 4, Color.FromArgb(42, 50, 68)),
        (4, 8, 6, Color.FromArgb(52, 62, 82)),
        (5, 7, 9, Color.FromArgb(52, 62, 82))
    ];

    private readonly Vector3[] _worldVertices = new Vector3[LocalVertices.Length];
    private readonly List<ProjectedFace> _faceBuffer = new(Faces.Length);

    /// <summary>
    /// Renders the 3D spaceship mesh and engine plumes at <paramref name="ship"/>'s world pose.
    /// </summary>
    public void Render(
        Graphics g,
        SpaceshipFlightController ship,
        Camera3D camera,
        int viewportWidth,
        int viewportHeight)
    {
        if (!ship.IsActive || viewportWidth <= 0 || viewportHeight <= 0)
        {
            return;
        }

        Vector3 shipForward = ship.Forward;
        Vector3 shipUp = ship.Up;
        Vector3 shipLeft = -ship.Right;

        for (int i = 0; i < LocalVertices.Length; i++)
        {
            Vector3 lv = LocalVertices[i] * ShipScale;
            _worldVertices[i] = ship.Position + shipForward * lv.X + shipLeft * lv.Y + shipUp * lv.Z;
        }

        camera.GetBasis(out Vector3 eye, out Vector3 camForward, out Vector3 camRight, out Vector3 camUp);
        float fovRadians = camera.FieldOfViewDegrees * (MathF.PI / 180f);
        float focalLength = (viewportHeight * 0.5f) / MathF.Tan(fovRadians * 0.5f);
        float halfW = viewportWidth * 0.5f;
        float halfH = viewportHeight * 0.5f;
        Vector3 lightDir = Vector3.Normalize(new Vector3(0.4f, 0.3f, 0.85f));

        _faceBuffer.Clear();
        foreach ((int ia, int ib, int ic, Color baseColor) in Faces)
        {
            Vector3 va = _worldVertices[ia];
            Vector3 vb = _worldVertices[ib];
            Vector3 vc = _worldVertices[ic];

            Vector3 normal = Vector3.Cross(vb - va, vc - va);
            if (normal.LengthSquared() < 1e-8f)
            {
                continue;
            }
            normal = Vector3.Normalize(normal);

            Vector3 center = (va + vb + vc) / 3f;
            if (Vector3.Dot(normal, eye - center) <= 0f)
            {
                continue; // Back-face culling
            }

            if (!TryProjectVertex(va, eye, camForward, camRight, camUp, focalLength, halfW, halfH, out PointF pa, out float da) ||
                !TryProjectVertex(vb, eye, camForward, camRight, camUp, focalLength, halfW, halfH, out PointF pb, out float db) ||
                !TryProjectVertex(vc, eye, camForward, camRight, camUp, focalLength, halfW, halfH, out PointF pc, out float dc))
            {
                continue;
            }

            float shade = 0.55f + 0.45f * Math.Max(0f, Vector3.Dot(normal, lightDir));
            Color litColor = Color.FromArgb(
                245,
                Math.Clamp((int)(baseColor.R * shade), 0, 255),
                Math.Clamp((int)(baseColor.G * shade), 0, 255),
                Math.Clamp((int)(baseColor.B * shade), 0, 255));

            _faceBuffer.Add(new ProjectedFace(pa, pb, pc, (da + db + dc) / 3f, litColor));
        }

        _faceBuffer.Sort((a, b) => b.Depth.CompareTo(a.Depth));

        using var fillBrush = new SolidBrush(Color.White);
        using var edgePen = new Pen(Color.FromArgb(185, 130, 215, 255), 1.1f) { LineJoin = LineJoin.Round };

        foreach (ProjectedFace face in _faceBuffer)
        {
            PointF[] pts = [face.A, face.B, face.C];
            fillBrush.Color = face.Color;
            g.FillPolygon(fillBrush, pts);
            g.DrawPolygon(edgePen, pts);
        }

        RenderThrusters(g, ship, camera, viewportWidth, viewportHeight, shipForward, shipLeft, shipUp);
    }

    private static void RenderThrusters(
        Graphics g,
        SpaceshipFlightController ship,
        Camera3D camera,
        int viewportWidth,
        int viewportHeight,
        Vector3 shipForward,
        Vector3 shipLeft,
        Vector3 shipUp)
    {
        if (ship.Throttle <= 0.02f && !ship.IsBoosting)
        {
            return;
        }

        float flameLength = (0.35f + ship.Throttle * 0.9f + (ship.IsBoosting ? 0.85f : 0f)) * ShipScale;
        Color flameColor = ship.IsBoosting
            ? Color.FromArgb(220, 255, 190, 95)
            : Color.FromArgb(200, 95, 215, 255);

        Vector3[] engineOffsets =
        [
            new(-0.96f, -0.22f, -0.02f),
            new(-0.96f,  0.22f, -0.02f)
        ];

        using var glowBrush = new SolidBrush(Color.FromArgb(80, flameColor));
        using var corePen = new Pen(flameColor, ship.IsBoosting ? 3.2f : 2.2f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };

        foreach (Vector3 engine in engineOffsets)
        {
            Vector3 nozzle = ship.Position + shipForward * (engine.X * ShipScale) + shipLeft * (engine.Y * ShipScale) + shipUp * (engine.Z * ShipScale);
            Vector3 tip = nozzle - shipForward * flameLength;

            if (camera.TryProject(nozzle, viewportWidth, viewportHeight, out PointF p1, out _) &&
                camera.TryProject(tip, viewportWidth, viewportHeight, out PointF p2, out _))
            {
                g.FillEllipse(glowBrush, p1.X - 6f, p1.Y - 6f, 12f, 12f);
                g.DrawLine(corePen, p1, p2);
            }
        }
    }

    private static bool TryProjectVertex(
        Vector3 world,
        Vector3 eye,
        Vector3 forward,
        Vector3 right,
        Vector3 up,
        float focalLength,
        float halfW,
        float halfH,
        out PointF screen,
        out float depth)
    {
        Vector3 delta = world - eye;
        depth = Vector3.Dot(delta, forward);
        if (depth <= 0.05f)
        {
            screen = PointF.Empty;
            return false;
        }

        float camX = Vector3.Dot(delta, right);
        float camY = Vector3.Dot(delta, up);
        screen = new PointF(halfW + (camX / depth) * focalLength, halfH - (camY / depth) * focalLength);
        return true;
    }

    private readonly record struct ProjectedFace(
        PointF A,
        PointF B,
        PointF C,
        float Depth,
        Color Color);
}
