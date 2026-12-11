using System.Numerics;

namespace StarChart3D;

/// <summary>
/// Manages 6-DOF quaternion-based spaceship flight physics, throttle/boost controls,
/// and chase-camera positioning for Elite-style free flight through the star chart.
/// </summary>
public sealed class SpaceshipFlightController
{
    private const float MaxCruiseSpeedLyPerSec = 16.0f;
    private const float BoostMultiplier = 2.8f;
    private const float TurnRateRadPerSec = 1.65f;
    private const float RollRateRadPerSec = 2.15f;
    private const float ThrottleStepPerSec = 0.55f;

    /// <summary>
    /// Gets a value indicating whether spaceship free-flight mode is currently active.
    /// </summary>
    public bool IsActive { get; private set; }

    /// <summary>
    /// Gets the spaceship's current 3D position in light-years.
    /// </summary>
    public Vector3 Position { get; private set; }

    /// <summary>
    /// Gets the spaceship's 3D orientation quaternion (avoiding gimbal lock).
    /// </summary>
    public Quaternion Orientation { get; private set; } = Quaternion.Identity;

    /// <summary>
    /// Gets the current throttle setting in the range [0, 1].
    /// </summary>
    public float Throttle { get; private set; } = 0.25f;

    /// <summary>
    /// Gets a value indicating whether the afterburner boost is currently engaged.
    /// </summary>
    public bool IsBoosting { get; private set; }

    /// <summary>
    /// Gets the current scalar travel speed in light-years per second.
    /// </summary>
    public float CurrentSpeed { get; private set; }

    /// <summary>
    /// Gets the current 3D velocity vector in light-years per second.
    /// </summary>
    public Vector3 Velocity { get; private set; }

    /// <summary>
    /// Gets the ship's normalized forward vector in world space.
    /// </summary>
    public Vector3 Forward => Vector3.Transform(Vector3.UnitX, Orientation);

    /// <summary>
    /// Gets the ship's normalized upward vector in world space.
    /// </summary>
    public Vector3 Up => Vector3.Transform(Vector3.UnitZ, Orientation);

    /// <summary>
    /// Gets the ship's normalized right-hand vector in world space.
    /// </summary>
    public Vector3 Right => Vector3.Normalize(Vector3.Cross(Forward, Up));

    /// <summary>
    /// Activates spaceship flight mode aligned seamlessly with the current <see cref="Camera3D"/> view.
    /// </summary>
    /// <param name="camera">Camera whose current view direction initializes the ship pose.</param>
    public void Engage(Camera3D camera)
    {
        ArgumentNullException.ThrowIfNull(camera);

        camera.GetBasis(out Vector3 eye, out Vector3 forward, out Vector3 right, out Vector3 up);
        Position = eye + forward * 1.45f - up * 0.25f;

        // Build rotation matrix mapping ship local (+X = forward, +Y = left, +Z = up) to world basis.
        Vector3 left = -right;
        var basis = new Matrix4x4(
            forward.X, forward.Y, forward.Z, 0f,
            left.X,    left.Y,    left.Z,    0f,
            up.X,      up.Y,      up.Z,      0f,
            0f,        0f,        0f,        1f);

        Orientation = Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(basis));
        Throttle = 0.25f;
        IsBoosting = false;
        IsActive = true;
        ApplyChaseCamera(camera);
    }

    /// <summary>
    /// Disengages spaceship flight mode and hands camera control back to orbit mode centered near the ship.
    /// </summary>
    public void Disengage(Camera3D camera)
    {
        ArgumentNullException.ThrowIfNull(camera);
        IsActive = false;
        IsBoosting = false;
        CurrentSpeed = 0f;
        Velocity = Vector3.Zero;
        camera.ClearCustomPose();
        camera.Target = Position + Forward * 4.0f;
    }

    /// <summary>
    /// Advances flight rotation, throttle, position, and chase camera for the current frame.
    /// </summary>
    public void Update(float deltaSeconds, IReadOnlySet<Keys> pressedKeys, Camera3D camera)
    {
        if (!IsActive || deltaSeconds <= 0f)
        {
            return;
        }

        float pitchInput = 0f;
        float yawInput = 0f;
        float rollInput = 0f;

        if (pressedKeys.Contains(Keys.W) || pressedKeys.Contains(Keys.Up))    pitchInput -= 1f;
        if (pressedKeys.Contains(Keys.S) || pressedKeys.Contains(Keys.Down))  pitchInput += 1f;
        if (pressedKeys.Contains(Keys.A) || pressedKeys.Contains(Keys.Left))  yawInput += 1f;
        if (pressedKeys.Contains(Keys.D) || pressedKeys.Contains(Keys.Right)) yawInput -= 1f;
        if (pressedKeys.Contains(Keys.Q)) rollInput -= 1f;
        if (pressedKeys.Contains(Keys.E)) rollInput += 1f;

        if (pitchInput != 0f || yawInput != 0f || rollInput != 0f)
        {
            // Apply local-axis incremental quaternions so ship attitude stays free of gimbal lock.
            Quaternion deltaRot =
                Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yawInput * TurnRateRadPerSec * deltaSeconds) *
                Quaternion.CreateFromAxisAngle(-Vector3.UnitY, pitchInput * TurnRateRadPerSec * deltaSeconds) *
                Quaternion.CreateFromAxisAngle(Vector3.UnitX, rollInput * RollRateRadPerSec * deltaSeconds);

            Orientation = Quaternion.Normalize(Orientation * deltaRot);
        }

        if (pressedKeys.Contains(Keys.Oemplus) || pressedKeys.Contains(Keys.Add) || pressedKeys.Contains(Keys.PageUp))
        {
            Throttle = Math.Clamp(Throttle + ThrottleStepPerSec * deltaSeconds, 0f, 1f);
        }

        if (pressedKeys.Contains(Keys.OemMinus) || pressedKeys.Contains(Keys.Subtract) || pressedKeys.Contains(Keys.PageDown))
        {
            Throttle = Math.Clamp(Throttle - ThrottleStepPerSec * deltaSeconds, 0f, 1f);
        }

        if (pressedKeys.Contains(Keys.X) || pressedKeys.Contains(Keys.Back))
        {
            Throttle = 0f;
        }

        IsBoosting = pressedKeys.Contains(Keys.Space);
        float targetSpeed = Throttle * MaxCruiseSpeedLyPerSec * (IsBoosting ? BoostMultiplier : 1f);
        CurrentSpeed = float.Lerp(CurrentSpeed, targetSpeed, Math.Clamp(deltaSeconds * 6f, 0f, 1f));
        Velocity = Forward * CurrentSpeed;
        Position += Velocity * deltaSeconds;

        ApplyChaseCamera(camera);
    }

    private void ApplyChaseCamera(Camera3D camera)
    {
        Vector3 forward = Forward;
        Vector3 up = Up;
        Vector3 chaseEye = Position - forward * 1.35f + up * 0.34f;
        Vector3 lookForward = Vector3.Normalize(forward - up * 0.08f);
        camera.SetCustomPose(chaseEye, lookForward, up);
    }
}
