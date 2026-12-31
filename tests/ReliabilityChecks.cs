using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Threading;
using Windows.ApplicationModel;
using Windows.UI.Notifications;
using Windows.UI.Notifications.Management;

partial class Halo
{
    // --test runs before Application.Run. Pump WPF callbacks for asynchronous reads.
    static int ReliabilityChecks()
    {
        int result = 20;
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke((Action)(async () =>
        {
            var fixture = new Halo(test: true);
            try { result = await fixture.CheckRecovery(); }
            finally
            {
                fixture.Stop("Test finished");
                frame.Continue = false;
            }
        }));
        Dispatcher.PushFrame(frame);
        return result;
    }

    async Task<int> CheckRecovery()
    {
        var schedule = new RetrySchedule();
        foreach (int seconds in new[] { 1, 2, 4, 8, 16, 30, 30, 30 })
            if (schedule.NextDelay() != TimeSpan.FromSeconds(seconds)) return 21;
        schedule.Reset();
        if (schedule.IsRetrying || schedule.NextDelay() != PollInterval) return 22;

        UserNotificationListenerAccessStatus Allowed() => UserNotificationListenerAccessStatus.Allowed;
        Task<IReadOnlyList<UserNotification>> Empty(CancellationToken _) =>
            Task.FromResult<IReadOnlyList<UserNotification>>(Array.Empty<UserNotification>());
        Task<IReadOnlyList<UserNotification>> Fail(CancellationToken _) =>
            Task.FromException<IReadOnlyList<UserNotification>>(new IOException());

        StartListening();
        if (connected) return 23;
        await Poll(Allowed, Empty);
        if (!connected || known == null || busy) return 24;
        known.Add(42);
        await Poll(Allowed, Fail);
        await Poll(Allowed, Fail);
        if (connected || !timer.IsEnabled || !known.Contains(42) ||
            timer.Interval != TimeSpan.FromSeconds(2)) return 25;
        await Poll(Allowed, Empty);
        if (!connected || retries.IsRetrying || timer.Interval != PollInterval ||
            connection.ToolTip != null) return 26;

        // A delayed read should neither overlap another poll nor affect a new session.
        var late = new TaskCompletionSource<IReadOnlyList<UserNotification>>();
        var pending = Poll(Allowed, _ => late.Task);
        int reads = 0;
        await Poll(Allowed, ct => { reads++; return Empty(ct); });
        if (reads != 0 || !busy) return 27;
        Stop("Disconnect");
        StartListening();
        await Poll(Allowed, Empty);
        known!.Add(99);
        late.SetResult(Array.Empty<UserNotification>());
        await pending;
        if (!connected || busy || !known.Contains(99)) return 28;

        if (testDelivery.Visibility != System.Windows.Visibility.Visible) return 40;
        pendingTitle = "Delivery test abcd1234";
        if (!IsDeliveryCheck(TestSender, pendingTitle) || IsDeliveryCheck("Other", pendingTitle) ||
            IsDeliveryCheck(TestSender, "old")) return 37;
        queue.Enqueue(new Notice { App = TestSender, TestTitle = "old" });
        Next();
        if (popup != null || queue.Count != 0) return 38;
        queue.Enqueue(new Notice());
        await Poll(() => UserNotificationListenerAccessStatus.Denied, ct => { reads++; return Empty(ct); });
        if (reads != 0 || connected || timer.IsEnabled || known != null || queue.Count != 0) return 29;

        if (pendingTitle != null || testDelivery.Visibility != System.Windows.Visibility.Collapsed || IsDeliveryCheck(TestSender, null)) return 39;

        var stalled = new TaskCompletionSource<int>();
        CancellationToken token = default;
        try
        {
            await WindowsAsync.Within(ct => { token = ct; return stalled.Task; }, TimeSpan.FromMilliseconds(20));
            return 30;
        }
        catch (TimeoutException) { if (!token.IsCancellationRequested) return 31; }
        stalled.SetResult(1);

        var button = new CheckBox();
        DisplayStartup(button, StartupTaskState.Enabled);
        if (button.IsChecked != true) return 32;
        StartupUnavailable(button, StartupTaskState.Enabled, new TimeoutException());
        if (button.IsChecked != true || !Equals(button.Content, "Retry startup check")) return 33;
        DisplayStartup(button, StartupTaskState.DisabledByUser);
        if (button.IsChecked != false || !Equals(button.Content, "Startup in Windows")) return 34;
        DisplayStartup(button, StartupTaskState.EnabledByPolicy);
        if (button.IsChecked != true || !Equals(button.Content, "Startup (managed)")) return 35;
        DisplayStartup(button, StartupTaskState.DisabledByPolicy);
        if (button.IsChecked != false || !Equals(button.Content, "Startup (managed)")) return 36;
        return 0;
    }
}
