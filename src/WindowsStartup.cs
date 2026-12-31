using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Threading;
using Windows.ApplicationModel;

partial class Halo
{
    const string StartupId = "HaloStartup";
    static readonly TimeSpan StartupTimeout = TimeSpan.FromSeconds(5);

    static async Task<StartupTask> FindStartupTask(CancellationToken cancellation)
    {
        try
        {
            var task = await StartupTask.GetAsync(StartupId).AsTask(cancellation);
            if (task != null) return task;
        }
        catch (Exception) when (!cancellation.IsCancellationRequested)
        {
            // A direct lookup can fail during sign-in. Query only this package.
        }
        cancellation.ThrowIfCancellationRequested();
        var tasks = await StartupTask.GetForCurrentPackageAsync().AsTask(cancellation);
        return tasks.FirstOrDefault(t => t.TaskId == StartupId)
            ?? throw new InvalidOperationException("The startup task is missing.");
    }

    static void DisplayStartup(CheckBox button, StartupTaskState state)
    {
        button.IsChecked = state == StartupTaskState.Enabled || state == StartupTaskState.EnabledByPolicy;
        button.Content = state switch
        {
            StartupTaskState.DisabledByUser => "Startup in Windows",
            StartupTaskState.EnabledByPolicy => "Startup (managed)",
            StartupTaskState.DisabledByPolicy => "Startup (managed)",
            _ => "Start at sign-in"
        };
        button.ToolTip = state switch
        {
            StartupTaskState.DisabledByUser => "Windows has disabled this app. Open Startup apps to review it.",
            StartupTaskState.DisabledByPolicy => "Startup is disabled by Windows policy.",
            StartupTaskState.EnabledByPolicy => "Startup is enabled by Windows policy.",
            _ => "Launch HaloNotify when you sign in to Windows."
        };
    }

    static void StartupUnavailable(CheckBox button, StartupTaskState? confirmed, Exception error)
    {
        button.IsChecked = confirmed == StartupTaskState.Enabled || confirmed == StartupTaskState.EnabledByPolicy;
        button.Content = "Retry startup check";
        button.ToolTip = $"Windows could not read startup ({WindowsAsync.Error(error)}). Click to check again.";
    }

    void BindStartup(CheckBox button)
    {
        var retry = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        bool checking = false;
        int failures = 0;
        StartupTaskState? confirmed = null;

        async Task Refresh(bool change)
        {
            if (checking) return;
            checking = true;
            retry.Stop();
            button.IsEnabled = false;
            try
            {
                if (!HasPackageIdentity())
                {
                    button.IsChecked = false;
                    button.Content = "Install for startup";
                    button.ToolTip = "Run HaloNotify from Start to manage startup.";
                    return;
                }
                var task = await WindowsAsync.Within(FindStartupTask, StartupTimeout);
                var state = task.State;
                if (change)
                {
                    // A retry is always read-only. Never toggle an unknown state.
                    if (confirmed != state)
                        status.Text = "Startup state refreshed. Check the switch before changing it.";
                    else if (state == StartupTaskState.Enabled)
                    {
                        task.Disable();
                        state = task.State;
                    }
                    else if (state == StartupTaskState.Disabled)
                        state = await task.RequestEnableAsync();
                    else if (state == StartupTaskState.DisabledByUser)
                        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(
                            "ms-settings:startupapps") { UseShellExecute = true });
                }
                failures = 0;
                confirmed = state;
                DisplayStartup(button, state);
            }
            catch (Exception ex)
            {
                failures++;
                StartupUnavailable(button, confirmed, ex);
                if (IsVisible && failures <= 3) retry.Start();
            }
            finally
            {
                checking = false;
                button.IsEnabled = true;
            }
        }

        button.Click += async (_, __) => await Refresh(failures == 0 && confirmed.HasValue);
        retry.Tick += async (_, __) => await Refresh(false);
        IsVisibleChanged += (_, __) => { if (!IsVisible) retry.Stop(); };
        Activated += async (_, __) => await Refresh(false);
    }
}
