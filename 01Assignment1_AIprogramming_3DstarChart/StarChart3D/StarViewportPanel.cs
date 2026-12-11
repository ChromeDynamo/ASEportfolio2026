using System.ComponentModel;
using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Numerics;
using Timer = System.Windows.Forms.Timer;

namespace StarChart3D;

/// <summary>
/// Double-buffered 3D viewport control that projects and renders stars from a <see cref="StarCollection"/>,
/// supports mouse/keyboard navigation, and drives smooth 3D flight animations.
/// </summary>
public sealed class StarViewportPanel : Panel
{
    private const int MaxLabelsPerFrame = 85;
    private const float RouteCaptureRadiusLy = 2.5f;
    private const float WaypointArrivalRadiusLy = 1.6f;
    private const float ProximitySystemRadiusLy = 2.2f;

    private StarCollection? _starCollection;
    private Star? _currentStar;
    private Star? _compassTargetStar;
    private IReadOnlyList<Star>? _plannedRoute;
    private bool _routeGuidanceLocked;
    private int _routeGuidanceWaypointIndex = -1;
    private float _routeCaptureCooldownSeconds;
    private float _proximityScanCooldownSeconds;
    private bool _properNamesOnly;
    private bool _showStarNames = true;
    private bool _showSpaceDust = true;
    private bool _showSectorGrid = true;
    private bool _showOverlays = true;
    private readonly StarRenderCache _renderCache = new();
    private readonly List<ProjectedStar> _projectedBuffer = new(2048);
    private readonly List<ProjectedStar> _dimStarsBuffer = new(8192);
    private readonly List<ProjectedStar> _brightStarsBuffer = new(1024);
    private readonly List<ProjectedStar> _labelCandidateBuffer = new(512);
    private readonly Dictionary<int, (SizeF Normal, SizeF Bold)> _labelSizeCache = new(1024);
    private readonly List<RectangleF> _placedLabelBounds = new(MaxLabelsPerFrame);
    private float _smoothedFps = 60f;

    private readonly StarFlightAnimator _animator = new();
    private readonly SpaceDustField _dustField = new();
    private readonly SectorGridRenderer _sectorGrid = new();
    private readonly ScannerRadarRenderer _scannerRadar = new();
    private readonly SpaceshipFlightController _shipController = new();
    private readonly SpaceshipModel3D _shipModel = new();
    private readonly HashSet<Keys> _pressedKeys = [];
    private readonly Timer _frameTimer;
    private readonly Stopwatch _frameClock = Stopwatch.StartNew();
    private double _lastFrameTimeSeconds;
    private Vector3 _lastCameraEyePosition;

    private Point _lastMousePosition;
    private Point _mouseDownPosition;
    private bool _isRotating;
    private bool _isPanning;

    // Cached GDI+ resources reused across 60 FPS repaints to avoid per-frame allocations.
    private readonly Font _labelFont = new("Segoe UI", 8.25f, FontStyle.Regular);
    private readonly Font _boldLabelFont = new("Segoe UI", 8.75f, FontStyle.Bold);
    private readonly Font _legendTitleFont = new("Segoe UI", 8.5f, FontStyle.Bold);
    private readonly Font _controlsFont = new("Consolas", 8f, FontStyle.Regular);
    private readonly Font _hudFont = new("Consolas", 9.5f, FontStyle.Regular);
    private readonly SolidBrush _coreBrush = new(Color.White);
    private readonly SolidBrush _haloBrush = new(Color.FromArgb(70, 180, 210, 255));
    private readonly SolidBrush _properBrush = new(Color.FromArgb(225, 225, 240, 255));
    private readonly SolidBrush _catalogueBrush = new(Color.FromArgb(165, 165, 195, 225));
    private readonly SolidBrush _highlightBrush = new(Color.FromArgb(255, 255, 230, 140));
    private readonly SolidBrush _overlayBgBrush = new(Color.FromArgb(150, 12, 16, 28));
    private readonly SolidBrush _overlayTextBrush = new(Color.FromArgb(220, 220, 235, 250));
    private readonly SolidBrush _hudBrush = new(Color.FromArgb(200, 170, 200, 240));
    private readonly Pen _overlayBorderPen = new(Color.FromArgb(90, 100, 130, 180));
    private readonly Pen _reticlePen = new(Color.FromArgb(200, 110, 220, 255), 1.4f);
    private readonly Pen _destReticlePen = new(Color.FromArgb(220, 255, 215, 95), 1.5f);
    private readonly Pen _originPen = new(Color.FromArgb(80, 100, 180, 255), 1f);
    private readonly Pen _trajectoryPen = new(Color.FromArgb(140, 120, 210, 255), 1.2f) { DashStyle = DashStyle.Dash };
    private readonly Pen _routePen = new(Color.FromArgb(200, 255, 195, 75), 1.8f);
    private readonly Pen _routeNodePen = new(Color.FromArgb(215, 255, 220, 110), 1.4f);

    /// <summary>
    /// Occurs when a flight animation completes and arrives at a destination star.
    /// </summary>
    public event EventHandler<Star>? FlightArrived;

    /// <summary>
    /// Occurs when the user clicks directly on a star in the 3D viewport.
    /// </summary>
    public event EventHandler<Star>? StarClicked;

    /// <summary>
    /// Occurs when 6-DOF spaceship flight mode is engaged or disengaged.
    /// </summary>
    public event EventHandler<bool>? FlightModeChanged;

    /// <summary>
    /// Occurs when spaceship route-contact guidance engages, advances waypoints, or disengages.
    /// </summary>
    public event EventHandler<string>? RouteGuidanceStatusChanged;

    /// <summary>
    /// Occurs when HUD/legend overlay visibility is toggled with the <c>H</c> key.
    /// </summary>
    public event EventHandler<bool>? OverlaysVisibilityChanged;

    /// <summary>
    /// Initializes a new instance of the <see cref="StarViewportPanel"/> class.
    /// </summary>
    public StarViewportPanel()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint |
            ControlStyles.UserPaint |
            ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw |
            ControlStyles.Selectable,
            true);

        TabStop = true;
        BackColor = Color.FromArgb(6, 8, 16);

        _lastFrameTimeSeconds = _frameClock.Elapsed.TotalSeconds;
        _lastCameraEyePosition = Camera.EyePosition;
        _frameTimer = new Timer { Interval = 16 };
        _frameTimer.Tick += OnFrameTimerTick;
        _frameTimer.Start();
    }

    /// <summary>
    /// Gets the active 3D camera used to project the star field.
    /// </summary>
    public Camera3D Camera { get; } = new();

    /// <summary>
    /// Gets or sets the star collection rendered by this viewport.
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public StarCollection? StarCollection
    {
        get => _starCollection;
        set
        {
            _starCollection = value;
            NotifyDatasetReloaded();
        }
    }

    /// <summary>
    /// Rebuilds precomputed star render metadata and clears label measurement caches after a dataset reload.
    /// </summary>
    public void NotifyDatasetReloaded()
    {
        _renderCache.Rebuild(_starCollection);
        _labelSizeCache.Clear();
        Invalidate();
    }

    /// <summary>
    /// Gets or sets the currently focused/occupied star highlighted in the 3D chart.
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Star? CurrentStar
    {
        get => _currentStar;
        set
        {
            _currentStar = value;
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets the planned multi-hop route highlighted in the 3D viewport.
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<Star>? PlannedRoute
    {
        get => _plannedRoute;
        set
        {
            _plannedRoute = value;
            _routeGuidanceLocked = false;
            _routeGuidanceWaypointIndex = -1;
            _routeCaptureCooldownSeconds = 0f;
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether stars without an explicit proper name are filtered out.
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ProperNamesOnly
    {
        get => _properNamesOnly;
        set
        {
            if (_properNamesOnly == value)
            {
                return;
            }
            _properNamesOnly = value;
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether star name labels are drawn in the 3D viewport.
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ShowStarNames
    {
        get => _showStarNames;
        set
        {
            if (_showStarNames == value)
            {
                return;
            }
            _showStarNames = value;
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether 3D ambient space-dust motion particles are rendered.
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ShowSpaceDust
    {
        get => _showSpaceDust;
        set
        {
            if (_showSpaceDust == value)
            {
                return;
            }
            _showSpaceDust = value;
            if (_showSpaceDust)
            {
                EnsureFrameTimerRunning();
            }
            else
            {
                UpdateTimerActivity();
            }
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether the 3D equatorial sector grid and distance rings are rendered.
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ShowSectorGrid
    {
        get => _showSectorGrid;
        set
        {
            if (_showSectorGrid == value)
            {
                return;
            }
            _showSectorGrid = value;
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether HUD legends, telemetry, and radar overlays are visible.
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool ShowOverlays
    {
        get => _showOverlays;
        set
        {
            if (_showOverlays == value)
            {
                return;
            }
            _showOverlays = value;
            OverlaysVisibilityChanged?.Invoke(this, _showOverlays);
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets an optional compass target star highlighted by an off-screen directional indicator.
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Star? CompassTargetStar
    {
        get => _compassTargetStar;
        set
        {
            _compassTargetStar = value;
            Invalidate();
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether 6-DOF Elite-style spaceship free-flight mode is active.
    /// </summary>
    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool FlightMode
    {
        get => _shipController.IsActive;
        set
        {
            if (_shipController.IsActive == value)
            {
                return;
            }

            if (value)
            {
                _animator.Cancel(Camera);
                _shipController.Engage(Camera);
                _routeGuidanceLocked = false;
                _routeGuidanceWaypointIndex = -1;
                EnsureFrameTimerRunning();
            }
            else
            {
                _routeGuidanceLocked = false;
                _routeGuidanceWaypointIndex = -1;
                _shipController.Disengage(Camera);
                _shipModel.ClearVfx();
                UpdateTimerActivity();
            }

            FlightModeChanged?.Invoke(this, _shipController.IsActive);
            Invalidate();
        }
    }

    /// <summary>
    /// Plays the introductory 3D approach animation toward the specified initial star system.
    /// </summary>
    /// <param name="initialStar">Initial star system (typically Sol).</param>
    public void PlayIntroAnimation(Star initialStar)
    {
        ArgumentNullException.ThrowIfNull(initialStar);
        _currentStar = initialStar;
        _animator.StartIntroApproach(initialStar, Camera);
        EnsureFrameTimerRunning();
        Invalidate();
    }

    /// <summary>
    /// Smoothly animates the 3D camera from its current target to <paramref name="destination"/>,
    /// optionally aligning the camera down the jump corridor for true autopilot camera takeover.
    /// </summary>
    /// <param name="destination">Destination star to travel to.</param>
    /// <param name="alignCameraToCorridor">If true, smoothly slews yaw/pitch/FOV along the flight corridor.</param>
    public void FlyToStar(Star destination, bool alignCameraToCorridor = false)
    {
        ArgumentNullException.ThrowIfNull(destination);
        if (_shipController.IsActive)
        {
            FlightMode = false;
        }
        float jumpDistance = Vector3.Distance(Camera.Target, destination.PositionLightYears);
        float duration = Math.Clamp(1.3f + jumpDistance * 0.038f, 1.4f, 3.8f);
        float arrivalDist = alignCameraToCorridor ? 7.0f : 8.5f;
        _animator.StartFlightToStar(destination, Camera, arrivalDist, duration, alignCameraToCorridor);
        EnsureFrameTimerRunning();
        Invalidate();
    }

    /// <summary>
    /// Engages spaceship route-guidance lock onto waypoint #1 of the active <see cref="PlannedRoute"/>.
    /// </summary>
    public void EngageSpaceshipRouteAutopilot()
    {
        if (_plannedRoute is null || _plannedRoute.Count < 2)
        {
            return;
        }

        if (!_shipController.IsActive)
        {
            FlightMode = true;
        }

        int startWpIndex = Vector3.Distance(_shipController.Position, _plannedRoute[0].PositionLightYears) > 2.5f ? 0 : 1;
        _routeGuidanceLocked = true;
        _routeGuidanceWaypointIndex = startWpIndex;
        _routeCaptureCooldownSeconds = 0f;
        RouteGuidanceStatusChanged?.Invoke(this, $"AUTO-PILOT LOCK -> {_plannedRoute[startWpIndex].DisplayName} (controls locked)");
        EnsureFrameTimerRunning();
        Invalidate();
    }

    /// <summary>
    /// Resets the camera back to its default Sol-centered view.
    /// </summary>
    public void ResetCamera()
    {
        if (_shipController.IsActive)
        {
            FlightMode = false;
        }
        _animator.Cancel(Camera);
        Camera.Reset();
        if (_currentStar is not null)
        {
            Camera.Target = _currentStar.PositionLightYears;
        }
        UpdateTimerActivity();
        Invalidate();
    }

    /// <summary>
    /// Handles a key press forwarded from the parent form or directly by the control.
    /// </summary>
    /// <param name="keyCode">Key code pressed.</param>
    /// <returns><c>true</c> if the key is mapped to a camera action; otherwise <c>false</c>.</returns>
    public bool HandleCameraKeyDown(Keys keyCode)
    {
        if (keyCode == Keys.F)
        {
            FlightMode = !FlightMode;
            return true;
        }

        if (keyCode == Keys.G)
        {
            ShowSectorGrid = !ShowSectorGrid;
            return true;
        }

        if (keyCode == Keys.H)
        {
            ShowOverlays = !ShowOverlays;
            return true;
        }

        if (keyCode == Keys.R)
        {
            ResetCamera();
            return true;
        }

        if (!IsCameraControlKey(keyCode))
        {
            return false;
        }

        _pressedKeys.Add(keyCode);
        EnsureFrameTimerRunning();
        return true;
    }

    /// <summary>
    /// Handles a key release forwarded from the parent form or directly by the control.
    /// </summary>
    /// <param name="keyCode">Key code released.</param>
    public void HandleCameraKeyUp(Keys keyCode)
    {
        _pressedKeys.Remove(keyCode);
        UpdateTimerActivity();
    }

    /// <inheritdoc />
    protected override bool IsInputKey(Keys keyData)
    {
        Keys key = keyData & Keys.KeyCode;
        return IsCameraControlKey(key) || base.IsInputKey(keyData);
    }

    /// <inheritdoc />
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        _lastMousePosition = e.Location;
        _mouseDownPosition = e.Location;

        bool shiftHeld = (ModifierKeys & Keys.Shift) == Keys.Shift;
        if (e.Button == MouseButtons.Right || e.Button == MouseButtons.Middle || (e.Button == MouseButtons.Left && shiftHeld))
        {
            _animator.Cancel(Camera);
            _isPanning = true;
            Cursor = Cursors.SizeAll;
        }
        else if (e.Button == MouseButtons.Left && !_animator.IsAnimating)
        {
            _isRotating = true;
            Cursor = Cursors.Hand;
        }
    }

    /// <inheritdoc />
    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        int dx = e.X - _lastMousePosition.X;
        int dy = e.Y - _lastMousePosition.Y;
        _lastMousePosition = e.Location;

        if (dx == 0 && dy == 0)
        {
            return;
        }

        if (_isRotating && !_animator.IsAnimating)
        {
            Camera.Rotate(-dx * 0.006f, dy * 0.006f);
            Invalidate();
        }
        else if (_isPanning)
        {
            float panScale = Camera.Distance * 0.0016f;
            Camera.Pan(-dx * panScale, dy * panScale);
            Invalidate();
        }
    }

    /// <inheritdoc />
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        bool wasClick = e.Button == MouseButtons.Left &&
                        _isRotating &&
                        !_animator.IsAnimating &&
                        Math.Abs(e.X - _mouseDownPosition.X) <= 4 &&
                        Math.Abs(e.Y - _mouseDownPosition.Y) <= 4;

        _isRotating = false;
        _isPanning = false;
        Cursor = Cursors.Default;

        if (wasClick)
        {
            Star? picked = PickStarAt(e.Location);
            if (picked is not null && !ReferenceEquals(picked, _currentStar))
            {
                StarClicked?.Invoke(this, picked);
                FlyToStar(picked);
            }
        }
    }

    /// <inheritdoc />
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (e.Delta == 0)
        {
            return;
        }

        float steps = e.Delta / 120f;
        if (_shipController.IsActive)
        {
            if (!_routeGuidanceLocked)
            {
                _shipController.AdjustThrottle(steps * 0.08f);
                Invalidate();
            }
            return;
        }

        float factor = MathF.Pow(0.88f, steps);
        Camera.ZoomByFactor(factor);
        Invalidate();
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (HandleCameraKeyDown(e.KeyCode))
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            return;
        }
        base.OnKeyDown(e);
    }

    /// <inheritdoc />
    protected override void OnKeyUp(KeyEventArgs e)
    {
        HandleCameraKeyUp(e.KeyCode);
        base.OnKeyUp(e);
    }

    /// <inheritdoc />
    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        _pressedKeys.Clear();
        UpdateTimerActivity();
    }

    /// <inheritdoc />
    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        Graphics g = e.Graphics;
        g.CompositingQuality = CompositingQuality.HighSpeed;
        g.PixelOffsetMode = PixelOffsetMode.HighSpeed;
        g.SmoothingMode = SmoothingMode.None;
        g.Clear(BackColor);

        if (_starCollection is null || Width <= 0 || Height <= 0)
        {
            return;
        }

        BuildProjectedStars();

        // Fast pass: draw distant dim stars (radius <= 1.55 px) as unaliased pixel squares without sorting.
        foreach (ProjectedStar item in _dimStarsBuffer)
        {
            float r = item.Radius;
            float d = r * 2f;
            _coreBrush.Color = item.Color;
            g.FillRectangle(_coreBrush, item.Screen.X - r, item.Screen.Y - r, d, d);
        }

        // Anti-aliased pass for sector grid, routes, bright stars/halos, spaceship, and dust.
        g.SmoothingMode = SmoothingMode.AntiAlias;

        if (_showSectorGrid)
        {
            _sectorGrid.Render(g, Camera, Width, Height);
        }

        DrawOriginCrosshair(g);

        // Sort only nearby/bright stars far-to-near instead of sorting all 10,000+ stars every frame.
        _brightStarsBuffer.Sort((a, b) => b.Depth.CompareTo(a.Depth));

        DrawPlannedRoute(g);
        DrawFlightTrajectory(g);

        foreach (ProjectedStar item in _brightStarsBuffer)
        {
            float r = item.Radius;
            if (r >= 2.2f)
            {
                float haloRadius = r * 2.1f;
                _haloBrush.Color = Color.FromArgb(Math.Min(75, item.Color.A / 3), item.Color.R, item.Color.G, item.Color.B);
                g.FillEllipse(
                    _haloBrush,
                    item.Screen.X - haloRadius,
                    item.Screen.Y - haloRadius,
                    haloRadius * 2f,
                    haloRadius * 2f);
            }

            _coreBrush.Color = item.Color;
            g.FillEllipse(
                _coreBrush,
                item.Screen.X - r,
                item.Screen.Y - r,
                r * 2f,
                r * 2f);
        }

        DrawCurrentStarReticle(g);

        if (_showSpaceDust)
        {
            Vector3 dustVelocity = _shipController.IsActive
                ? _shipController.Velocity
                : _animator.CurrentVelocityLightYearsPerSec;
            _dustField.Render(g, Camera, Width, Height, dustVelocity);
        }

        if (_shipController.IsActive)
        {
            _shipModel.Render(g, _shipController, Camera, Width, Height, (float)_frameClock.Elapsed.TotalSeconds);
            if (_showOverlays)
            {
                DrawFlightHud(g);
            }
        }

        if (_showStarNames)
        {
            DrawStarLabels(g);
        }

        if (_showOverlays)
        {
            Star? targetStar = ResolveActiveCompassTarget();
            if (targetStar is not null)
            {
                DrawOffScreenTargetArrow(g, targetStar);
            }

            Vector3 radarOrigin = _shipController.IsActive ? _shipController.Position : Camera.Target;
            _scannerRadar.Render(g, Camera, _renderCache, _properNamesOnly, radarOrigin, targetStar ?? _currentStar, Width, Height);
            DrawSpectralLegend(g);
            DrawControlsLegend(g);
            DrawHudOverlay(g, _projectedBuffer.Count);
        }
        else
        {
            g.DrawString("HUD hidden (Press H to restore)", _controlsFont, _hudBrush, 14f, Height - 26f);
        }
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _frameTimer.Stop();
            _frameTimer.Tick -= OnFrameTimerTick;
            _frameTimer.Dispose();

            _labelFont.Dispose();
            _boldLabelFont.Dispose();
            _legendTitleFont.Dispose();
            _controlsFont.Dispose();
            _hudFont.Dispose();
            _coreBrush.Dispose();
            _haloBrush.Dispose();
            _properBrush.Dispose();
            _catalogueBrush.Dispose();
            _highlightBrush.Dispose();
            _overlayBgBrush.Dispose();
            _overlayTextBrush.Dispose();
            _hudBrush.Dispose();
            _overlayBorderPen.Dispose();
            _reticlePen.Dispose();
            _destReticlePen.Dispose();
            _originPen.Dispose();
            _trajectoryPen.Dispose();
            _routePen.Dispose();
            _routeNodePen.Dispose();
            _sectorGrid.DisposeResources();
            _scannerRadar.DisposeResources();
            _shipModel.DisposeResources();
        }
        base.Dispose(disposing);
    }

    private void EnsureFrameTimerRunning()
    {
        if (!_frameTimer.Enabled)
        {
            _lastFrameTimeSeconds = _frameClock.Elapsed.TotalSeconds;
            _frameTimer.Start();
        }
    }

    private void UpdateTimerActivity()
    {
        if (!_shipController.IsActive && !_showSpaceDust && !_animator.IsAnimating && _pressedKeys.Count == 0 && _frameTimer.Enabled)
        {
            _frameTimer.Stop();
        }
    }

    private void OnFrameTimerTick(object? sender, EventArgs e)
    {
        double now = _frameClock.Elapsed.TotalSeconds;
        float deltaSeconds = (float)Math.Clamp(now - _lastFrameTimeSeconds, 0.001, 0.1);
        _lastFrameTimeSeconds = now;
        float instantFps = 1f / Math.Max(deltaSeconds, 0.001f);
        _smoothedFps = _smoothedFps * 0.9f + instantFps * 0.1f;

        bool changed = false;

        if (_shipController.IsActive)
        {
            UpdateFlightWithRouteGuidance(deltaSeconds);
            _shipModel.UpdateVfx(deltaSeconds, _shipController);
            changed = true;
        }
        else
        {
            _shipModel.UpdateVfx(deltaSeconds, _shipController);
            if (_animator.IsAnimating)
            {
                bool arrived = _animator.Update(deltaSeconds, Camera);
                changed = true;
                if (arrived && _animator.DestinationStar is { } dest)
                {
                    _currentStar = dest;
                    FlightArrived?.Invoke(this, dest);
                }
            }

            if (_pressedKeys.Count > 0)
            {
                changed |= ApplyKeyboardMovement();
            }
        }

        Vector3 currentEye = Camera.EyePosition;
        Vector3 eyeDelta = currentEye - _lastCameraEyePosition;
        _lastCameraEyePosition = currentEye;

        if (_showSpaceDust)
        {
            _dustField.Update(deltaSeconds, Camera, eyeDelta);
            changed = true;
        }

        UpdateTimerActivity();

        if (changed)
        {
            Invalidate();
        }
    }

    private bool ApplyKeyboardMovement()
    {
        const float rotateStep = 0.032f;
        float panStep = MathF.Max(0.12f, Camera.Distance * 0.022f);
        bool changed = false;

        if (!_animator.IsAnimating)
        {
            if (_pressedKeys.Contains(Keys.Left))  { Camera.Rotate(-rotateStep, 0f); changed = true; }
            if (_pressedKeys.Contains(Keys.Right)) { Camera.Rotate(rotateStep, 0f); changed = true; }
            if (_pressedKeys.Contains(Keys.Up))    { Camera.Rotate(0f, rotateStep); changed = true; }
            if (_pressedKeys.Contains(Keys.Down))  { Camera.Rotate(0f, -rotateStep); changed = true; }
        }

        bool panKey = _pressedKeys.Contains(Keys.A) || _pressedKeys.Contains(Keys.D) ||
                      _pressedKeys.Contains(Keys.W) || _pressedKeys.Contains(Keys.S) ||
                      _pressedKeys.Contains(Keys.Q) || _pressedKeys.Contains(Keys.E);
        if (panKey)
        {
            _animator.Cancel(Camera);
        }

        if (_pressedKeys.Contains(Keys.A)) { Camera.Pan(-panStep, 0f); changed = true; }
        if (_pressedKeys.Contains(Keys.D)) { Camera.Pan(panStep, 0f); changed = true; }
        if (_pressedKeys.Contains(Keys.W)) { Camera.Pan(0f, panStep); changed = true; }
        if (_pressedKeys.Contains(Keys.S)) { Camera.Pan(0f, -panStep); changed = true; }
        if (_pressedKeys.Contains(Keys.E)) { Camera.Pan(0f, 0f, panStep); changed = true; }
        if (_pressedKeys.Contains(Keys.Q)) { Camera.Pan(0f, 0f, -panStep); changed = true; }

        if (_pressedKeys.Contains(Keys.Oemplus) || _pressedKeys.Contains(Keys.Add) || _pressedKeys.Contains(Keys.PageUp))
        {
            Camera.ZoomByFactor(0.95f);
            changed = true;
        }

        if (_pressedKeys.Contains(Keys.OemMinus) || _pressedKeys.Contains(Keys.Subtract) || _pressedKeys.Contains(Keys.PageDown))
        {
            Camera.ZoomByFactor(1.052f);
            changed = true;
        }

        return changed;
    }

    private static bool IsCameraControlKey(Keys key) => key is
        Keys.Left or Keys.Right or Keys.Up or Keys.Down or
        Keys.W or Keys.A or Keys.S or Keys.D or Keys.Q or Keys.E or
        Keys.Oemplus or Keys.OemMinus or Keys.Add or Keys.Subtract or
        Keys.PageUp or Keys.PageDown or Keys.Space or Keys.X or Keys.Back;

    private void UpdateFlightWithRouteGuidance(float deltaSeconds)
    {
        if (_routeCaptureCooldownSeconds > 0f)
        {
            _routeCaptureCooldownSeconds = Math.Max(0f, _routeCaptureCooldownSeconds - deltaSeconds);
        }

        if (!_routeGuidanceLocked &&
            _routeCaptureCooldownSeconds <= 0f &&
            _plannedRoute is { Count: >= 2 } &&
            RoutePlanner.TryFindContactWaypoint(_plannedRoute, _shipController.Position, RouteCaptureRadiusLy, out int nextIdx, out _))
        {
            _routeGuidanceLocked = true;
            _routeGuidanceWaypointIndex = nextIdx;
            RouteGuidanceStatusChanged?.Invoke(this, $"Route contact! Auto-following -> {_plannedRoute[nextIdx].DisplayName} (controls locked)");
        }

        if (_routeGuidanceLocked &&
            _plannedRoute is not null &&
            _routeGuidanceWaypointIndex >= 0 &&
            _routeGuidanceWaypointIndex < _plannedRoute.Count)
        {
            // Manual spaceship controls are blocked while route guidance is locked.
            Star targetWp = _plannedRoute[_routeGuidanceWaypointIndex];
            float distToWp = Vector3.Distance(_shipController.Position, targetWp.PositionLightYears);

            if (distToWp <= WaypointArrivalRadiusLy)
            {
                _currentStar = targetWp;
                FlightArrived?.Invoke(this, targetWp);
                _routeGuidanceWaypointIndex++;

                if (_routeGuidanceWaypointIndex >= _plannedRoute.Count)
                {
                    _routeGuidanceLocked = false;
                    _routeCaptureCooldownSeconds = 3.0f;
                    _shipController.SteerToward(targetWp.PositionLightYears, deltaSeconds, 0.05f, false, Camera);
                    RouteGuidanceStatusChanged?.Invoke(this, $"Arrived at route destination: {targetWp.DisplayName}!");
                }
                else
                {
                    Star nextWp = _plannedRoute[_routeGuidanceWaypointIndex];
                    RouteGuidanceStatusChanged?.Invoke(this, $"Waypoint reached! Steering -> {nextWp.DisplayName} (controls locked)");
                    _shipController.SteerToward(nextWp.PositionLightYears, deltaSeconds, 0.85f, true, Camera);
                }
                return;
            }

            bool boost = distToWp > 7.0f;
            float throttle = distToWp > 4.0f ? 0.85f : 0.45f;
            _shipController.SteerToward(targetWp.PositionLightYears, deltaSeconds, throttle, boost, Camera);
            return;
        }

        _shipGuidanceCleanupIfNeeded();
        _shipController.Update(deltaSeconds, _pressedKeys, Camera);
        UpdateFreeFlightProximity(deltaSeconds);
    }

    private void UpdateFreeFlightProximity(float deltaSeconds)
    {
        _proximityScanCooldownSeconds -= deltaSeconds;
        if (_proximityScanCooldownSeconds > 0f)
        {
            return;
        }

        _proximityScanCooldownSeconds = 0.20f;
        ReadOnlySpan<StarRenderCache.Entry> entries = _renderCache.GetEntries(_properNamesOnly);
        float bestDistSq = ProximitySystemRadiusLy * ProximitySystemRadiusLy;
        Star? nearest = null;

        for (int i = 0; i < entries.Length; i++)
        {
            float distSq = Vector3.DistanceSquared(_shipController.Position, entries[i].PositionLy);
            if (distSq < bestDistSq)
            {
                bestDistSq = distSq;
                nearest = entries[i].Star;
            }
        }

        if (nearest is not null && !ReferenceEquals(nearest, _currentStar))
        {
            _currentStar = nearest;
            FlightArrived?.Invoke(this, nearest);
        }
    }

    private void _shipGuidanceCleanupIfNeeded()
    {
        if (_routeGuidanceLocked)
        {
            _routeGuidanceLocked = false;
            _routeGuidanceWaypointIndex = -1;
        }
    }

    private void BuildProjectedStars()
    {
        _projectedBuffer.Clear();
        _dimStarsBuffer.Clear();
        _brightStarsBuffer.Clear();

        ReadOnlySpan<StarRenderCache.Entry> entries = _renderCache.GetEntries(_properNamesOnly);
        if (entries.IsEmpty)
        {
            return;
        }

        Camera.GetBasis(out Vector3 eye, out Vector3 forward, out Vector3 right, out Vector3 up);

        float fovRadians = Camera.FieldOfViewDegrees * (MathF.PI / 180f);
        float focalLength = (Height * 0.5f) / MathF.Tan(fovRadians * 0.5f);
        float halfW = Width * 0.5f;
        float halfH = Height * 0.5f;
        float maxW = Width + 32f;
        float maxH = Height + 32f;

        for (int i = 0; i < entries.Length; i++)
        {
            ref readonly StarRenderCache.Entry entry = ref entries[i];
            Vector3 delta = entry.PositionLy - eye;
            float camZ = Vector3.Dot(delta, forward);
            if (camZ <= 0.1f)
            {
                continue;
            }

            float invZ = focalLength / camZ;
            float camX = Vector3.Dot(delta, right);
            float camY = Vector3.Dot(delta, up);

            float sx = halfW + camX * invZ;
            float sy = halfH - camY * invZ;

            if (sx < -32f || sx > maxW || sy < -32f || sy > maxH)
            {
                continue;
            }

            float perspective = Math.Clamp(26f / Math.Max(camZ, 3.5f), 0.5f, 1.9f);
            float radius = Math.Clamp(entry.IntrinsicRadius * perspective, 1.0f, 6.5f);
            int alpha = (int)Math.Clamp(255f - camZ * 0.25f - entry.AbsMagAlphaBias, 125f, 255f);
            Color color = Color.FromArgb(alpha, entry.BaseColor.R, entry.BaseColor.G, entry.BaseColor.B);

            var projected = new ProjectedStar(
                entry.Star,
                new PointF(sx, sy),
                camZ,
                radius,
                color,
                entry.LabelBasePriority - camZ);

            _projectedBuffer.Add(projected);
            if (radius > 1.55f)
            {
                _brightStarsBuffer.Add(projected);
            }
            else
            {
                _dimStarsBuffer.Add(projected);
            }
        }
    }

    private void DrawStarLabels(Graphics g)
    {
        _placedLabelBounds.Clear();
        _labelCandidateBuffer.Clear();

        float maxX = Width - 80f;
        float maxY = Height - 40f;

        for (int i = 0; i < _projectedBuffer.Count; i++)
        {
            ProjectedStar p = _projectedBuffer[i];
            if (p.Screen.X < 8f || p.Screen.X > maxX || p.Screen.Y < 8f || p.Screen.Y > maxY)
            {
                continue;
            }

            // Skip faint far-away catalogue stars from label sorting unless proper-named or close.
            if (p.Radius <= 1.35f && !p.Star.HasProperName && p.Depth > 45f)
            {
                continue;
            }

            _labelCandidateBuffer.Add(p);
        }

        _labelCandidateBuffer.Sort((a, b) =>
        {
            float pa = ReferenceEquals(a.Star, _currentStar) ? a.LabelScore + 200_000f : a.LabelScore;
            float pb = ReferenceEquals(b.Star, _currentStar) ? b.LabelScore + 200_000f : b.LabelScore;
            return pb.CompareTo(pa);
        });

        int drawn = 0;
        for (int i = 0; i < _labelCandidateBuffer.Count && drawn < MaxLabelsPerFrame; i++)
        {
            ProjectedStar item = _labelCandidateBuffer[i];
            bool isFocus = ReferenceEquals(item.Star, _currentStar) || item.Star.Id == 0;
            Font font = isFocus ? _boldLabelFont : _labelFont;
            string text = item.Star.DisplayName;
            SizeF size = MeasureLabelCached(g, item.Star.Id, text, isFocus, font);

            float lx = item.Screen.X + item.Radius + 4f;
            float ly = item.Screen.Y - size.Height * 0.5f;
            var rect = new RectangleF(lx - 2f, ly - 1f, size.Width + 4f, size.Height + 2f);

            if (OverlapsExistingLabel(rect))
            {
                continue;
            }

            Brush brush = isFocus
                ? _highlightBrush
                : (item.Star.HasProperName ? _properBrush : _catalogueBrush);

            g.DrawString(text, font, brush, lx, ly);
            _placedLabelBounds.Add(rect);
            drawn++;
        }
    }

    private SizeF MeasureLabelCached(Graphics g, int starId, string text, bool bold, Font font)
    {
        if (!_labelSizeCache.TryGetValue(starId, out (SizeF Normal, SizeF Bold) cached))
        {
            cached = (g.MeasureString(text, _labelFont), g.MeasureString(text, _boldLabelFont));
            _labelSizeCache[starId] = cached;
        }

        return bold ? cached.Bold : cached.Normal;
    }

    private void DrawCurrentStarReticle(Graphics g)
    {
        if (_currentStar is null ||
            !Camera.TryProject(_currentStar.PositionLightYears, Width, Height, out PointF p, out _))
        {
            return;
        }

        g.DrawEllipse(_reticlePen, p.X - 11f, p.Y - 11f, 22f, 22f);
    }

    private void DrawPlannedRoute(Graphics g)
    {
        if (_plannedRoute is null || _plannedRoute.Count < 2)
        {
            return;
        }

        PointF? previous = null;
        for (int i = 0; i < _plannedRoute.Count; i++)
        {
            Star waypoint = _plannedRoute[i];
            if (Camera.TryProject(waypoint.PositionLightYears, Width, Height, out PointF current, out _))
            {
                if (previous.HasValue)
                {
                    g.DrawLine(_routePen, previous.Value, current);
                }

                float radius = i == _plannedRoute.Count - 1 ? 10f : 7f;
                g.DrawEllipse(_routeNodePen, current.X - radius, current.Y - radius, radius * 2f, radius * 2f);
                if (i > 0)
                {
                    string label = i == _plannedRoute.Count - 1
                        ? $"#{i}: {waypoint.DisplayName}"
                        : $"#{i}";
                    g.DrawString(label, _labelFont, _highlightBrush, current.X + radius + 3f, current.Y - 7f);
                }
                previous = current;
            }
            else
            {
                previous = null;
            }
        }
    }

    private void DrawFlightTrajectory(Graphics g)
    {
        if (!_animator.IsAnimating || _animator.DestinationStar is not { } dest)
        {
            return;
        }

        if (Camera.TryProject(dest.PositionLightYears, Width, Height, out PointF destScreen, out _))
        {
            g.DrawEllipse(_destReticlePen, destScreen.X - 13f, destScreen.Y - 13f, 26f, 26f);

            if (_currentStar is not null &&
                !ReferenceEquals(_currentStar, dest) &&
                Camera.TryProject(_currentStar.PositionLightYears, Width, Height, out PointF originScreen, out _))
            {
                g.DrawLine(_trajectoryPen, originScreen, destScreen);
            }
        }
    }

    private Star? PickStarAt(Point location)
    {
        const float maxPickRadiusSq = 14f * 14f;
        Star? best = null;
        float bestScore = float.MaxValue;

        foreach (ProjectedStar item in _projectedBuffer)
        {
            float dx = item.Screen.X - location.X;
            float dy = item.Screen.Y - location.Y;
            float distSq = dx * dx + dy * dy;
            if (distSq <= maxPickRadiusSq)
            {
                // Prefer stars closest to the cursor, using camera depth as tiebreaker.
                float score = distSq + item.Depth * 0.01f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = item.Star;
                }
            }
        }

        return best;
    }

    private bool OverlapsExistingLabel(RectangleF candidate)
    {
        foreach (RectangleF existing in _placedLabelBounds)
        {
            if (existing.IntersectsWith(candidate))
            {
                return true;
            }
        }
        return false;
    }

    private void DrawSpectralLegend(Graphics g)
    {
        const float boxX = 12f;
        const float boxY = 12f;
        const float rowHeight = 18f;
        float boxWidth = 178f;
        float boxHeight = 26f + SpectralColorMapper.LegendEntries.Count * rowHeight;

        g.FillRectangle(_overlayBgBrush, boxX, boxY, boxWidth, boxHeight);
        g.DrawRectangle(_overlayBorderPen, boxX, boxY, boxWidth, boxHeight);
        g.DrawString("Spectral Classes", _legendTitleFont, _overlayTextBrush, boxX + 8f, boxY + 6f);

        float y = boxY + 25f;
        foreach ((_, string label, Color color) in SpectralColorMapper.LegendEntries)
        {
            _coreBrush.Color = color;
            g.FillEllipse(_coreBrush, boxX + 10f, y + 3f, 9f, 9f);
            g.DrawString(label, _labelFont, _overlayTextBrush, boxX + 25f, y);
            y += rowHeight;
        }
    }

    private void DrawControlsLegend(Graphics g)
    {
        const float boxWidth = 250f;
        const float boxHeight = 104f;
        float boxX = Width - boxWidth - 12f;
        float boxY = Height - boxHeight - 12f;
        if (boxX < 220f || boxY < 100f)
        {
            return;
        }

        g.FillRectangle(_overlayBgBrush, boxX, boxY, boxWidth, boxHeight);
        g.DrawRectangle(_overlayBorderPen, boxX, boxY, boxWidth, boxHeight);
        g.DrawString(
            _shipController.IsActive ? "Flight Controls (6-DOF)" : "Controls (Mouse / Keyboard)",
            _legendTitleFont,
            _overlayTextBrush,
            boxX + 8f,
            boxY + 6f);
        g.DrawString(
            _shipController.IsActive
                ? "Pitch/Yaw: WASD / Arrows | Roll: Q/E\n" +
                  "Throttle : Wheel / +/-   | Boost: Space\n" +
                  "Stop: X  | Grid: G | HUD: H\n" +
                  "Exit Flight: F / R"
                : "Scan : Left-Drag / Arrow Keys\n" +
                  "Pan  : Right-Drag / WASD + Q/E\n" +
                  "Zoom : Wheel / +- | Grid: G | HUD: H\n" +
                  "Flight: F | Reset: R",
            _controlsFont,
            _overlayTextBrush,
            boxX + 8f,
            boxY + 26f);
    }

    private Star? ResolveActiveCompassTarget()
    {
        if (_routeGuidanceLocked &&
            _plannedRoute is not null &&
            _routeGuidanceWaypointIndex >= 0 &&
            _routeGuidanceWaypointIndex < _plannedRoute.Count)
        {
            return _plannedRoute[_routeGuidanceWaypointIndex];
        }

        if (_animator.IsAnimating && _animator.DestinationStar is not null)
        {
            return _animator.DestinationStar;
        }

        if (_compassTargetStar is not null)
        {
            return _compassTargetStar;
        }

        return _plannedRoute is { Count: >= 2 } ? _plannedRoute[^1] : null;
    }

    private void DrawOffScreenTargetArrow(Graphics g, Star target)
    {
        Camera.GetBasis(out Vector3 eye, out Vector3 forward, out Vector3 right, out Vector3 up);
        Vector3 delta = target.PositionLightYears - eye;
        float distLy = delta.Length();
        if (distLy < 0.2f)
        {
            return;
        }

        float camZ = Vector3.Dot(delta, forward);
        float camX = Vector3.Dot(delta, right);
        float camY = Vector3.Dot(delta, up);

        float fovRadians = Camera.FieldOfViewDegrees * (MathF.PI / 180f);
        float focalLength = (Height * 0.5f) / MathF.Tan(fovRadians * 0.5f);

        // If on-screen in front of camera, no off-screen compass arrow needed.
        if (camZ > 0.1f)
        {
            float sx = Width * 0.5f + (camX / camZ) * focalLength;
            float sy = Height * 0.5f - (camY / camZ) * focalLength;
            if (sx >= 24f && sx <= Width - 24f && sy >= 24f && sy <= Height - 24f)
            {
                return;
            }
        }

        // Direction in camera view plane (works even when target is directly behind camera)
        Vector2 dir2D = new(camX, -camY);
        if (dir2D.LengthSquared() < 1e-5f)
        {
            dir2D = new Vector2(0f, -1f);
        }
        else
        {
            dir2D = Vector2.Normalize(dir2D);
        }

        float padX = Width * 0.5f - 36f;
        float padY = Height * 0.5f - 44f;
        float scaleX = Math.Abs(dir2D.X) > 1e-4f ? padX / Math.Abs(dir2D.X) : float.MaxValue;
        float scaleY = Math.Abs(dir2D.Y) > 1e-4f ? padY / Math.Abs(dir2D.Y) : float.MaxValue;
        float t = Math.Min(scaleX, scaleY);

        PointF tip = new(Width * 0.5f + dir2D.X * t, Height * 0.5f + dir2D.Y * t);
        Vector2 perp = new(-dir2D.Y, dir2D.X);
        PointF leftWing = new(tip.X - dir2D.X * 14f + perp.X * 7f, tip.Y - dir2D.Y * 14f + perp.Y * 7f);
        PointF rightWing = new(tip.X - dir2D.X * 14f - perp.X * 7f, tip.Y - dir2D.Y * 14f - perp.Y * 7f);

        _coreBrush.Color = Color.FromArgb(225, 255, 212, 95);
        g.FillPolygon(_coreBrush, [tip, leftWing, rightWing]);

        string label = $"{target.DisplayName} ({distLy:F1} ly)";
        float labelX = Math.Clamp(tip.X - 55f, 16f, Width - 160f);
        float labelY = tip.Y > Height * 0.5f ? tip.Y - 26f : tip.Y + 10f;
        g.DrawString(label, _controlsFont, _highlightBrush, labelX, labelY);
    }

    private void DrawFlightHud(Graphics g)
    {
        float cx = Width * 0.5f;
        float cy = Height * 0.5f;

        // Forward aiming reticle
        g.DrawEllipse(_reticlePen, cx - 18f, cy - 18f, 36f, 36f);
        g.DrawLine(_originPen, cx - 28f, cy, cx - 12f, cy);
        g.DrawLine(_originPen, cx + 12f, cy, cx + 28f, cy);
        g.DrawLine(_originPen, cx, cy - 28f, cx, cy - 12f);

        // Throttle & speed bar at top-center
        const float barWidth = 220f;
        const float barHeight = 46f;
        float barX = cx - barWidth * 0.5f;
        const float barY = 12f;

        g.FillRectangle(_overlayBgBrush, barX, barY, barWidth, barHeight);
        g.DrawRectangle(_overlayBorderPen, barX, barY, barWidth, barHeight);

        string boostTag = _routeGuidanceLocked
            ? " [ROUTE LOCK]"
            : (_shipController.IsBoosting ? " [BOOST]" : string.Empty);
        g.DrawString(
            $"SPEED: {_shipController.CurrentSpeed:F1} ly/s{boostTag}",
            _legendTitleFont,
            (_shipController.IsBoosting || _routeGuidanceLocked) ? _highlightBrush : _overlayTextBrush,
            barX + 10f,
            barY + 6f);

        float fillW = (barWidth - 20f) * _shipController.Throttle;
        g.DrawRectangle(_overlayBorderPen, barX + 10f, barY + 27f, barWidth - 20f, 10f);
        _coreBrush.Color = _shipController.IsBoosting
            ? Color.FromArgb(220, 255, 190, 90)
            : Color.FromArgb(200, 95, 215, 255);
        if (fillW > 1f)
        {
            g.FillRectangle(_coreBrush, barX + 11f, barY + 28f, fillW, 8f);
        }

        if (_plannedRoute is { Count: >= 2 })
        {
            string navMsg = _routeGuidanceLocked && _routeGuidanceWaypointIndex >= 0 && _routeGuidanceWaypointIndex < _plannedRoute.Count
                ? $"ROUTE LOCK -> #{_routeGuidanceWaypointIndex}: {_plannedRoute[_routeGuidanceWaypointIndex].DisplayName} " +
                  $"({Vector3.Distance(_shipController.Position, _plannedRoute[_routeGuidanceWaypointIndex].PositionLightYears):F1} ly)  [Controls Locked — Clear or F to abort]"
                : "ROUTE ACTIVE — Fly within 2.5 ly of route corridor to auto-follow";
            g.DrawString(navMsg, _controlsFont, _highlightBrush, cx - 260f, barY + barHeight + 6f);
        }
    }

    private void DrawOriginCrosshair(Graphics g)
    {
        if (!Camera.TryProject(Vector3.Zero, Width, Height, out PointF originScreen, out _))
        {
            return;
        }

        g.DrawLine(_originPen, originScreen.X - 10f, originScreen.Y, originScreen.X + 10f, originScreen.Y);
        g.DrawLine(_originPen, originScreen.X, originScreen.Y - 10f, originScreen.X, originScreen.Y + 10f);
    }

    private void DrawHudOverlay(Graphics g, int visibleCount)
    {
        string filterMode = _properNamesOnly ? "Proper Names Only" : "All Stars";
        int totalInMode = _properNamesOnly ? _starCollection?.ProperNamedCount ?? 0 : _starCollection?.Count ?? 0;
        string flightState = _shipController.IsActive
            ? $"   |   FLIGHT MODE ({_shipController.CurrentSpeed:F1} ly/s)"
            : (_animator.IsAnimating && _animator.DestinationStar is not null
                ? $"   |   Approaching {_animator.DestinationStar.DisplayName} ({_animator.Progress * 100f:F0}%)"
                : string.Empty);
        string hud =
            $"Visible: {visibleCount:N0} / {totalInMode:N0} ({filterMode})   |   " +
            $"Cam Dist: {Camera.Distance:F1} ly   |   System: {_currentStar?.DisplayName ?? "Free"}   |   {_smoothedFps:F0} FPS{flightState}";
        g.DrawString(hud, _hudFont, _hudBrush, 14f, Height - 28f);
    }

    private readonly record struct ProjectedStar(
        Star Star,
        PointF Screen,
        float Depth,
        float Radius,
        Color Color,
        float LabelScore);
}
