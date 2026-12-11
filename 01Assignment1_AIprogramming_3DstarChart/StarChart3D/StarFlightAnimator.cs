using System.Numerics;

namespace StarChart3D;

/// <summary>
/// Drives smooth frame-rate-independent 3D camera flight animations toward an initial star system
/// or between two stars using cubic ease-in-out interpolation.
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
    /// <param name="initialStar">The initial star system to approach (typically Sol).</param>
    /// <param name="camera">Camera whose pose will be animated.</param>
    /// <param name="durationSeconds">Animation duration in seconds.</param>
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
        _durationSeconds = Math.Max(0.4f, durationSeconds);
        _elapsedSeconds = 0f;
        IsAnimating = true;
        CurrentVelocityLightYearsPerSec = Vector3.Zero;

        camera.SetPose(_startTarget, _startYaw, _startPitch, _startDistance);
    }

    /// <summary>
    /// Starts a smooth 3D flight animation from the camera's current focal point to <paramref name="destination"/>.
    /// </summary>
    /// <param name="destination">Target star to travel to.</param>
    /// <param name="camera">Camera whose pose will be animated.</param>
    /// <param name="arrivalDistanceLightYears">Orbit distance upon arrival.</param>
    /// <param name="durationSeconds">Animation duration in seconds.</param>
    public void StartFlightToStar(
        Star destination,
        Camera3D camera,
        float arrivalDistanceLightYears = 8.5f,
        float durationSeconds = 2.4f)
    {
        ArgumentNullException.ThrowIfNull(destination);
        ArgumentNullException.ThrowIfNull(camera);

        DestinationStar = destination;
        _startTarget = camera.Target;
        _endTarget = destination.PositionLightYears;
        _startDistance = camera.Distance;
        _endDistance = arrivalDistanceLightYears;
        _startYaw = camera.Yaw;
        _endYaw = camera.Yaw;
        _startPitch = camera.Pitch;
        _endPitch = camera.Pitch;
        _interpolateAngles = false;
        _durationSeconds = Math.Max(0.4f, durationSeconds);
        _elapsedSeconds = 0f;
        IsAnimating = true;
        CurrentVelocityLightYearsPerSec = Vector3.Zero;
    }

    /// <summary>
    /// Cancels any active flight animation cleanly.
    /// </summary>
    public void Cancel()
    {
        IsAnimating = false;
        CurrentVelocityLightYearsPerSec = Vector3.Zero;
    }

    /// <summary>
    /// Advances the active flight animation by <paramref name="deltaSeconds"/> and updates <paramref name="camera"/>.
    /// </summary>
    /// <param name="deltaSeconds">Elapsed time since the previous frame in seconds.</param>
    /// <param name="camera">Camera to update.</param>
    /// <returns><c>true</c> on the exact frame the animation finishes; otherwise <c>false</c>.</returns>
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

        camera.SetPose(target, yaw, pitch, distance);

        Vector3 nextEye = camera.EyePosition;
        CurrentVelocityLightYearsPerSec = (nextEye - previousEye) / Math.Max(deltaSeconds, 0.001f);

        if (_elapsedSeconds >= _durationSeconds)
        {
            IsAnimating = false;
            CurrentVelocityLightYearsPerSec = Vector3.Zero;
            return true;
        }

        return false;
    }

    private static float EaseInOutCubic(float t) =>
        t < 0.5f
            ? 4f * t * t * t
            : 1f - MathF.Pow(-2f * t + 2f, 3f) * 0.5f;
}
