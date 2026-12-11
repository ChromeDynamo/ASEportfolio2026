namespace StarChart3D;

/// <summary>
/// Main window for the 3D Star Chart and Space Simulation application.
/// </summary>
public class MainForm : Form
{
    private readonly StarCollection _starCollection;
    private readonly Panel _topBar;
    private readonly Label _statusLabel;
    private readonly Label _datasetLabel;
    private readonly ComboBox _datasetComboBox;
    private readonly CheckBox _properNamesOnlyCheckBox;
    private readonly CheckBox _showNamesCheckBox;
    private readonly CheckBox _showDustCheckBox;
    private readonly CheckBox _showGridCheckBox;
    private readonly CheckBox _flightModeCheckBox;
    private readonly Button _replayIntroButton;
    private readonly Button _resetViewButton;
    private readonly Panel _navPanel;
    private readonly Label _currentSystemHeaderLabel;
    private readonly Label _currentSystemDetailsLabel;
    private readonly Label _localStarsTitleLabel;
    private readonly ListView _localStarsListView;
    private readonly Panel _routePlannerPanel;
    private readonly TextBox _searchTextBox;
    private readonly NumericUpDown _jumpRangeInput;
    private readonly Button _planRouteButton;
    private readonly Button _autopilotButton;
    private readonly Button _clearRouteButton;
    private readonly Label _routeStatusLabel;
    private readonly Button _returnToSolButton;
    private readonly StarViewportPanel _viewport;
    private readonly Queue<Star> _autopilotQueue = new();
    private Star? _currentStar;
    private string _activeDatasetName = "hyg_stars.csv";

    /// <summary>
    /// Initializes a new instance of the <see cref="MainForm"/> class and loads the star catalogue.
    /// </summary>
    public MainForm()
    {
        Text = "3D Star Chart - ASE Component 1";
        Size = new Size(1380, 820);
        MinimumSize = new Size(1060, 620);
        BackColor = Color.FromArgb(6, 8, 16);
        ForeColor = Color.White;
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;

        _starCollection = new StarCollection();

        _viewport = new StarViewportPanel
        {
            Dock = DockStyle.Fill,
            StarCollection = _starCollection
        };
        _viewport.FlightArrived += (_, arrivedStar) =>
        {
            SetCurrentStar(arrivedStar);
            AdvanceAutopilotQueue();
        };
        _viewport.RouteGuidanceStatusChanged += (_, message) =>
        {
            _routeStatusLabel.Text = message;
        };
        _viewport.FlightModeChanged += (_, active) =>
        {
            if (_flightModeCheckBox is not null && _flightModeCheckBox.Checked != active)
            {
                _flightModeCheckBox.Checked = active;
            }
        };

        _topBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 42,
            Padding = new Padding(12, 6, 12, 6),
            BackColor = Color.FromArgb(18, 22, 32)
        };

        _statusLabel = new Label
        {
            Dock = DockStyle.Left,
            AutoSize = true,
            Padding = new Padding(0, 5, 16, 0),
            ForeColor = Color.LightSteelBlue,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular)
        };

        _resetViewButton = new Button
        {
            Dock = DockStyle.Right,
            Width = 104,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(34, 42, 62),
            ForeColor = Color.WhiteSmoke,
            Font = new Font("Segoe UI", 9f),
            Text = "Reset View (R)"
        };
        _resetViewButton.FlatAppearance.BorderColor = Color.FromArgb(70, 90, 130);
        _resetViewButton.Click += (_, _) =>
        {
            _viewport.ResetCamera();
            _viewport.Focus();
        };

        _replayIntroButton = new Button
        {
            Dock = DockStyle.Right,
            Width = 96,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(34, 42, 62),
            ForeColor = Color.WhiteSmoke,
            Font = new Font("Segoe UI", 9f),
            Text = "Replay Intro"
        };
        _replayIntroButton.FlatAppearance.BorderColor = Color.FromArgb(70, 90, 130);
        _replayIntroButton.Click += (_, _) =>
        {
            Star? initial = GetInitialStar();
            if (initial is not null)
            {
                _viewport.PlayIntroAnimation(initial);
            }
            _viewport.Focus();
        };

        _showNamesCheckBox = new CheckBox
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            Checked = true,
            Padding = new Padding(8, 4, 8, 0),
            ForeColor = Color.WhiteSmoke,
            Font = new Font("Segoe UI", 9.5f),
            Text = "Star Names"
        };
        _showNamesCheckBox.CheckedChanged += (_, _) =>
        {
            _viewport.ShowStarNames = _showNamesCheckBox.Checked;
            _viewport.Focus();
        };

        _showDustCheckBox = new CheckBox
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            Checked = true,
            Padding = new Padding(8, 4, 8, 0),
            ForeColor = Color.WhiteSmoke,
            Font = new Font("Segoe UI", 9.5f),
            Text = "Space Dust"
        };
        _showDustCheckBox.CheckedChanged += (_, _) =>
        {
            _viewport.ShowSpaceDust = _showDustCheckBox.Checked;
            _viewport.Focus();
        };

        _showGridCheckBox = new CheckBox
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            Checked = true,
            Padding = new Padding(8, 4, 8, 0),
            ForeColor = Color.WhiteSmoke,
            Font = new Font("Segoe UI", 9.5f),
            Text = "Grid (G)"
        };
        _showGridCheckBox.CheckedChanged += (_, _) =>
        {
            _viewport.ShowSectorGrid = _showGridCheckBox.Checked;
            _viewport.Focus();
        };

        _flightModeCheckBox = new CheckBox
        {
            Dock = DockStyle.Right,
            Appearance = Appearance.Button,
            Width = 108,
            FlatStyle = FlatStyle.Flat,
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Color.FromArgb(30, 48, 74),
            ForeColor = Color.Cyan,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Text = "Flight Mode (F)"
        };
        _flightModeCheckBox.FlatAppearance.BorderColor = Color.FromArgb(80, 140, 200);
        _flightModeCheckBox.FlatAppearance.CheckedBackColor = Color.FromArgb(20, 110, 145);
        _flightModeCheckBox.CheckedChanged += (_, _) =>
        {
            _viewport.FlightMode = _flightModeCheckBox.Checked;
            _viewport.Focus();
        };

        _properNamesOnlyCheckBox = new CheckBox
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            Checked = false,
            Padding = new Padding(8, 4, 8, 0),
            ForeColor = Color.WhiteSmoke,
            Font = new Font("Segoe UI", 9.5f),
            Text = "Proper Names Only"
        };
        _properNamesOnlyCheckBox.CheckedChanged += (_, _) =>
        {
            _viewport.ProperNamesOnly = _properNamesOnlyCheckBox.Checked;
            UpdateStatusLabel();
            RefreshLocalStarsList();
            _viewport.Focus();
        };

        _datasetComboBox = new ComboBox
        {
            Dock = DockStyle.Right,
            Width = 140,
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor = Color.FromArgb(28, 34, 50),
            ForeColor = Color.WhiteSmoke,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9f)
        };

        _datasetLabel = new Label
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            Padding = new Padding(10, 5, 4, 0),
            ForeColor = Color.LightSteelBlue,
            Font = new Font("Segoe UI", 9.5f),
            Text = "Dataset:"
        };

        _navPanel = new Panel
        {
            Dock = DockStyle.Right,
            Width = 360,
            Padding = new Padding(10),
            BackColor = Color.FromArgb(14, 18, 28)
        };

        _currentSystemHeaderLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 24,
            ForeColor = Color.FromArgb(140, 210, 255),
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            Text = "Current System: -"
        };

        _currentSystemDetailsLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 56,
            ForeColor = Color.LightSteelBlue,
            Font = new Font("Consolas", 8.25f),
            Text = "Spectral: - | Temp: - | Lum: -"
        };

        _localStarsTitleLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 26,
            Padding = new Padding(0, 6, 0, 0),
            ForeColor = Color.WhiteSmoke,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Text = "Local Stars (8 Nearest)"
        };

        _returnToSolButton = new Button
        {
            Dock = DockStyle.Bottom,
            Height = 34,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(34, 44, 68),
            ForeColor = Color.WhiteSmoke,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Text = "Return to Sol"
        };
        _returnToSolButton.FlatAppearance.BorderColor = Color.FromArgb(70, 95, 140);
        _returnToSolButton.Click += (_, _) =>
        {
            _autopilotQueue.Clear();
            Star? sol = GetInitialStar();
            if (sol is not null)
            {
                _viewport.FlyToStar(sol);
            }
            _viewport.Focus();
        };

        _routePlannerPanel = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 148,
            Padding = new Padding(0, 8, 0, 8),
            BackColor = Color.FromArgb(14, 18, 28)
        };

        var plannerHeader = new Label
        {
            Location = new Point(0, 6),
            Size = new Size(340, 20),
            ForeColor = Color.FromArgb(255, 215, 110),
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
            Text = "A* Jump Route Planner"
        };

        _searchTextBox = new TextBox
        {
            Location = new Point(0, 30),
            Width = 216,
            BackColor = Color.FromArgb(22, 28, 42),
            ForeColor = Color.WhiteSmoke,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 9f),
            PlaceholderText = "Star name (e.g. Sirius, Vega)",
            AutoCompleteMode = AutoCompleteMode.SuggestAppend,
            AutoCompleteSource = AutoCompleteSource.CustomSource
        };

        var rangeLabel = new Label
        {
            Location = new Point(222, 33),
            Size = new Size(46, 20),
            ForeColor = Color.LightSteelBlue,
            Font = new Font("Segoe UI", 8.5f),
            Text = "Max ly:"
        };

        _jumpRangeInput = new NumericUpDown
        {
            Location = new Point(270, 30),
            Width = 68,
            Minimum = 4,
            Maximum = 500,
            Value = 15,
            DecimalPlaces = 0,
            BackColor = Color.FromArgb(22, 28, 42),
            ForeColor = Color.WhiteSmoke,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 9f)
        };

        _planRouteButton = new Button
        {
            Location = new Point(0, 62),
            Size = new Size(108, 30),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(38, 62, 94),
            ForeColor = Color.WhiteSmoke,
            Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
            Text = "Plan Route"
        };
        _planRouteButton.FlatAppearance.BorderColor = Color.FromArgb(80, 120, 175);
        _planRouteButton.Click += (_, _) => ExecutePlanRoute();

        _autopilotButton = new Button
        {
            Location = new Point(115, 62),
            Size = new Size(115, 30),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(30, 86, 78),
            ForeColor = Color.WhiteSmoke,
            Font = new Font("Segoe UI", 8.75f, FontStyle.Bold),
            Text = "Auto-Pilot",
            Enabled = false
        };
        _autopilotButton.FlatAppearance.BorderColor = Color.FromArgb(70, 150, 130);
        _autopilotButton.Click += (_, _) => StartRouteAutopilot();

        _clearRouteButton = new Button
        {
            Location = new Point(237, 62),
            Size = new Size(101, 30),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(40, 44, 58),
            ForeColor = Color.LightGray,
            Font = new Font("Segoe UI", 8.75f),
            Text = "Clear"
        };
        _clearRouteButton.FlatAppearance.BorderColor = Color.FromArgb(75, 85, 110);
        _clearRouteButton.Click += (_, _) =>
        {
            ClearPlannedRoute();
            _viewport.Focus();
        };

        _routeStatusLabel = new Label
        {
            Location = new Point(0, 98),
            Size = new Size(340, 44),
            ForeColor = Color.LightSteelBlue,
            Font = new Font("Consolas", 8.25f),
            Text = "Enter a destination star and jump range."
        };

        _routePlannerPanel.Controls.Add(plannerHeader);
        _routePlannerPanel.Controls.Add(_searchTextBox);
        _routePlannerPanel.Controls.Add(rangeLabel);
        _routePlannerPanel.Controls.Add(_jumpRangeInput);
        _routePlannerPanel.Controls.Add(_planRouteButton);
        _routePlannerPanel.Controls.Add(_autopilotButton);
        _routePlannerPanel.Controls.Add(_clearRouteButton);
        _routePlannerPanel.Controls.Add(_routeStatusLabel);

        _localStarsListView = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            MultiSelect = false,
            HideSelection = false,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.FromArgb(10, 14, 22),
            ForeColor = Color.WhiteSmoke,
            Font = new Font("Consolas", 8.75f)
        };
        _localStarsListView.Columns.Add("Star", 128);
        _localStarsListView.Columns.Add("Spec", 48);
        _localStarsListView.Columns.Add("Dist(ly)", 62, HorizontalAlignment.Right);
        _localStarsListView.Columns.Add("Brg(°)", 54, HorizontalAlignment.Right);
        _localStarsListView.Columns.Add("Path(°)", 56, HorizontalAlignment.Right);
        _localStarsListView.MouseClick += (_, e) =>
        {
            ListViewHitTestInfo hit = _localStarsListView.HitTest(e.Location);
            if (hit.Item?.Tag is LocalStarRoute route)
            {
                _viewport.FlyToStar(route.Destination);
                _viewport.Focus();
            }
        };
        _localStarsListView.ItemActivate += (_, _) =>
        {
            if (_localStarsListView.SelectedItems.Count > 0 &&
                _localStarsListView.SelectedItems[0].Tag is LocalStarRoute route)
            {
                _viewport.FlyToStar(route.Destination);
                _viewport.Focus();
            }
        };

        _navPanel.Controls.Add(_localStarsListView);
        _navPanel.Controls.Add(_routePlannerPanel);
        _navPanel.Controls.Add(_returnToSolButton);
        _navPanel.Controls.Add(_localStarsTitleLabel);
        _navPanel.Controls.Add(_currentSystemDetailsLabel);
        _navPanel.Controls.Add(_currentSystemHeaderLabel);

        PopulateDatasetSelector();

        _topBar.Controls.Add(_statusLabel);
        _topBar.Controls.Add(_datasetLabel);
        _topBar.Controls.Add(_datasetComboBox);
        _topBar.Controls.Add(_properNamesOnlyCheckBox);
        _topBar.Controls.Add(_showNamesCheckBox);
        _topBar.Controls.Add(_showDustCheckBox);
        _topBar.Controls.Add(_showGridCheckBox);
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

    private Star? GetInitialStar() =>
        _starCollection.FindById(0) ?? _starCollection.Stars.FirstOrDefault();

    private void SetCurrentStar(Star star)
    {
        _currentStar = star;
        _viewport.CurrentStar = star;
        _currentSystemHeaderLabel.Text = $"Current: {star.DisplayName}";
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

    private bool IsEditingInputControl() =>
        _searchTextBox.Focused || _jumpRangeInput.ContainsFocus;

    private void ExecutePlanRoute()
    {
        if (_currentStar is null)
        {
            return;
        }

        string query = _searchTextBox.Text.Trim();
        Star? destination = _starCollection.FindByName(query);
        if (destination is null && !string.IsNullOrEmpty(query))
        {
            destination = _starCollection.GetStars(_properNamesOnlyCheckBox.Checked)
                .FirstOrDefault(s => s.DisplayName.Contains(query, StringComparison.OrdinalIgnoreCase));
        }

        if (destination is null)
        {
            _routeStatusLabel.Text = $"Star '{query}' not found in dataset.";
            _autopilotButton.Enabled = false;
            return;
        }

        double maxRange = (double)_jumpRangeInput.Value;
        PlannedRouteResult? result = RoutePlanner.FindRoute(
            _starCollection.GetStars(_properNamesOnlyCheckBox.Checked),
            _currentStar,
            destination,
            maxRange);

        if (result is null)
        {
            _viewport.PlannedRoute = null;
            _autopilotButton.Enabled = false;
            _routeStatusLabel.Text = $"No route to {destination.DisplayName} with {maxRange:F0} ly max jump. Increase range.";
            return;
        }

        _viewport.PlannedRoute = result.Waypoints;
        _autopilotButton.Enabled = result.HopCount > 0;
        _routeStatusLabel.Text =
            $"Route to {destination.DisplayName}: {result.HopCount} hop(s), {result.TotalDistanceLightYears:F2} ly total.\n" +
            $"Click Auto-Pilot to fly leg-by-leg.";
        _viewport.Focus();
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
        for (int i = 1; i < _viewport.PlannedRoute.Count; i++)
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
        _routeStatusLabel.Text = $"True Auto-Pilot: aligning corridor to {nextHop.DisplayName} ({_autopilotQueue.Count} hop(s) left)...";
        _viewport.FlyToStar(nextHop, alignCameraToCorridor: true);
    }

    private void ClearPlannedRoute()
    {
        _autopilotQueue.Clear();
        _viewport.PlannedRoute = null;
        _autopilotButton.Enabled = false;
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
            ? $", {_starCollection.SkippedRowCount:N0} sentinel/invalid skipped"
            : string.Empty;

        if (_properNamesOnlyCheckBox.Checked)
        {
            _statusLabel.Text =
                $"[{_activeDatasetName}] Filter active: {_starCollection.ProperNamedCount:N0} proper-named stars shown " +
                $"({_starCollection.Count - _starCollection.ProperNamedCount:N0} unnamed hidden{skippedNote}).";
        }
        else
        {
            _statusLabel.Text =
                $"[{_activeDatasetName}] {_starCollection.Count:N0} stars " +
                $"({_starCollection.ProperNamedCount:N0} proper, {_starCollection.Count - _starCollection.ProperNamedCount:N0} catalogue{skippedNote}).";
        }
    }

    private sealed record DatasetOption(string Name, string FullPath)
    {
        public override string ToString() => Name;
    }
}
