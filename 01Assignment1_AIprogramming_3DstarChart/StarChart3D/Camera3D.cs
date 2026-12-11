using System.Numerics;

namespace StarChart3D;

/// <summary>
/// Represents a 3D perspective camera supporting both Sol-centered orbit/pan navigation
/// and full 6-DOF spaceship chase-cam poses in light-years.
/// </summary>
public sealed class Camera3D
{
    private const float MinDistanceLightYears = 0.5f;
    private const float MaxDistanceLightYears = 2500f;
    private const float MaxPitchRadians = 1.48f; // ~85 degrees to prevent pole gimbal flip

    private bool _useCustomPose;
    private Vector3 _customEye;
    private Vector3 _customForward = Vector3.UnitX;
    private Vector3 _customUp = Vector3.UnitZ;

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
    /// Gets the active world-space eye position of the camera in light-years.
    /// </summary>
    public Vector3 EyePosition => _useCustomPose ? _customEye : Target + BackwardVector * Distance;

    /// <summary>
    /// Gets the active normalized forward direction vector of the camera.
    /// </summary>
    public Vector3 Forward => _useCustomPose ? _customForward : -BackwardVector;

    /// <summary>
    /// Gets the active normalized right-hand axis of the camera view plane.
    /// </summary>
    public Vector3 Right
    {
        get
        {
            GetBasis(out _, out _, out Vector3 right, out _);
            return right;
        }
    }

    /// <summary>
    /// Gets the active normalized upward axis of the camera view plane.
    /// </summary>
    public Vector3 Up
    {
        get
        {
            GetBasis(out _, out _, out _, out Vector3 up);
            return up;
        }
    }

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
    /// Computes the orthonormal camera basis vectors and eye position for the current frame.
    /// </summary>
    public void GetBasis(out Vector3 eye, out Vector3 forward, out Vector3 right, out Vector3 up)
    {
        if (_useCustomPose)
        {
            eye = _customEye;
            forward = _customForward;
            right = Vector3.Normalize(Vector3.Cross(forward, _customUp));
            up = Vector3.Normalize(Vector3.Cross(right, forward));
            return;
        }

        forward = -BackwardVector;
        eye = Target - forward * Distance;
        right = Vector3.Normalize(Vector3.Cross(forward, Vector3.UnitZ));
        up = Vector3.Normalize(Vector3.Cross(right, forward));
    }

    /// <summary>
    /// Overrides the camera with an arbitrary 6-DOF pose (used in spaceship flight mode).
    /// </summary>
    public void SetCustomPose(Vector3 eyePosition, Vector3 forward, Vector3 up)
    {
        _useCustomPose = true;
        _customEye = eyePosition;
        _customForward = Vector3.Normalize(forward);
        _customUp = Vector3.Normalize(up);
    }

    /// <summary>
    /// Restores standard orbit/pan mode centered on <see cref="Target"/>.
    /// </summary>
    public void ClearCustomPose()
    {
        _useCustomPose = false;
    }

    /// <summary>
    /// Adjusts yaw and pitch angles for orbit/scan rotation while clamping pitch away from gimbal poles.
    /// </summary>
    public void Rotate(float deltaYawRadians, float deltaPitchRadians)
    {
        _useCustomPose = false;
        Yaw += deltaYawRadians;
        Pitch = Math.Clamp(Pitch + deltaPitchRadians, -MaxPitchRadians, MaxPitchRadians);
    }

    /// <summary>
    /// Scales the camera distance exponentially for smooth zoom across wide astronomical ranges.
    /// </summary>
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
    public void Pan(float rightDelta, float upDelta, float forwardDelta = 0f)
    {
        _useCustomPose = false;
        GetBasis(out _, out Vector3 forward, out Vector3 right, out Vector3 up);
        Target += right * rightDelta + up * upDelta + forward * forwardDelta;
    }

    /// <summary>
    /// Resets the camera to its default viewpoint centered on Sol.
    /// </summary>
    public void Reset()
    {
        _useCustomPose = false;
        Target = Vector3.Zero;
        Yaw = 0.6f;
        Pitch = 0.35f;
        Distance = 40f;
    }

    /// <summary>
    /// Sets the camera target, orientation, and distance while enforcing safe pitch and distance bounds.
    /// </summary>
    public void SetPose(Vector3 target, float yaw, float pitch, float distance)
    {
        _useCustomPose = false;
        Target = target;
        Yaw = yaw;
        Pitch = Math.Clamp(pitch, -MaxPitchRadians, MaxPitchRadians);
        Distance = Math.Clamp(distance, MinDistanceLightYears, MaxDistanceLightYears);
    }

    /// <summary>
    /// Projects a 3D world position (in light-years) onto 2D viewport screen coordinates.
    /// </summary>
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

        GetBasis(out Vector3 eye, out Vector3 forward, out Vector3 right, out Vector3 up);

        Vector3 delta = worldPosition - eye;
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
