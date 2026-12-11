using System.Numerics;

namespace StarChart3D;

/// <summary>
/// Represents a 3D perspective camera orbiting or scanning around a target position in light-years.
/// Uses an equatorial world-up convention (+Z toward the North Celestial Pole).
/// </summary>
public sealed class Camera3D
{
    private const float MinDistanceLightYears = 0.5f;
    private const float MaxDistanceLightYears = 2500f;
    private const float MaxPitchRadians = 1.48f; // ~85 degrees to prevent pole gimbal flip

    /// <summary>
    /// Gets or sets the 3D focal target position in light-years (defaults to Sol at origin).
    /// </summary>
    public Vector3 Target { get; set; } = Vector3.Zero;

    /// <summary>
    /// Gets or sets the horizontal azimuth angle around the target in radians.
    /// </summary>
    public float Yaw { get; set; } = 0.6f;

    /// <summary>
    /// Gets or sets the vertical elevation angle in radians (clamped within ±85 degrees).
    /// </summary>
    public float Pitch { get; private set; } = 0.35f;

    /// <summary>
    /// Gets or sets the distance from <see cref="Target"/> to the camera eye in light-years.
    /// </summary>
    public float Distance { get; private set; } = 40f;

    /// <summary>
    /// Gets or sets the vertical field of view in degrees.
    /// </summary>
    public float FieldOfViewDegrees { get; set; } = 60f;

    /// <summary>
    /// Gets the computed world-space eye position of the camera in light-years.
    /// </summary>
    public Vector3 EyePosition => Target + BackwardVector * Distance;

    /// <summary>
    /// Gets the normalized direction vector pointing from the camera toward <see cref="Target"/>.
    /// </summary>
    public Vector3 Forward => -BackwardVector;

    /// <summary>
    /// Gets the normalized right-hand axis of the camera view plane.
    /// </summary>
    public Vector3 Right => Vector3.Normalize(Vector3.Cross(Forward, Vector3.UnitZ));

    /// <summary>
    /// Gets the normalized upward axis of the camera view plane.
    /// </summary>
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

    /// <summary>
    /// Adjusts yaw and pitch angles for orbit/scan rotation while clamping pitch away from gimbal poles.
    /// </summary>
    /// <param name="deltaYawRadians">Horizontal rotation delta in radians.</param>
    /// <param name="deltaPitchRadians">Vertical rotation delta in radians.</param>
    public void Rotate(float deltaYawRadians, float deltaPitchRadians)
    {
        Yaw += deltaYawRadians;
        Pitch = Math.Clamp(Pitch + deltaPitchRadians, -MaxPitchRadians, MaxPitchRadians);
    }

    /// <summary>
    /// Scales the camera distance exponentially for smooth zoom across wide astronomical ranges.
    /// </summary>
    /// <param name="zoomFactor">Multiplier applied to <see cref="Distance"/> (values &lt; 1 zoom in, &gt; 1 zoom out).</param>
    public void ZoomByFactor(float zoomFactor)
    {
        if (zoomFactor <= 0f || float.IsNaN(zoomFactor))
        {
            return;
        }

        Distance = Math.Clamp(Distance * zoomFactor, MinDistanceLightYears, MaxDistanceLightYears);
    }

    /// <summary>
    /// Translates the camera target in screen-relative right/up and forward directions.
    /// </summary>
    /// <param name="rightDelta">Movement along camera <see cref="Right"/> axis in light-years.</param>
    /// <param name="upDelta">Movement along camera <see cref="Up"/> axis in light-years.</param>
    /// <param name="forwardDelta">Movement along camera <see cref="Forward"/> axis in light-years.</param>
    public void Pan(float rightDelta, float upDelta, float forwardDelta = 0f)
    {
        Target += Right * rightDelta + Up * upDelta + Forward * forwardDelta;
    }

    /// <summary>
    /// Resets the camera to its default viewpoint centered on Sol.
    /// </summary>
    public void Reset()
    {
        Target = Vector3.Zero;
        Yaw = 0.6f;
        Pitch = 0.35f;
        Distance = 40f;
    }

    /// <summary>
    /// Sets the camera target, orientation, and distance while enforcing safe pitch and distance bounds.
    /// </summary>
    /// <param name="target">Focal target position in light-years.</param>
    /// <param name="yaw">Horizontal yaw angle in radians.</param>
    /// <param name="pitch">Vertical pitch angle in radians (clamped within ±85°).</param>
    /// <param name="distance">Orbit distance in light-years.</param>
    public void SetPose(Vector3 target, float yaw, float pitch, float distance)
    {
        Target = target;
        Yaw = yaw;
        Pitch = Math.Clamp(pitch, -MaxPitchRadians, MaxPitchRadians);
        Distance = Math.Clamp(distance, MinDistanceLightYears, MaxDistanceLightYears);
    }

    /// <summary>
    /// Projects a 3D world position (in light-years) onto 2D viewport screen coordinates.
    /// </summary>
    /// <param name="worldPosition">3D position in light-years.</param>
    /// <param name="viewportWidth">Viewport width in pixels.</param>
    /// <param name="viewportHeight">Viewport height in pixels.</param>
    /// <param name="screenPoint">Resulting 2D pixel position when visible.</param>
    /// <param name="depthLightYears">Positive depth in front of the camera in light-years.</param>
    /// <returns><c>true</c> if the point lies in front of the near plane and inside padded screen bounds; otherwise <c>false</c>.</returns>
    public bool TryProject(
        Vector3 worldPosition,
        int viewportWidth,
        int viewportHeight,
        out PointF screenPoint,
        out float depthLightYears)
    {
        screenPoint = PointF.Empty;
        depthLightYears = 0f;

        if (viewportWidth <= 0 || viewportHeight <= 0)
        {
            return false;
        }

        Vector3 forward = Forward;
        Vector3 right = Vector3.Normalize(Vector3.Cross(forward, Vector3.UnitZ));
        Vector3 up = Vector3.Normalize(Vector3.Cross(right, forward));

        Vector3 delta = worldPosition - EyePosition;
        float camZ = Vector3.Dot(delta, forward);
        if (camZ <= 0.1f)
        {
            return false;
        }

        float camX = Vector3.Dot(delta, right);
        float camY = Vector3.Dot(delta, up);

        float fovRadians = FieldOfViewDegrees * (MathF.PI / 180f);
        float focalLength = (viewportHeight * 0.5f) / MathF.Tan(fovRadians * 0.5f);

        float sx = viewportWidth * 0.5f + (camX / camZ) * focalLength;
        float sy = viewportHeight * 0.5f - (camY / camZ) * focalLength;

        if (sx < -64f || sx > viewportWidth + 64f || sy < -64f || sy > viewportHeight + 64f)
        {
            return false;
        }

        screenPoint = new PointF(sx, sy);
        depthLightYears = camZ;
        return true;
    }
}
