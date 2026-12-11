using System.Numerics;

namespace StarChart3D;

/// <summary>
/// Drives smooth frame-rate-independent 3D camera flight animations toward an initial star system
/// or along shortest-arc aligned autopilot jump corridors between stars.
/// </summary>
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
    private bool _useWarpFovEffect;
    private float _durationSeconds;
    private float _elapsedSeconds;

    /// <summary>
    /// Gets a value indicating whether a 3D camera animation is currently running.
    /// </summary>
    public bool IsAnimating { get; private set; }

    /// <summary>
    /// Gets the normalized progress of the active animation in the range [0, 1].
    /// </summary>
    public float Progress => _durationSeconds > 0f
        ? Math.Clamp(_elapsedSeconds / _durationSeconds, 0f, 1f)
        : 1f;

    /// <summary>
    /// Gets the star currently targeted by the active animation, if any.
    /// </summary>
    public Star? DestinationStar { get; private set; }

    /// <summary>
    /// Gets the current instantaneous camera travel velocity vector in light-years per second.
    /// </summary>
    public Vector3 CurrentVelocityLightYearsPerSec { get; private set; }

    /// <summary>
    /// Starts an introductory 3D fly-in animation from deep space toward the initial star system.
    /// </summary>
    public void StartIntroApproach(Star initialStar, Camera3D camera, float durationSeconds = 3.2f)
    {
        ArgumentNullException.ThrowIfNull(initialStar);
        ArgumentNullException.ThrowIfNull(camera);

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
        _useWarpFovEffect = false;
        _durationSeconds = Math.Max(0.4f, durationSeconds);
        _elapsedSeconds = 0f;
        IsAnimating = true;
        CurrentVelocityLightYearsPerSec = Vector3.Zero;

        camera.FieldOfViewDegrees = 60f;
        camera.SetPose(_startTarget, _startYaw, _startPitch, _startDistance);
    }

    /// <summary>
    /// Starts a smooth 3D flight animation from the camera's current focal point to <paramref name="destination"/>,
    /// optionally taking over yaw/pitch via shortest-arc interpolation to look down the jump corridor.
    /// </summary>
    public void StartFlightToStar(
        Star destination,
        Camera3D camera,
        float arrivalDistanceLightYears = 8.5f,
        float durationSeconds = 2.4f,
        bool alignCameraToCorridor = false)
    {
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentNullException.ThrowIfNull(camera);

        DestinationStar = destination;
        _startTarget = camera.Target;
        _endTarget = destination.PositionLightYears;
        _startDistance = camera.Distance;
        _endDistance = arrivalDistanceLightYears;
        _startYaw = camera.Yaw;
        _startPitch = camera.Pitch;

        Vector3 travel = _endTarget - _startTarget;
        float travelLen = travel.Length();
        if (alignCameraToCorridor && travelLen > 0.05f)
        {
            Vector3 dir = travel / travelLen;
            float targetYaw = MathF.Atan2(-dir.Y, -dir.X);
            float targetPitch = Math.Clamp(-MathF.Asin(Math.Clamp(dir.Z, -0.98f, 0.98f)) + 0.22f, -1.35f, 1.35f);

            _endYaw = _startYaw + WrapAngleRadians(targetYaw - _startYaw);
            _endPitch = targetPitch;
            _interpolateAngles = true;
            _useWarpFovEffect = true;
        }
        else
        {
            _endYaw = camera.Yaw;
            _endPitch = camera.Pitch;
            _interpolateAngles = false;
            _useWarpFovEffect = false;
        }

        _durationSeconds = Math.Max(0.4f, durationSeconds);
        _elapsedSeconds = 0f;
        IsAnimating = true;
        CurrentVelocityLightYearsPerSec = Vector3.Zero;
    }

    /// <summary>
    /// Cancels any active flight animation cleanly and restores standard FOV.
    /// </summary>
    public void Cancel(Camera3D? camera = null)
    {
        IsAnimating = false;
        _useWarpFovEffect = false;
        CurrentVelocityLightYearsPerSec = Vector3.Zero;
        if (camera is not null)
        {
            camera.FieldOfViewDegrees = 60f;
        }
    }

    /// <summary>
    /// Advances the active flight animation by <paramref name="deltaSeconds"/> and updates <paramref name="camera"/>.
    /// </summary>
    public bool Update(float deltaSeconds, Camera3D camera)
    {
        if (!IsAnimating || deltaSeconds <= 0f)
        {
            return false;
        }

        Vector3 previousEye = camera.EyePosition;
        _elapsedSeconds = Math.Min(_elapsedSeconds + deltaSeconds, _durationSeconds);
        float t = Progress;
        float eased = EaseInOutCubic(t);

        Vector3 target = Vector3.Lerp(_startTarget, _endTarget, eased);
        float distance = float.Lerp(_startDistance, _endDistance, eased);
        float yaw = _interpolateAngles ? float.Lerp(_startYaw, _endYaw, eased) : camera.Yaw;
        float pitch = _interpolateAngles ? float.Lerp(_startPitch, _endPitch, eased) : camera.Pitch;

        if (_useWarpFovEffect)
        {
            camera.FieldOfViewDegrees = 60f + 8.5f * MathF.Sin(MathF.PI * t);
        }

        camera.SetPose(target, yaw, pitch, distance);

        Vector3 nextEye = camera.EyePosition;
        CurrentVelocityLightYearsPerSec = (nextEye - previousEye) / Math.Max(deltaSeconds, 0.001f);

        if (_elapsedSeconds >= _durationSeconds)
        {
            IsAnimating = false;
            _useWarpFovEffect = false;
            camera.FieldOfViewDegrees = 60f;
            CurrentVelocityLightYearsPerSec = Vector3.Zero;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Normalizes an angular delta into [-pi, pi] so camera yaw always rotates along the shortest arc.
    /// </summary>
    public static float WrapAngleRadians(float delta)
    {
        while (delta > MathF.PI) delta -= MathF.Tau;
        while (delta < -MathF.PI) delta += MathF.Tau;
        return delta;
    }

    private static float EaseInOutCubic(float t) =>
        t < 0.5f
            ? 4f * t * t * t
            : 1f - MathF.Pow(-2f * t + 2f, 3f) * 0.5f;
}
