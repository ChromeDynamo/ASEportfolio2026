using System.Drawing.Drawing2D;
using System.Numerics;

namespace StarChart3D;

/// <summary>
/// Renders a detailed Elite-inspired 3D starfighter mesh (swept delta wings, tinted cockpit canopy,
/// twin dorsal stabilizers, wingtip navigation strobes, animated plasma thruster cones, and
/// trailing 3D exhaust spark particles) using cached GDI+ resources.
/// </summary>
public sealed class SpaceshipModel3D
{
    private const float ShipScale = 0.25f;
    private const int MaxTrailParticles = 64;

    // Ship-local vertices: +X = nose forward, +Y = port/left wing, +Z = dorsal up.
    private static readonly Vector3[] LocalVertices =
    [
        new( 1.85f,  0.00f,  0.00f), // 0: Nose needle tip
        new( 1.05f, -0.26f,  0.10f), // 1: Starboard forward chine
        new( 1.05f,  0.26f,  0.10f), // 2: Port forward chine
        new( 0.55f,  0.00f,  0.38f), // 3: Canopy front apex
        new(-0.28f,  0.00f,  0.34f), // 4: Canopy aft ridge
        new(-0.95f,  0.00f,  0.22f), // 5: Dorsal engine spine aft
        new(-0.98f, -0.44f,  0.18f), // 6: Starboard nacelle top
        new(-0.98f,  0.44f,  0.18f), // 7: Port nacelle top
        new(-0.92f, -1.48f, -0.06f), // 8: Starboard swept wingtip
        new(-0.92f,  1.48f, -0.06f), // 9: Port swept wingtip
        new( 0.05f, -0.78f,  0.03f), // 10: Starboard mid-wing strake
        new( 0.05f,  0.78f,  0.03f), // 11: Port mid-wing strake
        new(-0.98f, -0.46f, -0.18f), // 12: Starboard nacelle bottom
        new(-0.98f,  0.46f, -0.18f), // 13: Port nacelle bottom
        new( 0.35f,  0.00f, -0.18f), // 14: Forward ventral keel
        new(-1.12f, -0.62f,  0.52f), // 15: Starboard tail fin tip
        new(-1.12f,  0.62f,  0.52f), // 16: Port tail fin tip
        new(-0.45f, -0.46f,  0.16f), // 17: Starboard tail fin root
        new(-0.45f,  0.46f,  0.16f)  // 18: Port tail fin root
    ];

    private static readonly (int A, int B, int C, Color BaseColor, bool IsCanopy)[] Faces =
    [
        // Forward nose & armored fuselage
        (0, 1, 3, Color.FromArgb(115, 138, 175), false),
        (0, 3, 2, Color.FromArgb(120, 144, 182), false),
        (0, 14, 1, Color.FromArgb(62, 76, 104), false),
        (0, 2, 14, Color.FromArgb(66, 80, 110), false),

        // Tinted cockpit canopy
        (3, 1, 4, Color.FromArgb(45, 170, 225), true),
        (3, 4, 2, Color.FromArgb(55, 185, 240), true),
        (4, 1, 17, Color.FromArgb(85, 106, 140), false),
        (4, 18, 2, Color.FromArgb(92, 114, 150), false),

        // Dorsal spine & nacelles
        (4, 17, 6, Color.FromArgb(86, 106, 138), false),
        (4, 6, 5, Color.FromArgb(98, 120, 156), false),
        (4, 5, 7, Color.FromArgb(104, 126, 162), false),
        (4, 7, 18, Color.FromArgb(90, 110, 145), false),

        // Swept delta wings (dorsal)
        (1, 10, 17, Color.FromArgb(78, 96, 126), false),
        (10, 8, 6, Color.FromArgb(68, 86, 116), false),
        (10, 6, 17, Color.FromArgb(74, 92, 122), false),
        (2, 18, 11, Color.FromArgb(84, 102, 134), false),
        (11, 7, 9, Color.FromArgb(74, 92, 124), false),
        (11, 18, 7, Color.FromArgb(80, 98, 130), false),

        // Twin angled dorsal tail fins (double-sided)
        (17, 6, 15, Color.FromArgb(110, 136, 178), false),
        (17, 15, 6, Color.FromArgb(92, 114, 150), false),
        (18, 16, 7, Color.FromArgb(114, 140, 182), false),
        (18, 7, 16, Color.FromArgb(96, 118, 155), false),

        // Ventral hull & wings
        (1, 14, 10, Color.FromArgb(52, 65, 90), false),
        (14, 12, 10, Color.FromArgb(48, 60, 82), false),
        (10, 12, 8, Color.FromArgb(44, 56, 78), false),
        (2, 11, 14, Color.FromArgb(55, 68, 94), false),
        (14, 11, 13, Color.FromArgb(50, 62, 86), false),
        (11, 9, 13, Color.FromArgb(46, 58, 80), false),
        (14, 13, 12, Color.FromArgb(42, 52, 72), false),

        // Rear engine bulkhead
        (5, 6, 12, Color.FromArgb(38, 46, 62), false),
        (5, 12, 13, Color.FromArgb(38, 46, 62), false),
        (5, 13, 7, Color.FromArgb(38, 46, 62), false),
        (6, 8, 12, Color.FromArgb(48, 58, 78), false),
        (7, 13, 9, Color.FromArgb(48, 58, 78), false)
    ];

    private readonly Vector3[] _worldVertices = new Vector3[LocalVertices.Length];
    private readonly List<ProjectedFace> _faceBuffer = new(Faces.Length);
    private readonly TrailParticle[] _trailParticles = new TrailParticle[MaxTrailParticles];
    private int _trailHead;
    private float _emitAccumulator;
    private readonly Random _rng = new(404);

    // Cached GDI+ resources
    private readonly SolidBrush _fillBrush = new(Color.White);
    private readonly SolidBrush _glowBrush = new(Color.White);
    private readonly Pen _hullEdgePen = new(Color.FromArgb(180, 125, 210, 255), 1.05f) { LineJoin = LineJoin.Round };
    private readonly Pen _canopyEdgePen = new(Color.FromArgb(220, 180, 245, 255), 1.15f) { LineJoin = LineJoin.Round };
    private readonly Pen _plumeOuterPen = new(Color.Cyan, 4.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
    private readonly Pen _plumeCorePen = new(Color.White, 1.8f) { StartCap = LineCap.Round, EndCap = LineCap.Round };

    /// <summary>
    /// Advances trailing engine exhaust VFX particles for the current frame.
    /// </summary>
    public void UpdateVfx(float deltaSeconds, SpaceshipFlightController ship)
    {
        if (deltaSeconds <= 0f)
        {
            return;
        }

        for (int i = 0; i < MaxTrailParticles; i++)
        {
            if (_trailParticles[i].Life > 0f)
            {
                _trailParticles[i].Position += _trailParticles[i].Velocity * deltaSeconds;
                _trailParticles[i].Life -= deltaSeconds;
            }
        }

        if (!ship.IsActive || (ship.Throttle <= 0.03f && !ship.IsBoosting))
        {
            return;
        }

        float emitRate = ship.IsBoosting ? 85f : 32f + ship.Throttle * 35f;
        _emitAccumulator += emitRate * deltaSeconds;

        Vector3 shipForward = ship.Forward;
        Vector3 shipUp = ship.Up;
        Vector3 shipLeft = -ship.Right;

        while (_emitAccumulator >= 1f)
        {
            _emitAccumulator -= 1f;
            float side = (_trailHead & 1) == 0 ? -0.24f : 0.24f;
            Vector3 nozzle = ship.Position
                + shipForward * (-0.98f * ShipScale)
                + shipLeft * (side * ShipScale)
                + shipUp * (-0.01f * ShipScale);

            Vector3 jitter = new(
                (float)(_rng.NextDouble() - 0.5) * 0.22f,
                (float)(_rng.NextDouble() - 0.5) * 0.22f,
                (float)(_rng.NextDouble() - 0.5) * 0.22f);

            _trailParticles[_trailHead] = new TrailParticle
            {
                Position = nozzle,
                Velocity = -shipForward * (ship.IsBoosting ? 4.2f : 2.1f) + jitter,
                Life = ship.IsBoosting ? 0.52f : 0.36f,
                MaxLife = ship.IsBoosting ? 0.52f : 0.36f,
                IsBoost = ship.IsBoosting
            };
            _trailHead = (_trailHead + 1) % MaxTrailParticles;
        }
    }

    /// <summary>
    /// Clears any active exhaust trail particles (for example when disengaging flight mode).
    /// </summary>
    public void ClearVfx()
    {
        for (int i = 0; i < MaxTrailParticles; i++)
        {
            _trailParticles[i].Life = 0f;
        }
        _emitAccumulator = 0f;
    }

    /// <summary>
    /// Renders the 3D starfighter mesh, wingtip navigation strobes, animated plasma cones, and exhaust trails.
    /// </summary>
    public void Render(
        Graphics g,
        SpaceshipFlightController ship,
        Camera3D camera,
        int viewportWidth,
        int viewportHeight,
        float elapsedSeconds)
    {
        if (!ship.IsActive || viewportWidth <= 0 || viewportHeight <= 0)
        {
            return;
        }

        RenderExhaustTrail(g, camera, viewportWidth, viewportHeight);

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
        Vector3 lightDir = Vector3.Normalize(new Vector3(0.45f, 0.25f, 0.85f));

        _faceBuffer.Clear();
        foreach ((int ia, int ib, int ic, Color baseColor, bool isCanopy) in Faces)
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
                continue;
            }

            if (!TryProjectVertex(va, eye, camForward, camRight, camUp, focalLength, halfW, halfH, out PointF pa, out float da) ||
                !TryProjectVertex(vb, eye, camForward, camRight, camUp, focalLength, halfW, halfH, out PointF pb, out float db) ||
                !TryProjectVertex(vc, eye, camForward, camRight, camUp, focalLength, halfW, halfH, out PointF pc, out float dc))
            {
                continue;
            }

            float shade = (isCanopy ? 0.72f : 0.52f) + 0.48f * Math.Max(0f, Vector3.Dot(normal, lightDir));
            Color litColor = Color.FromArgb(
                isCanopy ? 230 : 250,
                Math.Clamp((int)(baseColor.R * shade), 0, 255),
                Math.Clamp((int)(baseColor.G * shade), 0, 255),
                Math.Clamp((int)(baseColor.B * shade), 0, 255));

            _faceBuffer.Add(new ProjectedFace(pa, pb, pc, (da + db + dc) / 3f, litColor, isCanopy));
        }

        _faceBuffer.Sort((a, b) => b.Depth.CompareTo(a.Depth));

        foreach (ProjectedFace face in _faceBuffer)
        {
            PointF[] pts = [face.A, face.B, face.C];
            _fillBrush.Color = face.Color;
            g.FillPolygon(_fillBrush, pts);
            g.DrawPolygon(face.IsCanopy ? _canopyEdgePen : _hullEdgePen, pts);
        }

        RenderWingtipStrobes(g, camera, viewportWidth, viewportHeight, elapsedSeconds);
        RenderAnimatedThrusters(g, ship, camera, viewportWidth, viewportHeight, shipForward, shipLeft, shipUp, elapsedSeconds);
    }

    /// <summary>
    /// Releases cached GDI+ pens and brushes owned by this renderer.
    /// </summary>
    public void DisposeResources()
    {
        _fillBrush.Dispose();
        _glowBrush.Dispose();
        _hullEdgePen.Dispose();
        _canopyEdgePen.Dispose();
        _plumeOuterPen.Dispose();
        _plumeCorePen.Dispose();
    }

    private void RenderExhaustTrail(Graphics g, Camera3D camera, int viewportWidth, int viewportHeight)
    {
        for (int i = 0; i < MaxTrailParticles; i++)
        {
            ref readonly TrailParticle p = ref _trailParticles[i];
            if (p.Life <= 0f)
            {
                continue;
            }

            if (camera.TryProject(p.Position, viewportWidth, viewportHeight, out PointF screen, out float depth))
            {
                float ratio = Math.Clamp(p.Life / p.MaxLife, 0f, 1f);
                int alpha = (int)(ratio * (p.IsBoost ? 190f : 135f));
                _glowBrush.Color = p.IsBoost
                    ? Color.FromArgb(alpha, 255, 195, 95)
                    : Color.FromArgb(alpha, 95, 220, 255);

                float radius = Math.Clamp((3.8f * ratio) / Math.Max(depth * 0.65f, 0.7f), 1.0f, 5.5f);
                g.FillEllipse(_glowBrush, screen.X - radius, screen.Y - radius, radius * 2f, radius * 2f);
            }
        }
    }

    private void RenderWingtipStrobes(Graphics g, Camera3D camera, int viewportWidth, int viewportHeight, float elapsedSeconds)
    {
        float pulse = 0.5f + 0.5f * MathF.Sin(elapsedSeconds * 6.5f);
        int alpha = (int)(90 + pulse * 165);

        // Vertex 8 = Starboard (green strobe), Vertex 9 = Port (red strobe)
        if (camera.TryProject(_worldVertices[8], viewportWidth, viewportHeight, out PointF stb, out _))
        {
            _glowBrush.Color = Color.FromArgb(alpha, 90, 255, 140);
            g.FillEllipse(_glowBrush, stb.X - 3.5f, stb.Y - 3.5f, 7f, 7f);
        }

        if (camera.TryProject(_worldVertices[9], viewportWidth, viewportHeight, out PointF prt, out _))
        {
            _glowBrush.Color = Color.FromArgb(alpha, 255, 90, 100);
            g.FillEllipse(_glowBrush, prt.X - 3.5f, prt.Y - 3.5f, 7f, 7f);
        }
    }

    private void RenderAnimatedThrusters(
        Graphics g,
        SpaceshipFlightController ship,
        Camera3D camera,
        int viewportWidth,
        int viewportHeight,
        Vector3 shipForward,
        Vector3 shipLeft,
        Vector3 shipUp,
        float elapsedSeconds)
    {
        if (ship.Throttle <= 0.02f && !ship.IsBoosting)
        {
            return;
        }

        float flicker = 0.88f + 0.14f * MathF.Sin(elapsedSeconds * 38f);
        float flameLength = (0.42f + ship.Throttle * 1.05f + (ship.IsBoosting ? 1.05f : 0f)) * ShipScale * flicker;

        Color outerColor = ship.IsBoosting
            ? Color.FromArgb(205, 255, 175, 75)
            : Color.FromArgb(190, 75, 205, 255);
        Color coreColor = ship.IsBoosting
            ? Color.FromArgb(245, 255, 245, 200)
            : Color.FromArgb(235, 210, 248, 255);

        _plumeOuterPen.Color = outerColor;
        _plumeOuterPen.Width = ship.IsBoosting ? 5.2f : 3.4f;
        _plumeCorePen.Color = coreColor;
        _plumeCorePen.Width = ship.IsBoosting ? 2.4f : 1.5f;

        Vector3[] engineOffsets =
        [
            new(-0.98f, -0.24f, -0.01f),
            new(-0.98f,  0.24f, -0.01f)
        ];

        foreach (Vector3 engine in engineOffsets)
        {
            Vector3 nozzle = ship.Position + shipForward * (engine.X * ShipScale) + shipLeft * (engine.Y * ShipScale) + shipUp * (engine.Z * ShipScale);
            Vector3 tip = nozzle - shipForward * flameLength;
            Vector3 innerTip = nozzle - shipForward * (flameLength * 0.6f);

            if (camera.TryProject(nozzle, viewportWidth, viewportHeight, out PointF p1, out _) &&
                camera.TryProject(tip, viewportWidth, viewportHeight, out PointF p2, out _))
            {
                _glowBrush.Color = Color.FromArgb(85, outerColor.R, outerColor.G, outerColor.B);
                g.FillEllipse(_glowBrush, p1.X - 7f, p1.Y - 7f, 14f, 14f);
                g.DrawLine(_plumeOuterPen, p1, p2);

                if (camera.TryProject(innerTip, viewportWidth, viewportHeight, out PointF pCore, out _))
                {
                    g.DrawLine(_plumeCorePen, p1, pCore);
                }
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

    private struct TrailParticle
    {
        public Vector3 Position;
        public Vector3 Velocity;
        public float Life;
        public float MaxLife;
        public bool IsBoost;
    }

    private readonly record struct ProjectedFace(
        PointF A,
        PointF B,
        PointF C,
        float Depth,
        Color Color,
        bool IsCanopy);
}
