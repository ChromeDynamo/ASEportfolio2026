namespace StarChart3D;

/// <summary>
/// Main window for the 3D Star Chart and Space Simulation application.
/// </summary>
public class MainForm : Form
{
    private readonly StarCollection _starCollection;
    private readonly Label _statusLabel;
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

        _starCollection = StarCollection.LoadDefault();

        _statusLabel = new Label
        {
            Dock = DockStyle.Top,
            Height = 36,
            Padding = new Padding(12, 8, 12, 8),
            BackColor = Color.FromArgb(18, 22, 32),
            ForeColor = Color.LightSteelBlue,
            Font = new Font("Segoe UI", 10f, FontStyle.Regular),
            Text = $"Loaded {_starCollection.Count:N0} stars from HYG v4.1 ({_starCollection.ProperNamedCount:N0} proper-named, {_starCollection.Count - _starCollection.ProperNamedCount:N0} catalogue-named)."
        };

        _viewport = new StarViewportPanel
        {
            Dock = DockStyle.Fill,
            StarCollection = _starCollection
        };

        Controls.Add(_viewport);
        Controls.Add(_statusLabel);
    }
}
