using Barrier.Windows.Core.Models;
using Barrier.Windows.Core.Services;
using Microsoft.Win32;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using Barrier.Windows.Services;

namespace Barrier.Windows;

public partial class MainWindow : Window
{
    private readonly SessionCoordinator _sessions;
    private readonly DispatcherTimer _sessionTimer;
    private FocusSession? _activeSession;
    private Guid? _completionNotifiedSessionId;

    public MainWindow()
    {
        InitializeComponent();
        var statePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "RushGames", "BarrierWindows", "active-session.json");
        _sessions = new SessionCoordinator(statePath);
        try
        {
            _activeSession = _sessions.RefreshCompletion();
            RenderSession();
        }
        catch (Exception ex)
        {
            ShowRecoveryRequired(ex);
        }

        _sessionTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _sessionTimer.Tick += SessionTimer_Tick;
        _sessionTimer.Start();
    }

    private void CheckEnforcement_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            EnforcementDiagnosticsText.Text = AppLockerReadinessChecker.CreateReport();
        }
        catch (Exception ex)
        {
            EnforcementDiagnosticsText.Text = "Diagnostics failed: " + ex.Message;
        }
    }

    private void BrowseApp_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Choose an allowed application",
            Filter = "Applications (*.exe)|*.exe",
            CheckFileExists = true,
            Multiselect = true
        };
        if (dialog.ShowDialog() != true) return;
        foreach (var path in dialog.FileNames)
        {
            var fullPath = Path.GetFullPath(path);
            if (!AppsList.Items.Cast<string>().Contains(fullPath, StringComparer.OrdinalIgnoreCase))
                AppsList.Items.Add(fullPath);
        }
        AppCountText.Text = $"{AppsList.Items.Count} selected";
    }

    private void StartSession_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!int.TryParse(DurationBox.Text, out var minutes))
                throw new ArgumentException("Enter the duration in whole minutes.");

            var domains = WebsitesBox.Text.Split(new[] { '\r', '\n' },
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var confirmation = MessageBox.Show(
                $"Start a strict {minutes}-minute session?\n\nApplications and websites cannot be edited through Barrier until the session ends.\n\nThis development build persists the session but does not yet enforce Windows-wide restrictions.",
                "Confirm strict session", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (confirmation != MessageBoxResult.Yes) return;

            _activeSession = _sessions.StartStrictSession(
                TimeSpan.FromMinutes(minutes),
                AppsList.Items.Cast<string>(), domains);
            _completionNotifiedSessionId = null;
            RenderSession();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Cannot start session", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void LaunchAllowed_Click(object sender, RoutedEventArgs e)
    {
        if (_activeSession is not { Status: SessionStatus.Active } session ||
            session.EndsAtUtc <= DateTimeOffset.UtcNow)
        {
            MessageBox.Show("There is no active session.", "Barrier");
            return;
        }

        var dialog = new OpenFileDialog { Title = "Select an application from your active allowlist", Filter = "Applications (*.exe)|*.exe" };
        if (dialog.ShowDialog() != true) return;
        var selected = Path.GetFullPath(dialog.FileName);
        if (!session.AllowedApplicationPaths.Contains(selected, StringComparer.OrdinalIgnoreCase))
        {
            MessageBox.Show("That application is not in the active session allowlist.", "Application blocked", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }
        Process.Start(new ProcessStartInfo(selected) { UseShellExecute = true });
    }

    private void SessionTimer_Tick(object? sender, EventArgs e)
    {
        try
        {
            var previousStatus = _activeSession?.Status;
            _activeSession = _sessions.RefreshCompletion();
            RenderSession();

            if (previousStatus == SessionStatus.Active &&
                _activeSession is { Status: SessionStatus.Completed } completed &&
                _completionNotifiedSessionId != completed.Id)
            {
                _completionNotifiedSessionId = completed.Id;
                MessageBox.Show(
                    "Your focus session has finished. You can now update your allowlists and start another session.",
                    "Session completed", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
        catch (Exception ex)
        {
            _sessionTimer.Stop();
            ShowRecoveryRequired(ex);
        }
    }

    private void ShowRecoveryRequired(Exception exception)
    {
        SessionStatusText.Text = "Session state needs recovery: " + exception.Message;
        SessionCountdownText.Text = "RECOVERY REQUIRED";
        StartButton.IsEnabled = false;
        BrowseAppButton.IsEnabled = false;
        WebsitesBox.IsReadOnly = true;
        DurationBox.IsReadOnly = true;
        LaunchAllowedButton.IsEnabled = false;
    }

    private void RenderSession()
    {
        var session = _activeSession;
        var isActive = session is { Status: SessionStatus.Active } &&
                       session.EndsAtUtc > DateTimeOffset.UtcNow;

        StartButton.IsEnabled = !isActive;
        BrowseAppButton.IsEnabled = !isActive;
        WebsitesBox.IsReadOnly = isActive;
        DurationBox.IsReadOnly = isActive;
        LaunchAllowedButton.IsEnabled = isActive;

        if (isActive && session is not null)
        {
            var remaining = session.RemainingAt(DateTimeOffset.UtcNow);
            SessionStatusText.Text =
                $"STRICT SESSION ACTIVE\nEnds: {session.EndsAtUtc.ToLocalTime():f}\nApps: {session.AllowedApplicationPaths.Count}\nWebsites: {session.AllowedWebsiteDomains.Count}\n\nThe session configuration is locked in this app.";
            SessionCountdownText.Text =
                $"Remaining  {remaining.ToString(@"hh\:mm\:ss")}";
            return;
        }

        if (_activeSession is { Status: SessionStatus.Completed })
        {
            SessionStatusText.Text =
                $"SESSION COMPLETED\nEnded: {_activeSession.EndsAtUtc.ToLocalTime():f}\nYour configuration is available again.";
            SessionCountdownText.Text = "00:00:00";
            return;
        }

        SessionStatusText.Text = "No active session";
        SessionCountdownText.Text = string.Empty;
    }

    protected override void OnClosed(EventArgs e)
    {
        _sessionTimer.Stop();
        base.OnClosed(e);
    }
}
