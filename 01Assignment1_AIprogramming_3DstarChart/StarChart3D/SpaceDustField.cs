using System.Drawing.Drawing2D;
using System.Numerics;

namespace StarChart3D;

/// <summary>
/// Simulates a local 3D cloud of cosmic dust motes centered around the camera eye position
/// to create the visual illusion of slow-speed motion and high-speed flight streaks.
/// </summary>
public sealed class SpaceDustField
{
    private const float HalfExtent = 12f;
    private const float BoxSize = HalfExtent * 2f;
    private const float IdleDriftSpeed = 1.8f;

    private readonly Vector3[] _offsets;
    private readonly float[] _brightness;

    /// <summary>
    /// Initializes a new instance of the <see cref="SpaceDustField"/> class with deterministic seeded motes.
    /// </summary>
    /// <param name="particleCount">Number of 3D dust particles maintained around the camera.</param>
    public SpaceDustField(int particleCount = 180)
    {
        var rng = new Random(2026);
        _offsets = new Vector3[particleCount];
        _brightness = new float[particleCount];

        for (int i = 0; i < particleCount; i++)
        {
            _offsets[i] = new Vector3(
                (float)(rng.NextDouble() * BoxSize - HalfExtent),
                (float)(rng.NextDouble() * BoxSize - HalfExtent),
                (float)(rng.NextDouble() * BoxSize - HalfExtent));
            _brightness[i] = 0.45f + (float)rng.NextDouble() * 0.55f;
        }
    }

    /// <summary>
    /// Advances dust particle positions relative to camera movement and subtle ambient slow-speed drift,
    /// wrapping particles seamlessly inside a local cube around the camera.
    /// </summary>
    /// <param name="deltaSeconds">Frame delta time in seconds.</param>
    /// <param name="camera">Active 3D camera.</param>
    /// <param name="cameraDeltaLightYears">World-space camera eye displacement since the previous frame.</param>
    public void Update(float deltaSeconds, Camera3D camera, Vector3 cameraDeltaLightYears)
    {
        if (deltaSeconds <= 0f)
        {
            return;
        }

        // Particles drift backward relative to camera forward motion + ambient slow-speed cruise drift.
        Vector3 relativeShift = -cameraDeltaLightYears - camera.Forward * (IdleDriftSpeed * deltaSeconds);

        for (int i = 0; i < _offsets.Length; i++)
        {
            Vector3 p = _offsets[i] + relativeShift;
            _offsets[i] = new Vector3(WrapAxis(p.X), WrapAxis(p.Y), WrapAxis(p.Z));
        }
    }

    /// <summary>
    /// Renders projected 3D dust motes and velocity-aligned motion streaks into the viewport.
    /// </summary>
    /// <param name="g">Target GDI+ graphics surface.</param>
    /// <param name="camera">Active 3D camera.</param>
    /// <param name="viewportWidth">Viewport width in pixels.</param>
    /// <param name="viewportHeight">Viewport height in pixels.</param>
    /// <param name="flightVelocityLightYearsPerSec">Active camera travel velocity for streak scaling.</param>
    public void Render(
        Graphics g,
        Camera3D camera,
        int viewportWidth,
        int viewportHeight,
        Vector3 flightVelocityLightYearsPerSec)
    {
        if (viewportWidth <= 0 || viewportHeight <= 0)
        {
            return;
        }

        Vector3 eye = camera.EyePosition;
        Vector3 forward = camera.Forward;
        Vector3 right = Vector3.Normalize(Vector3.Cross(forward, Vector3.UnitZ));
        Vector3 up = Vector3.Normalize(Vector3.Cross(right, forward));

        float fovRadians = camera.FieldOfViewDegrees * (MathF.PI / 180f);
        float focalLength = (viewportHeight * 0.5f) / MathF.Tan(fovRadians * 0.5f);
        float halfW = viewportWidth * 0.5f;
        float halfH = viewportHeight * 0.5f;

        // Combine ambient slow-speed drift with active flight velocity for streak direction/length.
        Vector3 effectiveVelocity = flightVelocityLightYearsPerSec + forward * IdleDriftSpeed;
        float speed = effectiveVelocity.Length();
        Vector3 streakTailWorld = speed > 0.001f
            ? effectiveVelocity * Math.Clamp(0.035f + speed * 0.004f, 0.04f, 0.45f)
            : Vector3.Zero;

        using var pen = new Pen(Color.White, 1.15f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        using var dotBrush = new SolidBrush(Color.White);

        for (int i = 0; i < _offsets.Length; i++)
        {
            Vector3 offset = _offsets[i];
            float camZ = Vector3.Dot(offset, forward);
            if (camZ <= 0.35f)
            {
                continue;
            }

            float camX = Vector3.Dot(offset, right);
            float camY = Vector3.Dot(offset, up);

            float sx1 = halfW + (camX / camZ) * focalLength;
            float sy1 = halfH - (camY / camZ) * focalLength;

            if (sx1 < -20f || sx1 > viewportWidth + 20f || sy1 < -20f || sy1 > viewportHeight + 20f)
            {
                continue;
            }

            // Smooth distance & box-edge fade so motes never pop in/out abruptly.
            float edgeDist = Math.Max(Math.Abs(offset.X), Math.Max(Math.Abs(offset.Y), Math.Abs(offset.Z)));
            float edgeFade = Math.Clamp((HalfExtent - edgeDist) / 3.0f, 0f, 1f);
            float depthFade = Math.Clamp(1.0f - camZ / (HalfExtent * 1.4f), 0.15f, 1f);
            int alpha = (int)Math.Clamp(165f * _brightness[i] * edgeFade * depthFade, 12f, 180f);

            Color moteColor = Color.FromArgb(alpha, 170, 210, 255);

            // Project trailing tail in world space (offset + streakTailWorld because motes stream backward past eye).
            Vector3 tailOffset = offset + streakTailWorld;
            float tailZ = Vector3.Dot(tailOffset, forward);
            if (tailZ > 0.25f)
            {
                float tailX = Vector3.Dot(tailOffset, right);
                float tailY = Vector3.Dot(tailOffset, up);
                float sx2 = halfW + (tailX / tailZ) * focalLength;
                float sy2 = halfH - (tailY / tailZ) * focalLength;

                float dx = sx2 - sx1;
                float dy = sy2 - sy1;
                float lenSq = dx * dx + dy * dy;

                if (lenSq > 2.2f)
                {
                    pen.Color = moteColor;
                    g.DrawLine(pen, sx1, sy1, sx2, sy2);
                    continue;
                }
            }

            float size = Math.Clamp(2.4f - camZ * 0.12f, 1.1f, 2.3f);
            dotBrush.Color = moteColor;
            g.FillEllipse(dotBrush, sx1 - size * 0.5f, sy1 - size * 0.5f, size, size);
        }

        _ = eye; // offset is already relative to camera EyePosition
    }

    private static float WrapAxis(float value)
    {
        while (value > HalfExtent) value -= BoxSize;
        while (value < -HalfExtent) value += BoxSize;
        return value;
    }
}
