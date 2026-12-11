using System.Numerics;

namespace StarChart3D;

/// <summary>
/// Manages 6-DOF quaternion-based spaceship flight physics, throttle/boost controls,
/// dynamic boost FOV/chase-camera lag, and route-guidance autopilot steering.
/// </summary>
public sealed class SpaceshipFlightController
{
    private const float MaxCruiseSpeedLyPerSec = 16.0f;
    private const float BoostMultiplier = 2.8f;
    private const float TurnRateRadPerSec = 1.65f;
    private const float RollRateRadPerSec = 2.15f;
    private const float ThrottleStepPerSec = 0.55f;

    private float _visualBankLag;
    private float _smoothedFov = 60f;
    private float _smoothedChaseDist = 1.42f;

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
    /// Gets the current smoothed lateral banking input used for subtle chase-camera lean VFX.
    /// </summary>
    public float VisualRollInput => _visualBankLag;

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
    public void Engage(Camera3D camera)
    {
        ArgumentNullException.ThrowIfNull(camera);

        camera.GetBasis(out Vector3 eye, out Vector3 forward, out Vector3 right, out Vector3 up);
        Position = eye + forward * 1.42f - up * 0.24f;

        Vector3 left = -right;
        var basis = new Matrix4x4(
            forward.X, forward.Y, forward.Z, 0f,
            left.X,    left.Y,    left.Z,    0f,
            up.X,      up.Y,      up.Z,      0f,
            0f,        0f,        0f,        1f);

        Orientation = Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(basis));
        Throttle = 0.25f;
        IsBoosting = false;
        _visualBankLag = 0f;
        _smoothedFov = 60f;
        _smoothedChaseDist = 1.42f;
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
        _visualBankLag = 0f;
        camera.FieldOfViewDegrees = 60f;
        camera.ClearCustomPose();
        camera.Target = Position + Forward * 4.0f;
    }

    /// <summary>
    /// Adjusts ship throttle by <paramref name="delta"/> clamped to [0, 1].
    /// </summary>
    public void AdjustThrottle(float delta)
    {
        Throttle = Math.Clamp(Throttle + delta, 0f, 1f);
    }

    /// <summary>
    /// Smoothly aligns the ship's nose toward a 3D target point and sets speed for autopilot guidance.
    /// </summary>
    public void SteerToward(Vector3 targetWorldPos, float deltaSeconds, float desiredThrottle, bool boost, Camera3D camera)
    {
        if (!IsActive || deltaSeconds <= 0f)
        {
            return;
        }

        Vector3 toTarget = targetWorldPos - Position;
        float dist = toTarget.Length();
        if (dist > 1e-4f)
        {
            Vector3 desiredForward = toTarget / dist;
            Vector3 currentForward = Forward;
            float dot = Math.Clamp(Vector3.Dot(currentForward, desiredForward), -1f, 1f);

            if (dot < 0.9999f)
            {
                Vector3 axis = Vector3.Cross(currentForward, desiredForward);
                if (axis.LengthSquared() < 1e-8f)
                {
                    axis = Up;
                }
                else
                {
                    axis = Vector3.Normalize(axis);
                }

                float angle = MathF.Acos(dot);
                float maxStep = TurnRateRadPerSec * 1.45f * deltaSeconds;
                float step = Math.Min(angle, maxStep);
                Quaternion turn = Quaternion.CreateFromAxisAngle(axis, step);
                Orientation = Quaternion.Normalize(turn * Orientation);

                // Subtle bank hint into horizontal turns
                float bankHint = Math.Clamp(Vector3.Dot(Right, desiredForward) * 1.8f, -1f, 1f);
                _visualBankLag = float.Lerp(_visualBankLag, bankHint, Math.Clamp(deltaSeconds * 5f, 0f, 1f));
            }
            else
            {
                _visualBankLag = float.Lerp(_visualBankLag, 0f, Math.Clamp(deltaSeconds * 5f, 0f, 1f));
            }
        }

        Throttle = Math.Clamp(desiredThrottle, 0f, 1f);
        IsBoosting = boost;
        AdvanceKinematics(deltaSeconds, camera);
    }

    /// <summary>
    /// Advances manual flight rotation, throttle, position, and chase camera for the current frame.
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
            Quaternion deltaRot =
                Quaternion.CreateFromAxisAngle(Vector3.UnitZ, yawInput * TurnRateRadPerSec * deltaSeconds) *
                Quaternion.CreateFromAxisAngle(-Vector3.UnitY, pitchInput * TurnRateRadPerSec * deltaSeconds) *
                Quaternion.CreateFromAxisAngle(Vector3.UnitX, rollInput * RollRateRadPerSec * deltaSeconds);

            Orientation = Quaternion.Normalize(Orientation * deltaRot);
        }

        float desiredBank = (yawInput * -0.45f) + (rollInput * 0.65f);
        _visualBankLag = float.Lerp(_visualBankLag, desiredBank, Math.Clamp(deltaSeconds * 6f, 0f, 1f));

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
        AdvanceKinematics(deltaSeconds, camera);
    }

    private void AdvanceKinematics(float deltaSeconds, Camera3D camera)
    {
        float targetSpeed = Throttle * MaxCruiseSpeedLyPerSec * (IsBoosting ? BoostMultiplier : 1f);
        CurrentSpeed = float.Lerp(CurrentSpeed, targetSpeed, Math.Clamp(deltaSeconds * 6f, 0f, 1f));
        Velocity = Forward * CurrentSpeed;
        Position += Velocity * deltaSeconds;

        float targetFov = IsBoosting ? 69f : (60f + Throttle * 3.5f);
        float targetChaseDist = IsBoosting ? 1.62f : (1.36f + Throttle * 0.14f);
        _smoothedFov = float.Lerp(_smoothedFov, targetFov, Math.Clamp(deltaSeconds * 6f, 0f, 1f));
        _smoothedChaseDist = float.Lerp(_smoothedChaseDist, targetChaseDist, Math.Clamp(deltaSeconds * 6f, 0f, 1f));
        camera.FieldOfViewDegrees = _smoothedFov;

        ApplyChaseCamera(camera);
    }

    private void ApplyChaseCamera(Camera3D camera)
    {
        Vector3 forward = Forward;
        Vector3 up = Up;
        Vector3 right = Right;

        Vector3 bankedUp = Vector3.Normalize(up + right * (_visualBankLag * 0.14f));
        Vector3 chaseEye = Position - forward * _smoothedChaseDist + bankedUp * 0.34f;
        Vector3 lookForward = Vector3.Normalize(forward - bankedUp * 0.08f);
        camera.SetCustomPose(chaseEye, lookForward, bankedUp);
    }
}
