using Barrier.Windows.Core.Models;
using Barrier.Windows.Core.Services;
using Microsoft.Win32;
using System.Diagnostics;
using System.IO;
using System.Windows;

namespace Barrier.Windows;

public partial class MainWindow : Window
{
    private readonly SessionCoordinator _sessions;
    private FocusSession? _activeSession;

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
            SessionStatusText.Text = "Session state needs recovery: " + ex.Message;
            StartButton.IsEnabled = false;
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
            if (!AppsList.Items.Cast<string>().Contains(path, StringComparer.OrdinalIgnoreCase))
                AppsList.Items.Add(path);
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

    private void RenderSession()
    {
        if (_activeSession is { Status: SessionStatus.Active } session &&
            session.EndsAtUtc > DateTimeOffset.UtcNow)
        {
            SessionStatusText.Text = $"STRICT SESSION ACTIVE\nEnds: {session.EndsAtUtc.ToLocalTime():f}\nApps: {session.AllowedApplicationPaths.Count}\nWebsites: {session.AllowedWebsiteDomains.Count}\n\nThe session configuration is locked in this app.";
            StartButton.IsEnabled = false;
            BrowseAppButton.IsEnabled = false;
            WebsitesBox.IsReadOnly = true;
            DurationBox.IsReadOnly = true;
            return;
        }
        SessionStatusText.Text = "No active session";
    }
}
