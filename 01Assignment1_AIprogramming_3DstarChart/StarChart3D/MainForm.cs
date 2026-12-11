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
    private readonly Button _replayIntroButton;
    private readonly Button _resetViewButton;
    private readonly StarViewportPanel _viewport;
    private string _activeDatasetName = "hyg_stars.csv";

    /// <summary>
    /// Initializes a new instance of the <see cref="MainForm"/> class and loads the star catalogue.
    /// </summary>
    public MainForm()
    {
        Text = "3D Star Chart - ASE Component 1";
        Size = new Size(1280, 800);
        MinimumSize = new Size(960, 600);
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

        PopulateDatasetSelector();

        _topBar.Controls.Add(_statusLabel);
        _topBar.Controls.Add(_datasetLabel);
        _topBar.Controls.Add(_datasetComboBox);
        _topBar.Controls.Add(_properNamesOnlyCheckBox);
        _topBar.Controls.Add(_showNamesCheckBox);
        _topBar.Controls.Add(_showDustCheckBox);
        _topBar.Controls.Add(_replayIntroButton);
        _topBar.Controls.Add(_resetViewButton);

        Controls.Add(_viewport);
        Controls.Add(_topBar);

        Shown += (_, _) =>
        {
            Star? initial = GetInitialStar();
            if (initial is not null)
            {
                _viewport.PlayIntroAnimation(initial);
            }
            _viewport.Focus();
        };
    }

    private Star? GetInitialStar() =>
        _starCollection.FindById(0) ?? _starCollection.Stars.FirstOrDefault();

    /// <inheritdoc />
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (!_datasetComboBox.DroppedDown)
        {
            Keys key = keyData & Keys.KeyCode;
            if (key is Keys.Left or Keys.Right or Keys.Up or Keys.Down)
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
        if (_viewport.HandleCameraKeyDown(e.KeyCode))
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
        _viewport.HandleCameraKeyUp(e.KeyCode);
        base.OnKeyUp(e);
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
        Star? initial = GetInitialStar();
        if (initial is not null)
        {
            _viewport.PlayIntroAnimation(initial);
        }
        else
        {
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
