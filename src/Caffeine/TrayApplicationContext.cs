namespace Caffeine;

/// <summary>
/// Owns the tray icon, its context menu, and the polling timer.
/// Every member runs on the UI thread, which is also the thread that calls
/// SetThreadExecutionState.
/// </summary>
internal sealed class TrayApplicationContext : ApplicationContext
{
    internal const int PollIntervalMilliseconds = 2000;

    private readonly ConfigStore _configStore;
    private readonly StartupRegistration _startupRegistration;
    private readonly ActivityController _controller;
    private readonly ContextMenuStrip _menu;
    private readonly ToolStripMenuItem _statusItem;
    private readonly ToolStripMenuItem _configureItem;
    private readonly ToolStripMenuItem _startupItem;
    private readonly NotifyIcon _notifyIcon;
    private readonly System.Windows.Forms.Timer _timer;
    private readonly Icon _activeIcon;
    private readonly Icon _inactiveIcon;

    private AppConfig _config;
    private bool _disposed;

    public TrayApplicationContext()
    {
        _configStore = ConfigStore.CreateDefault();
        _startupRegistration = new StartupRegistration();
        _config = _configStore.Load();
        _controller = new ActivityController(new WindowsExecutionState());
        _activeIcon = TrayIcons.CreateActiveIcon();
        _inactiveIcon = TrayIcons.CreateInactiveIcon();

        _statusItem = new ToolStripMenuItem { Enabled = false };
        _configureItem = new ToolStripMenuItem("Configure target executable...");
        _configureItem.Click += (_, _) => ConfigureTarget();
        _startupItem = new ToolStripMenuItem("Launch at Windows startup") { CheckOnClick = true };
        _startupItem.Click += (_, _) => ToggleStartup();
        var exitItem = new ToolStripMenuItem("Exit");
        exitItem.Click += (_, _) => ExitApplication();

        _menu = new ContextMenuStrip();
        _menu.Items.AddRange(new ToolStripItem[]
        {
            _statusItem,
            new ToolStripSeparator(),
            _configureItem,
            _startupItem,
            new ToolStripSeparator(),
            exitItem,
        });
        _menu.Opening += (_, _) =>
        {
            RefreshStartupChecked();
            RefreshUi();
        };

        _notifyIcon = new NotifyIcon
        {
            ContextMenuStrip = _menu,
            Icon = _inactiveIcon,
            Text = "Caffeine",
            Visible = false,
        };

        _timer = new System.Windows.Forms.Timer { Interval = PollIntervalMilliseconds };
        _timer.Tick += (_, _) => CheckTarget();

        Application.ApplicationExit += OnApplicationExit;

        RefreshStartupChecked();
        CheckTarget();
        _notifyIcon.Visible = true;
        _timer.Start();
    }

    private void CheckTarget()
    {
        if (_disposed)
        {
            return;
        }

        string? processName = _config.TargetProcessName;
        bool targetRunning = processName is not null && ProcessDetector.IsRunning(processName);
        _controller.Update(targetRunning);
        RefreshUi();
    }

    private void RefreshUi()
    {
        if (_disposed)
        {
            return;
        }

        string? fileName = _config.TargetFileName;
        string? error = _controller.Error;
        bool active = _controller.IsActive;

        _statusItem.Text = TrayText.BuildStatus(active, fileName, error);
        _notifyIcon.Icon = active && error is null ? _activeIcon : _inactiveIcon;
        _notifyIcon.Text = TrayText.BuildTooltip(active, fileName, error);
    }

    private void ConfigureTarget()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Choose the executable Caffeine should watch",
            Filter = "Executables (*.exe)|*.exe",
            CheckFileExists = true,
            Multiselect = false,
            DereferenceLinks = true,
        };

        string? currentPath = _config.TargetPath;
        if (!string.IsNullOrWhiteSpace(currentPath))
        {
            try
            {
                string? directory = Path.GetDirectoryName(currentPath);
                if (!string.IsNullOrEmpty(directory) && Directory.Exists(directory))
                {
                    dialog.InitialDirectory = directory;
                }

                string? fileName = Path.GetFileName(currentPath);
                if (!string.IsNullOrEmpty(fileName))
                {
                    dialog.FileName = fileName;
                }
            }
            catch (ArgumentException)
            {
                // A malformed stored path is simply ignored; the dialog starts at its default folder.
            }
        }

        if (dialog.ShowDialog() != DialogResult.OK)
        {
            return;
        }

        string fullPath;
        try
        {
            fullPath = Path.GetFullPath(dialog.FileName);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            ShowError("That file path is not valid.", ex);
            return;
        }

        var updatedConfig = new AppConfig { TargetPath = fullPath };
        if (updatedConfig.TargetProcessName is null)
        {
            MessageBox.Show(
                "That file name cannot be used as a process name. Choose an .exe file.",
                "Caffeine",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        try
        {
            _configStore.Save(updatedConfig);
        }
        catch (Exception ex)
        {
            ShowError("Could not save the configuration.", ex);
            return;
        }

        _config = updatedConfig;
        _controller.Reset();
        CheckTarget();
    }

    private void ToggleStartup()
    {
        bool enable = _startupItem.Checked;
        try
        {
            if (enable)
            {
                _startupRegistration.Enable();
            }
            else
            {
                _startupRegistration.Disable();
            }
        }
        catch (Exception ex)
        {
            ShowError("Could not update the startup setting.", ex);
        }

        RefreshStartupChecked();
    }

    private void RefreshStartupChecked()
    {
        bool enabled = false;
        try
        {
            enabled = _startupRegistration.IsEnabled();
        }
        catch (Exception)
        {
            // If the registry cannot be read, leave the checkbox unchecked.
        }

        _startupItem.Checked = enabled;
    }

    private void ExitApplication()
    {
        _timer.Stop();
        _notifyIcon.Visible = false;
        _controller.Shutdown();
        ExitThread();
    }

    private void OnApplicationExit(object? sender, EventArgs e)
    {
        _controller.Shutdown();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !_disposed)
        {
            _disposed = true;
            Application.ApplicationExit -= OnApplicationExit;
            _timer.Stop();
            _timer.Dispose();
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _menu.Dispose();
            _activeIcon.Dispose();
            _inactiveIcon.Dispose();
            _controller.Shutdown();
        }

        base.Dispose(disposing);
    }

    private static void ShowError(string message, Exception exception)
    {
        MessageBox.Show(
            message + Environment.NewLine + Environment.NewLine + exception.Message,
            "Caffeine",
            MessageBoxButtons.OK,
            MessageBoxIcon.Warning);
    }
}
