namespace StarChart3D;

/// <summary>
/// Main window for the 3D Star Chart and Space Simulation application, featuring a dark aerospace
/// command bar, owner-drawn local navigation list, stellar telemetry card, A* route planner, and 3D viewport.
/// </summary>
public class MainForm : Form
{
    private static readonly Color BgDeep = Color.FromArgb(7, 10, 18);
    private static readonly Color BgPanel = Color.FromArgb(13, 18, 30);
    private static readonly Color BgCard = Color.FromArgb(18, 26, 42);
    private static readonly Color BorderSubtle = Color.FromArgb(38, 54, 84);
    private static readonly Color AccentCyan = Color.FromArgb(115, 220, 255);
    private static readonly Color AccentGold = Color.FromArgb(255, 212, 110);

    private readonly StarCollection _starCollection;
    private readonly Panel _topBar;
    private readonly Label _statusLabel;
    private readonly Label _datasetLabel;
    private readonly ComboBox _datasetComboBox;
    private readonly CheckBox _properNamesOnlyCheckBox;
    private readonly CheckBox _showNamesCheckBox;
    private readonly CheckBox _showDustCheckBox;
    private readonly CheckBox _showGridCheckBox;
    private readonly CheckBox _showHudCheckBox;
    private readonly CheckBox _flightModeCheckBox;
    private readonly Button _replayIntroButton;
    private readonly Button _resetViewButton;

    private readonly Panel _navPanel;
    private readonly Panel _telemetryCard;
    private readonly Label _currentSystemHeaderLabel;
    private readonly Label _currentSystemDetailsLabel;
    private readonly Label _localStarsTitleLabel;
    private readonly ListView _localStarsListView;
    private readonly Panel _routePlannerCard;
    private readonly TextBox _searchTextBox;
    private readonly NumericUpDown _jumpRangeInput;
    private readonly Button _goToStarButton;
    private readonly Button _planRouteButton;
    private readonly Button _reverseRouteButton;
    private readonly Button _autopilotButton;
    private readonly Button _clearRouteButton;
    private readonly Label _routeStatusLabel;
    private readonly Button _returnToSolButton;
    private readonly StarViewportPanel _viewport;

    private readonly Queue<Star> _autopilotQueue = new();
    private PlannedRouteResult? _activePlannedRoute;
    private Star? _currentStar;
    private string _activeDatasetName = "hyg_stars.csv";

    /// <summary>
    /// Initializes a new instance of the <see cref="MainForm"/> class and loads the star catalogue.
    /// </summary>
    public MainForm()
    {
        Text = "3D Star Chart & Astrogation Suite — ASE Component 1";
        Size = new Size(1420, 840);
        MinimumSize = new Size(1120, 720);
        BackColor = BgDeep;
        ForeColor = Color.White;
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;

        _starCollection = new StarCollection();

        _viewport = new StarViewportPanel
        {
            Dock = DockStyle.Fill,
            StarCollection = _starCollection
        };

        _topBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 46,
            Padding = new Padding(12, 8, 12, 8),
            BackColor = BgPanel
        };
        _topBar.Paint += (_, e) =>
        {
            using var pen = new Pen(BorderSubtle);
            e.Graphics.DrawLine(pen, 0, _topBar.Height - 1, _topBar.Width, _topBar.Height - 1);
        };

        _statusLabel = new Label
        {
            Dock = DockStyle.Left,
            AutoSize = true,
            Padding = new Padding(0, 5, 14, 0),
            ForeColor = Color.FromArgb(175, 200, 232),
            Font = new Font("Segoe UI", 9.25f, FontStyle.Regular)
        };

        _resetViewButton = CreateCommandButton("Reset (R)", 86, Color.FromArgb(28, 38, 58), BorderSubtle);
        _resetViewButton.Dock = DockStyle.Right;
        _resetViewButton.Click += (_, _) =>
        {
            _autopilotQueue.Clear();
            _viewport.ResetCamera();
            _viewport.Focus();
        };

        _replayIntroButton = CreateCommandButton("Intro", 64, Color.FromArgb(28, 38, 58), BorderSubtle);
        _replayIntroButton.Dock = DockStyle.Right;
        _replayIntroButton.Click += (_, _) =>
        {
            _autopilotQueue.Clear();
            Star? initial = GetInitialStar();
            if (initial is not null)
            {
                _viewport.PlayIntroAnimation(initial);
            }
            _viewport.Focus();
        };

        _flightModeCheckBox = new CheckBox
        {
            Dock = DockStyle.Right,
            Appearance = Appearance.Button,
            Width = 112,
            FlatStyle = FlatStyle.Flat,
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Color.FromArgb(20, 48, 72),
            ForeColor = AccentCyan,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Text = "Flight Mode (F)"
        };
        _flightModeCheckBox.FlatAppearance.BorderColor = Color.FromArgb(65, 145, 205);
        _flightModeCheckBox.FlatAppearance.CheckedBackColor = Color.FromArgb(22, 115, 150);
        _flightModeCheckBox.CheckedChanged += (_, _) =>
        {
            _viewport.FlightMode = _flightModeCheckBox.Checked;
            _viewport.Focus();
        };

        _showGridCheckBox = CreateTopToggle("Grid (G)", true, checkedState =>
        {
            _viewport.ShowSectorGrid = checkedState;
            _viewport.Focus();
        });

        _showHudCheckBox = CreateTopToggle("HUD (H)", true, checkedState =>
        {
            _viewport.ShowOverlays = checkedState;
            _viewport.Focus();
        });

        _showDustCheckBox = CreateTopToggle("Dust", true, checkedState =>
        {
            _viewport.ShowSpaceDust = checkedState;
            _viewport.Focus();
        });

        _showNamesCheckBox = CreateTopToggle("Names", true, checkedState =>
        {
            _viewport.ShowStarNames = checkedState;
            _viewport.Focus();
        });

        _properNamesOnlyCheckBox = CreateTopToggle("Proper Only", false, checkedState =>
        {
            _viewport.ProperNamesOnly = checkedState;
            UpdateStatusLabel();
            RefreshLocalStarsList();
            _viewport.Focus();
        });

        _datasetComboBox = new ComboBox
        {
            Dock = DockStyle.Right,
            Width = 134,
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor = BgCard,
            ForeColor = Color.WhiteSmoke,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9f)
        };

        _datasetLabel = new Label
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            Padding = new Padding(8, 5, 4, 0),
            ForeColor = AccentCyan,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Text = "Chart:"
        };

        _navPanel = new Panel
        {
            Dock = DockStyle.Right,
            Width = 396,
            Padding = new Padding(10),
            BackColor = BgPanel
        };
        _navPanel.Paint += (_, e) =>
        {
            using var pen = new Pen(BorderSubtle);
            e.Graphics.DrawLine(pen, 0, 0, 0, _navPanel.Height);
        };

        _telemetryCard = CreateCardPanel(DockStyle.Top, 148);
        _telemetryCard.Padding = new Padding(10, 8, 10, 10);

        var telemetryTag = new Label
        {
            Dock = DockStyle.Top,
            Height = 15,
            ForeColor = Color.FromArgb(120, 155, 200),
            Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
            Text = "ACTIVE STAR SYSTEM"
        };

        _currentSystemHeaderLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 26,
            ForeColor = AccentGold,
            Font = new Font("Segoe UI", 11f, FontStyle.Bold),
            Text = "Sol"
        };

        _currentSystemDetailsLabel = new Label
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(0, 4, 0, 0),
            ForeColor = Color.FromArgb(195, 214, 238),
            Font = new Font("Consolas", 8.5f),
            Text = "Spec: - | Temp: - | Lum: -"
        };

        _telemetryCard.Controls.Add(_currentSystemDetailsLabel);
        _telemetryCard.Controls.Add(_currentSystemHeaderLabel);
        _telemetryCard.Controls.Add(telemetryTag);

        _localStarsTitleLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 30,
            Padding = new Padding(2, 10, 0, 2),
            ForeColor = AccentCyan,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Text = "LOCAL STARS (8 NEAREST — CLICK TO FLY)"
        };

        _returnToSolButton = CreateCommandButton("Return to Sol", 36, Color.FromArgb(26, 44, 72), Color.FromArgb(65, 105, 165));
        _returnToSolButton.Dock = DockStyle.Bottom;
        _returnToSolButton.Font = new Font("Segoe UI", 9.25f, FontStyle.Bold);
        _returnToSolButton.Click += (_, _) =>
        {
            _autopilotQueue.Clear();
            Star? sol = GetInitialStar();
            if (sol is not null)
            {
                _viewport.FlyToStar(sol, alignCameraToCorridor: true);
            }
            _viewport.Focus();
        };

        _routePlannerCard = CreateCardPanel(DockStyle.Fill, 220);
        _routePlannerCard.Padding = new Padding(10, 8, 10, 10);

        var plannerHeader = new Label
        {
            Location = new Point(10, 8),
            Size = new Size(354, 18),
            ForeColor = AccentGold,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Text = "A* JUMP ROUTE PLANNER & AUTO-PILOT"
        };

        _searchTextBox = new TextBox
        {
            Location = new Point(10, 32),
            Width = 236,
            BackColor = BgDeep,
            ForeColor = Color.WhiteSmoke,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 9.25f),
            PlaceholderText = "Search star (e.g. Sirius, Vega)",
            AutoCompleteMode = AutoCompleteMode.SuggestAppend,
            AutoCompleteSource = AutoCompleteSource.CustomSource
        };

        var rangeLabel = new Label
        {
            Location = new Point(252, 35),
            Size = new Size(46, 20),
            ForeColor = Color.FromArgb(175, 200, 232),
            Font = new Font("Segoe UI", 8.5f),
            Text = "Max ly:"
        };

        _jumpRangeInput = new NumericUpDown
        {
            Location = new Point(300, 32),
            Width = 64,
            Minimum = 4,
            Maximum = 500,
            Value = 15,
            DecimalPlaces = 0,
            BackColor = BgDeep,
            ForeColor = Color.WhiteSmoke,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 9.25f)
        };

        _goToStarButton = CreateCommandButton("Go To", 114, Color.FromArgb(42, 74, 118), Color.FromArgb(85, 145, 210));
        _goToStarButton.Location = new Point(10, 64);
        _goToStarButton.Height = 28;
        _goToStarButton.Click += (_, _) => ExecuteGoToStar();

        _planRouteButton = CreateCommandButton("Plan Route", 114, Color.FromArgb(30, 62, 102), Color.FromArgb(75, 130, 195));
        _planRouteButton.Location = new Point(130, 64);
        _planRouteButton.Height = 28;
        _planRouteButton.Click += (_, _) => ExecutePlanRoute();

        _reverseRouteButton = CreateCommandButton("Reverse", 114, Color.FromArgb(52, 56, 92), Color.FromArgb(105, 115, 175));
        _reverseRouteButton.Location = new Point(250, 64);
        _reverseRouteButton.Height = 28;
        _reverseRouteButton.Enabled = false;
        _reverseRouteButton.Click += (_, _) => ExecuteReverseRoute();

        _autopilotButton = CreateCommandButton("True Auto-Pilot", 234, Color.FromArgb(20, 88, 86), Color.FromArgb(60, 165, 155));
        _autopilotButton.Location = new Point(10, 98);
        _autopilotButton.Height = 28;
        _autopilotButton.Enabled = false;
        _autopilotButton.Click += (_, _) => StartRouteAutopilot();

        _clearRouteButton = CreateCommandButton("Clear", 114, Color.FromArgb(34, 40, 56), BorderSubtle);
        _clearRouteButton.Location = new Point(250, 98);
        _clearRouteButton.Height = 28;
        _clearRouteButton.Click += (_, _) =>
        {
            ClearPlannedRoute();
            _viewport.Focus();
        };

        _routeStatusLabel = new Label
        {
            Location = new Point(10, 134),
            Size = new Size(354, 74),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            ForeColor = Color.FromArgb(180, 208, 238),
            Font = new Font("Consolas", 8.25f),
            Text = "Enter a destination star and jump range."
        };

        _routePlannerCard.Controls.Add(plannerHeader);
        _routePlannerCard.Controls.Add(_searchTextBox);
        _routePlannerCard.Controls.Add(rangeLabel);
        _routePlannerCard.Controls.Add(_jumpRangeInput);
        _routePlannerCard.Controls.Add(_goToStarButton);
        _routePlannerCard.Controls.Add(_planRouteButton);
        _routePlannerCard.Controls.Add(_reverseRouteButton);
        _routePlannerCard.Controls.Add(_autopilotButton);
        _routePlannerCard.Controls.Add(_clearRouteButton);
        _routePlannerCard.Controls.Add(_routeStatusLabel);

        _localStarsListView = new ListView
        {
            Dock = DockStyle.Top,
            Height = 186,
            View = View.Details,
            OwnerDraw = true,
            HeaderStyle = ColumnHeaderStyle.Nonclickable,
            FullRowSelect = true,
            MultiSelect = false,
            HideSelection = false,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = BgDeep,
            ForeColor = Color.WhiteSmoke,
            Font = new Font("Consolas", 8.75f)
        };
        _localStarsListView.Columns.Add("Star", 146);
        _localStarsListView.Columns.Add("Spec", 50);
        _localStarsListView.Columns.Add("Dist(ly)", 64, HorizontalAlignment.Right);
        _localStarsListView.Columns.Add("Brg(°)", 54, HorizontalAlignment.Right);
        _localStarsListView.Columns.Add("Path(°)", 56, HorizontalAlignment.Right);

        ConfigureOwnerDrawListView(_localStarsListView);

        _localStarsListView.MouseClick += (_, e) =>
        {
            ListViewHitTestInfo hit = _localStarsListView.HitTest(e.Location);
            if (hit.Item?.Tag is LocalStarRoute route)
            {
                _autopilotQueue.Clear();
                _viewport.FlyToStar(route.Destination, alignCameraToCorridor: true);
                _viewport.Focus();
            }
        };
        _localStarsListView.ItemActivate += (_, _) =>
        {
            if (_localStarsListView.SelectedItems.Count > 0 &&
                _localStarsListView.SelectedItems[0].Tag is LocalStarRoute route)
            {
                _autopilotQueue.Clear();
                _viewport.FlyToStar(route.Destination, alignCameraToCorridor: true);
                _viewport.Focus();
            }
        };

        // Wire viewport events after UI controls are instantiated so nullable guarantees hold cleanly.
        _viewport.FlightArrived += (_, arrivedStar) =>
        {
            SetCurrentStar(arrivedStar);
            AdvanceAutopilotQueue();
        };
        _viewport.FlightModeChanged += (_, active) =>
        {
            if (_flightModeCheckBox.Checked != active)
            {
                _flightModeCheckBox.Checked = active;
            }
        };
        _viewport.RouteGuidanceStatusChanged += (_, message) =>
        {
            _routeStatusLabel.Text = message;
        };
        _viewport.OverlaysVisibilityChanged += (_, visible) =>
        {
            if (_showHudCheckBox.Checked != visible)
            {
                _showHudCheckBox.Checked = visible;
            }
        };

        var plannerSpacer = new Panel { Dock = DockStyle.Top, Height = 8, BackColor = BgPanel };
        var returnSpacer = new Panel { Dock = DockStyle.Bottom, Height = 8, BackColor = BgPanel };

        _navPanel.Controls.Add(_routePlannerCard);
        _navPanel.Controls.Add(returnSpacer);
        _navPanel.Controls.Add(_returnToSolButton);
        _navPanel.Controls.Add(plannerSpacer);
        _navPanel.Controls.Add(_localStarsListView);
        _navPanel.Controls.Add(_localStarsTitleLabel);
        _navPanel.Controls.Add(_telemetryCard);

        PopulateDatasetSelector();

        _topBar.Controls.Add(_statusLabel);
        _topBar.Controls.Add(_datasetLabel);
        _topBar.Controls.Add(_datasetComboBox);
        _topBar.Controls.Add(_properNamesOnlyCheckBox);
        _topBar.Controls.Add(_showNamesCheckBox);
        _topBar.Controls.Add(_showDustCheckBox);
        _topBar.Controls.Add(_showGridCheckBox);
        _topBar.Controls.Add(_showHudCheckBox);
        _topBar.Controls.Add(_flightModeCheckBox);
        _topBar.Controls.Add(_replayIntroButton);
        _topBar.Controls.Add(_resetViewButton);

        Controls.Add(_viewport);
        Controls.Add(_navPanel);
        Controls.Add(_topBar);

        Shown += (_, _) =>
        {
            Star? initial = GetInitialStar();
            if (initial is not null)
            {
                SetCurrentStar(initial);
                _viewport.PlayIntroAnimation(initial);
            }
            _viewport.Focus();
        };
    }

    /// <inheritdoc />
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (IsEditingInputControl())
        {
            if ((keyData & Keys.KeyCode) == Keys.Enter && _searchTextBox.Focused)
            {
                ExecutePlanRoute();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        if (!_datasetComboBox.DroppedDown)
        {
            Keys key = keyData & Keys.KeyCode;
            if (key is Keys.Left or Keys.Right or Keys.Up or Keys.Down ||
                (_viewport.FlightMode && key == Keys.Space))
            {
                if (_viewport.HandleCameraKeyDown(key))
                {
                    return true;
                }
            }
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (IsEditingInputControl())
        {
            base.OnKeyDown(e);
            return;
        }

        if (_viewport.HandleCameraKeyDown(e.KeyCode))
        {
            if (e.KeyCode == Keys.G && _showGridCheckBox.Checked != _viewport.ShowSectorGrid)
            {
                _showGridCheckBox.Checked = _viewport.ShowSectorGrid;
            }
            e.Handled = true;
            e.SuppressKeyPress = true;
            return;
        }
        base.OnKeyDown(e);
    }

    /// <inheritdoc />
    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (!IsEditingInputControl())
        {
            _viewport.HandleCameraKeyUp(e.KeyCode);
        }
        base.OnKeyUp(e);
    }

    private static Panel CreateCardPanel(DockStyle dock, int height)
    {
        var panel = new Panel
        {
            Dock = dock,
            Height = height,
            BackColor = BgCard,
            Margin = new Padding(0, 0, 0, 8)
        };
        panel.Paint += (_, e) =>
        {
            using var pen = new Pen(BorderSubtle);
            e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
        };
        return panel;
    }

    private static Button CreateCommandButton(string text, int widthOrHeight, Color backColor, Color borderColor)
    {
        var btn = new Button
        {
            Width = widthOrHeight,
            Height = widthOrHeight,
            FlatStyle = FlatStyle.Flat,
            BackColor = backColor,
            ForeColor = Color.WhiteSmoke,
            Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
            Text = text,
            Cursor = Cursors.Hand
        };
        btn.FlatAppearance.BorderColor = borderColor;
        btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(
            Math.Min(255, backColor.R + 18),
            Math.Min(255, backColor.G + 22),
            Math.Min(255, backColor.B + 28));
        return btn;
    }

    private static CheckBox CreateTopToggle(string text, bool initialState, Action<bool> onToggle)
    {
        var cb = new CheckBox
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            Checked = initialState,
            Padding = new Padding(6, 4, 6, 0),
            ForeColor = Color.WhiteSmoke,
            Font = new Font("Segoe UI", 9f),
            Text = text
        };
        cb.CheckedChanged += (_, _) => onToggle(cb.Checked);
        return cb;
    }

    private static void ConfigureOwnerDrawListView(ListView listView)
    {
        listView.DrawColumnHeader += (_, e) =>
        {
            using var bgBrush = new SolidBrush(BgCard);
            using var borderPen = new Pen(BorderSubtle);
            using var headerFont = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            e.Graphics.FillRectangle(bgBrush, e.Bounds);
            e.Graphics.DrawLine(borderPen, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);

            TextFormatFlags flags = e.Header?.TextAlign == HorizontalAlignment.Right
                ? TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis
                : TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis;
            Rectangle padded = Rectangle.Inflate(e.Bounds, -4, 0);
            TextRenderer.DrawText(e.Graphics, e.Header?.Text ?? string.Empty, headerFont, padded, AccentCyan, flags);
        };

        listView.DrawItem += (_, e) =>
        {
            Color rowBg = e.Item.Selected
                ? Color.FromArgb(28, 56, 92)
                : (e.ItemIndex % 2 == 0 ? BgDeep : Color.FromArgb(11, 16, 28));
            using var bgBrush = new SolidBrush(rowBg);
            e.Graphics.FillRectangle(bgBrush, e.Bounds);
        };

        listView.DrawSubItem += (_, e) =>
        {
            if (e.Item is null || e.SubItem is null)
            {
                return;
            }

            Color textColor = e.ColumnIndex == 0 ? e.Item.ForeColor : Color.FromArgb(200, 218, 240);
            TextFormatFlags flags = e.Header?.TextAlign == HorizontalAlignment.Right
                ? TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis
                : TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis;
            Rectangle padded = Rectangle.Inflate(e.Bounds, -4, 0);
            TextRenderer.DrawText(e.Graphics, e.SubItem.Text, listView.Font, padded, textColor, flags);
        };
    }

    private bool IsEditingInputControl() =>
        _searchTextBox.Focused || _jumpRangeInput.ContainsFocus;

    private Star? GetInitialStar() =>
        _starCollection.FindById(0) ?? _starCollection.Stars.FirstOrDefault();

    private void SetCurrentStar(Star star)
    {
        _currentStar = star;
        _viewport.CurrentStar = star;
        _currentSystemHeaderLabel.Text = star.DisplayName;
        _currentSystemDetailsLabel.Text = StarTelemetry.FormatSummary(star);
        RefreshLocalStarsList();
    }

    private void RefreshLocalStarsList()
    {
        _localStarsListView.BeginUpdate();
        _localStarsListView.Items.Clear();

        if (_currentStar is not null)
        {
            IReadOnlyList<LocalStarRoute> routes = NavigationMath.GetNearestRoutes(
                _starCollection,
                _currentStar,
                count: 8,
                properNamesOnly: _properNamesOnlyCheckBox.Checked);

            foreach (LocalStarRoute route in routes)
            {
                string spec = string.IsNullOrWhiteSpace(route.Destination.SpectralClass)
                    ? "?"
                    : route.Destination.SpectralClass;
                var item = new ListViewItem(route.Destination.DisplayName)
                {
                    Tag = route,
                    ForeColor = SpectralColorMapper.GetBaseColor(route.Destination)
                };
                item.SubItems.Add(spec);
                item.SubItems.Add($"{route.DistanceLightYears:F2}");
                item.SubItems.Add($"{route.BearingDegrees:F1}°");
                item.SubItems.Add($"{route.PathDegrees:+0.0;-0.0;0.0}°");
                _localStarsListView.Items.Add(item);
            }
        }

        _localStarsListView.EndUpdate();
    }

    private void ExecuteGoToStar()
    {
        Star? destination = FindSearchTarget();
        if (destination is null)
        {
            _routeStatusLabel.Text = $"Star '{_searchTextBox.Text.Trim()}' not found in dataset.";
            return;
        }

        _autopilotQueue.Clear();
        _viewport.CompassTargetStar = destination;
        _viewport.FlyToStar(destination, alignCameraToCorridor: true);
        _routeStatusLabel.Text = $"Direct flight -> {destination.DisplayName} ({destination.DistanceLightYears:F2} ly from Sol).";
        _viewport.Focus();
    }

    private Star? FindSearchTarget()
    {
        string query = _searchTextBox.Text.Trim();
        Star? destination = _starCollection.FindByName(query);
        if (destination is null && !string.IsNullOrEmpty(query))
        {
            destination = _starCollection.GetStars(_properNamesOnlyCheckBox.Checked)
                .FirstOrDefault(s => s.DisplayName.Contains(query, StringComparison.OrdinalIgnoreCase));
        }
        return destination;
    }

    private void ExecutePlanRoute()
    {
        if (_currentStar is null)
        {
            return;
        }

        string query = _searchTextBox.Text.Trim();
        Star? destination = FindSearchTarget();

        if (destination is null)
        {
            _routeStatusLabel.Text = $"Star '{query}' not found in dataset.";
            _autopilotButton.Enabled = false;
            return;
        }

        _viewport.CompassTargetStar = destination;

        double maxRange = (double)_jumpRangeInput.Value;
        PlannedRouteResult? result = RoutePlanner.FindRoute(
            _starCollection.GetStars(_properNamesOnlyCheckBox.Checked),
            _currentStar,
            destination,
            maxRange);

        if (result is null)
        {
            _activePlannedRoute = null;
            _viewport.PlannedRoute = null;
            _autopilotButton.Enabled = false;
            _reverseRouteButton.Enabled = false;
            _routeStatusLabel.Text = $"No route to {destination.DisplayName} with {maxRange:F0} ly max jump.";
            return;
        }

        _activePlannedRoute = result;
        _viewport.PlannedRoute = result.Waypoints;
        _autopilotButton.Enabled = result.HopCount > 0;
        _reverseRouteButton.Enabled = result.HopCount > 0;
        _routeStatusLabel.Text = FormatRouteStatus("Route", result);
        _viewport.Focus();
    }

    private void ExecuteReverseRoute()
    {
        if (_activePlannedRoute is null || _activePlannedRoute.Waypoints.Count < 2)
        {
            return;
        }

        _autopilotQueue.Clear();
        _activePlannedRoute = RoutePlanner.Reverse(_activePlannedRoute);
        _viewport.PlannedRoute = _activePlannedRoute.Waypoints;
        _viewport.CompassTargetStar = _activePlannedRoute.Waypoints[^1];
        _routeStatusLabel.Text = FormatRouteStatus("Reversed", _activePlannedRoute);
        _viewport.Focus();
    }

    private static string FormatRouteStatus(string prefix, PlannedRouteResult route)
    {
        string originName = route.Waypoints[0].DisplayName;
        string destName = route.Waypoints[^1].DisplayName;
        string chain = string.Join(" -> ", route.Waypoints.Select(w => w.DisplayName));
        return
            $"{prefix}: {originName} -> {destName} ({route.HopCount} hop(s), {route.TotalDistanceLightYears:F2} ly)\n" +
            $"Waypoints: {chain}\n" +
            $"Click True Auto-Pilot or fly near line in Flight Mode.";
    }

    private void StartRouteAutopilot()
    {
        if (_viewport.PlannedRoute is null || _viewport.PlannedRoute.Count < 2)
        {
            return;
        }

        if (_viewport.FlightMode)
        {
            _autopilotQueue.Clear();
            _viewport.EngageSpaceshipRouteAutopilot();
            _viewport.Focus();
            return;
        }

        _autopilotQueue.Clear();
        int startIndex = _currentStar is not null && _currentStar.Id == _viewport.PlannedRoute[0].Id ? 1 : 0;
        for (int i = startIndex; i < _viewport.PlannedRoute.Count; i++)
        {
            _autopilotQueue.Enqueue(_viewport.PlannedRoute[i]);
        }

        AdvanceAutopilotQueue();
        _viewport.Focus();
    }

    private void AdvanceAutopilotQueue()
    {
        if (_autopilotQueue.Count == 0)
        {
            return;
        }

        Star nextHop = _autopilotQueue.Dequeue();
        _routeStatusLabel.Text = $"True Auto-Pilot: aligning corridor -> {nextHop.DisplayName} ({_autopilotQueue.Count} hop(s) left)...";
        _viewport.FlyToStar(nextHop, alignCameraToCorridor: true);
    }

    private void ClearPlannedRoute()
    {
        _autopilotQueue.Clear();
        _activePlannedRoute = null;
        _viewport.PlannedRoute = null;
        _viewport.CompassTargetStar = null;
        _autopilotButton.Enabled = false;
        _reverseRouteButton.Enabled = false;
        _routeStatusLabel.Text = "Enter a destination star and jump range.";
    }

    private void RefreshSearchAutocomplete()
    {
        var source = new AutoCompleteStringCollection();
        foreach (Star s in _starCollection.Stars)
        {
            source.Add(s.DisplayName);
        }
        _searchTextBox.AutoCompleteCustomSource = source;
    }

    private void PopulateDatasetSelector()
    {
        IReadOnlyList<string> paths = StarCollection.GetAvailableDatasetPaths();
        foreach (string path in paths)
        {
            _datasetComboBox.Items.Add(new DatasetOption(Path.GetFileName(path), path));
        }

        _datasetComboBox.SelectedIndexChanged += (_, _) =>
        {
            if (_datasetComboBox.SelectedItem is DatasetOption option)
            {
                LoadDataset(option);
                _viewport.Focus();
            }
        };

        int defaultIndex = -1;
        for (int i = 0; i < _datasetComboBox.Items.Count; i++)
        {
            if (_datasetComboBox.Items[i] is DatasetOption opt &&
                opt.Name.Equals("hyg_stars.csv", StringComparison.OrdinalIgnoreCase))
            {
                defaultIndex = i;
                break;
            }
        }

        if (_datasetComboBox.Items.Count > 0)
        {
            _datasetComboBox.SelectedIndex = defaultIndex >= 0 ? defaultIndex : 0;
        }
    }

    private void LoadDataset(DatasetOption option)
    {
        _starCollection.LoadFromCsv(option.FullPath);
        _activeDatasetName = option.Name;
        _viewport.NotifyDatasetReloaded();
        ClearPlannedRoute();
        RefreshSearchAutocomplete();
        Star? initial = GetInitialStar();
        if (initial is not null)
        {
            SetCurrentStar(initial);
            _viewport.PlayIntroAnimation(initial);
        }
        else
        {
            _currentStar = null;
            RefreshLocalStarsList();
            _viewport.Invalidate();
        }
        UpdateStatusLabel();
    }

    private void UpdateStatusLabel()
    {
        string skippedNote = _starCollection.SkippedRowCount > 0
            ? $", {_starCollection.SkippedRowCount:N0} skipped"
            : string.Empty;

        if (_properNamesOnlyCheckBox.Checked)
        {
            _statusLabel.Text =
                $"[{_activeDatasetName}] {_starCollection.ProperNamedCount:N0} proper-named " +
                $"({_starCollection.Count - _starCollection.ProperNamedCount:N0} hidden{skippedNote})";
        }
        else
        {
            _statusLabel.Text =
                $"[{_activeDatasetName}] {_starCollection.Count:N0} stars " +
                $"({_starCollection.ProperNamedCount:N0} proper{skippedNote})";
        }
    }

    private sealed record DatasetOption(string Name, string FullPath)
    {
        public override string ToString() => Name;
    }
}
