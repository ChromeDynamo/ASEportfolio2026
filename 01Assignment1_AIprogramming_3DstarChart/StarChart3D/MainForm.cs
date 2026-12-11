namespace StarChart3D;

/// <summary>
/// Main window for the 3D Star Chart and Space Simulation application.
/// </summary>
public class MainForm : Form
{
    private readonly StarCollection _starCollection;
    private readonly Panel _topBar;
    private readonly Label _statusLabel;
    private readonly CheckBox _properNamesOnlyCheckBox;
    private readonly CheckBox _showNamesCheckBox;
    private readonly Button _resetViewButton;
    private readonly StarViewportPanel _viewport;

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

        _starCollection = StarCollection.LoadDefault();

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
            Width = 110,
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

        _showNamesCheckBox = new CheckBox
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            Checked = true,
            Padding = new Padding(10, 4, 10, 0),
            ForeColor = Color.WhiteSmoke,
            Font = new Font("Segoe UI", 9.5f),
            Text = "Show Star Names"
        };
        _showNamesCheckBox.CheckedChanged += (_, _) =>
        {
            _viewport.ShowStarNames = _showNamesCheckBox.Checked;
            _viewport.Focus();
        };

        _properNamesOnlyCheckBox = new CheckBox
        {
            Dock = DockStyle.Right,
            AutoSize = true,
            Checked = false,
            Padding = new Padding(10, 4, 10, 0),
            ForeColor = Color.WhiteSmoke,
            Font = new Font("Segoe UI", 9.5f),
            Text = "Proper Names Only (Filter Unnamed)"
        };
        _properNamesOnlyCheckBox.CheckedChanged += (_, _) =>
        {
            _viewport.ProperNamesOnly = _properNamesOnlyCheckBox.Checked;
            UpdateStatusLabel();
            _viewport.Focus();
        };

        _topBar.Controls.Add(_statusLabel);
        _topBar.Controls.Add(_properNamesOnlyCheckBox);
        _topBar.Controls.Add(_showNamesCheckBox);
        _topBar.Controls.Add(_resetViewButton);

        Controls.Add(_viewport);
        Controls.Add(_topBar);

        UpdateStatusLabel();
    }

    /// <inheritdoc />
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        Keys key = keyData & Keys.KeyCode;
        if (key is Keys.Left or Keys.Right or Keys.Up or Keys.Down)
        {
            if (_viewport.HandleCameraKeyDown(key))
            {
                return true;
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

    private void UpdateStatusLabel()
    {
        if (_properNamesOnlyCheckBox.Checked)
        {
            _statusLabel.Text =
                $"Filter active: {_starCollection.ProperNamedCount:N0} proper-named stars shown " +
                $"({_starCollection.Count - _starCollection.ProperNamedCount:N0} unnamed stars hidden).";
        }
        else
        {
            _statusLabel.Text =
                $"Showing all {_starCollection.Count:N0} stars from HYG v4.1 " +
                $"({_starCollection.ProperNamedCount:N0} proper-named, {_starCollection.Count - _starCollection.ProperNamedCount:N0} catalogue-named).";
        }
    }
}
