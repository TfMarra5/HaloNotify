using System;
using System.Threading;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows;
using System.Runtime.InteropServices;
using Windows.UI.Notifications;
using Windows.UI.Notifications.Management;

partial class Halo
{
    readonly RetrySchedule retries = new RetrySchedule();
    static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(1);
    CancellationTokenSource? listening;
    bool connected;

    void StartListening()
    {
        if (listening != null) return;
        listening = new CancellationTokenSource();
        listen.Content = "Disconnect";
        listen.Foreground = Ink("#7DE6CE");
        connection.Text = "Connecting...";
        connection.Foreground = Ink("#A8D9FA");
        timer.Interval = PollInterval;
        timer.Start();
    }

    async Task Connect(bool manual)
    {
        if (!listen.IsEnabled || listening != null) return;
        if (!HasPackageIdentity())
        {
            status.Text = "Open the installed HaloNotify from Start to connect.";
            return;
        }
        if (manual)
        {
            listen.IsEnabled = false;
            try
            {
                if (WindowsNotifications.Access() != UserNotificationListenerAccessStatus.Allowed)
                {
                    var access = await UserNotificationListener.Current.RequestAccessAsync();
                    if (access != UserNotificationListenerAccessStatus.Allowed)
                    {
                        Stop("Allow notification access in Windows privacy settings.");
                        return;
                    }
                }
            }
            catch (Exception ex)
            {
                status.Text = $"Windows could not check access ({WindowsAsync.Error(ex)}). Try Connect again.";
                return;
            }
            finally { listen.IsEnabled = true; }
        }
        StartListening();
        await Poll();
    }

    void Stop(string message)
    {
        EndDeliveryCheck();
        var old = listening;
        listening = null;
        timer.Stop();
        old?.Cancel();
        old?.Dispose();
        busy = false;
        connected = false;
        retries.Reset();
        timer.Interval = PollInterval;
        queue.Clear();
        Connection(false);
        popup?.Close();
        popup = null;
        known = null;
        listen.Content = "Connect";
        listen.Foreground = Brushes.White;
        status.Text = message;
    }

    [DllImport("shell32.dll")]
    static extern int SHQueryUserNotificationState(out int state);
    bool Suppress()
    {
        if (silentTest || SHQueryUserNotificationState(out int state) != 0)
            return false;
        return state == 1 || (quiet.IsChecked == true && (state == 2 || state == 3 || state == 4));
    }

    Task Poll() => Poll(WindowsNotifications.Access, WindowsNotifications.Read);

    async Task Poll(Func<UserNotificationListenerAccessStatus> access,
        Func<CancellationToken, Task<IReadOnlyList<UserNotification>>> read)
    {
        var current = listening;
        if (current == null || busy) return;
        busy = true;
        var token = current.Token;
        try
        {
            if (access() != UserNotificationListenerAccessStatus.Allowed)
            {
                Stop("Notification access is off. Review Windows privacy settings and select Connect.");
                return;
            }
            var items = await WindowsAsync.Within(read, TimeSpan.FromSeconds(8), token);
            if (token.IsCancellationRequested) return;
            await ProcessSnapshot(items, token);
            if (token.IsCancellationRequested) return;
            if (!connected)
            {
                bool recovered = retries.IsRetrying;
                retries.Reset();
                timer.Interval = PollInterval;
                connected = true;
                Connection(true);
                status.Text = recovered ? "Reconnected. Listening locally." : "Listening locally. Windows controls native banners.";
            }
        }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            ScheduleRetry(ex);
        }
        catch (Exception) when (token.IsCancellationRequested) { /* Session closed. */ }
        finally
        {
            if (listening == current) busy = false;
        }
        if (!token.IsCancellationRequested && connected) Next();
    }

    void ScheduleRetry(Exception error)
    {
        connected = false;
        testDelivery.Visibility = Visibility.Collapsed;
        var delay = retries.NextDelay();
        timer.Interval = delay;
        connection.Text = "Reconnecting...";
        connection.Foreground = Ink("#FFD48A");
        setTray?.Invoke(false);
        var code = WindowsAsync.Error(error);
        connection.ToolTip = $"Last read error at {DateTime.Now:HH:mm:ss} ({code})";
        status.Text = $"Windows notification read failed ({code}). Retrying in {delay.TotalSeconds:0}s.";
        // Hold queued content until a fresh access check succeeds.
        if (showingLive) popup?.Close();
    }

    async Task ProcessSnapshot(IReadOnlyList<UserNotification> items, CancellationToken token)
    {
        var previous = known;
        var snapshot = new Dictionary<uint, UserNotification>();
        foreach (var item in items)
        {
            try { snapshot[item.Id] = item; }
            catch (Exception) { /* An individual toast may disappear during enumeration. */ }
        }
        known = new HashSet<uint>(snapshot.Keys);
        if (Suppress())
        {
            queue.Clear();
            if (showingLive) popup?.Close();
            return;
        }
        if (previous == null) return;

        var fresh = new List<Notice>();
        foreach (var pair in snapshot)
        {
            if (previous.Contains(pair.Key)) continue;
            if (token.IsCancellationRequested) return;
            try
            {
                var item = pair.Value;
                var app = item.AppInfo;
                string id = app.AppUserModelId;
                if (muted.ContainsKey(id)) continue;
                var notice = new Notice { App = id, Name = app.DisplayInfo.DisplayName, When = item.CreationTime };
                if (!Private || (id == TestSender && pendingTitle != null))
                {
                    var lines = WindowsNotifications.Text(item);
                    if (IsDeliveryCheck(id, lines.FirstOrDefault()))
                        notice.TestTitle = pendingTitle;
                    if (!Private)
                    {
                        notice.Title = lines.FirstOrDefault() ?? "New notification";
                        notice.Body = string.Join(" ", lines.Skip(1));
                    }
                }
                try
                {
                    var icon = await WindowsAsync.Within(ct => WindowsNotifications.ReadLogo(item, ct),
                        TimeSpan.FromSeconds(2), token);
                    notice.Icon = TrimLogo(icon);
                }
                catch (Exception) { /* Missing logos use the Halo ring. */ }
                if (token.IsCancellationRequested) return;
                fresh.Add(notice);
            }
            catch (Exception) { status.Text = "A notification could not be displayed."; }
        }
        foreach (var notice in fresh.OrderBy(n => n.When))
        {
            if (Private) notice.Title = notice.Body = "";
            if (!muted.ContainsKey(notice.App)) queue.Enqueue(notice);
        }
    }

    sealed class Notice
    {
        public string App = "", Name = "", Title = "", Body = "";
        public string? TestTitle;
        public ImageSource? Icon;
        public DateTimeOffset When;
    }
    readonly Queue<Notice> queue = new Queue<Notice>();
    bool showingLive;

    void Next()
    {
        if (popup != null || queue.Count == 0 || (!connected && !silentTest))
            return;
        if (Suppress())
        {
            queue.Clear();
            return;
        }
        while (queue.Count > 0)
        {
            var next = queue.Peek();
            bool expiredTest = next.TestTitle != null && !IsDeliveryCheck(next.App, next.TestTitle);
            if (!expiredTest && !muted.ContainsKey(next.App)) break;
            queue.Dequeue();
        }
        if (queue.Count == 0)
            return;
        var item = queue.Dequeue();
        if (item.TestTitle == null) lastApp = new Notice { App = item.App, Name = item.Name };
        try
        {
            ShowCard(item.Name, item.Title, item.Body, item.Icon, item);
            // Only a delivered notification should play a tone automatically.
            if (item.TestTitle == null) PlayTone();
        }
        catch (Exception ex)
        {
            popup?.Close();
            popup = null;
            showingLive = false;
            status.Text = $"Could not show a banner ({WindowsAsync.Error(ex)}).";
        }
    }

    [ComImport, Guid("2E941141-7F97-4756-BA1D-9DECDE894A3D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IApplicationActivationManager
    {
        void ActivateApplication([MarshalAs(UnmanagedType.LPWStr)] string appId, [MarshalAs(UnmanagedType.LPWStr)] string args, uint options, out uint pid);
    }
    void OpenSource(string id)
    {
        if (string.IsNullOrEmpty(id))
            return;
        try
        {
            var cls = Type.GetTypeFromCLSID(new Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C"));
            var manager = (IApplicationActivationManager)Activator.CreateInstance(cls);
            try
            {
                manager.ActivateApplication(id, "", 0, out _);
            }
            finally { Marshal.ReleaseComObject(manager); }
        }
        catch (Exception) { status.Text = "This app could not be opened. Check Windows Notification Center."; }
    }
}
