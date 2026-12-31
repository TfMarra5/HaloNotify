using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Runtime.InteropServices;
using Windows.UI.Notifications;
using Windows.UI.Notifications.Management;

partial class Halo
{
    void Stop(string message)
    {
        session++;
        timer.Stop();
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

    async Task Poll()
    {
        if (busy)
            return;
        busy = true;
        int token = session;
        try
        {
            var listener = UserNotificationListener.Current;
            if (listener.GetAccessStatus() != UserNotificationListenerAccessStatus.Allowed)
            {
                Stop("Access revoked.");
                return;
            }
            var items = await listener.GetNotificationsAsync(NotificationKinds.Toast);
            if (token != session)
                return;
            var previous = known;
            known = new HashSet<uint>(items.Select(x => x.Id));
            if (Suppress())
            {
                queue.Clear();
                if (showingLive)
                    popup?.Close();
                return;
            }
            if (previous == null)
                return;
            foreach (var item in items.Where(x => !previous.Contains(x.Id)).OrderBy(x => x.CreationTime))
            {
                if (session != token)
                    return;
                try
                {
                    var app = item.AppInfo;
                    string id = app.AppUserModelId;
                    if (muted.ContainsKey(id))
                        continue;
                    var notice = new Notice { App = id, Name = app.DisplayInfo.DisplayName, When = item.CreationTime };
                    if (!Private)
                    {
                        var binding = item.Notification.Visual.GetBinding(KnownNotificationBindings.ToastGeneric);
                        var lines = binding?.GetTextElements().Select(x => x.Text).ToArray() ?? Array.Empty<string>();
                        notice.Title = lines.FirstOrDefault() ?? "New notification";
                        notice.Body = string.Join(" ", lines.Skip(1));
                    }
                    try
                    {
                        using var stream = await app.DisplayInfo.GetLogo(new Windows.Foundation.Size(128, 128)).OpenReadAsync();
                        using var input = stream.AsStreamForRead();
                        var bitmap = new BitmapImage();
                        bitmap.BeginInit();
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        bitmap.StreamSource = input;
                        bitmap.EndInit();
                        notice.Icon = TrimLogo(bitmap);
                    }
                    catch (Exception) { /* Missing logos use the Halo ring. */ }
                    if (token != session)
                        return;
                    if (Private)
                        notice.Title = notice.Body = "";
                    if (!muted.ContainsKey(id))
                        queue.Enqueue(notice);
                }
                catch (Exception) { status.Text = "A notification could not be displayed."; }
            }
            Next();
        }
        catch (Exception) { if (token == session) Stop("Could not read notifications. Check access and reconnect."); }
        finally { busy = false; }
    }

    sealed class Notice
    {
        public string App = "", Name = "", Title = "", Body = "";
        public ImageSource? Icon;
        public DateTimeOffset When;
    }
    readonly Queue<Notice> queue = new Queue<Notice>();
    bool showingLive;

    void Next()
    {
        if (popup != null || queue.Count == 0 || (!timer.IsEnabled && !silentTest))
            return;
        if (Suppress())
        {
            queue.Clear();
            return;
        }
        while (queue.Count > 0 && muted.ContainsKey(queue.Peek().App))
            queue.Dequeue();
        if (queue.Count == 0)
            return;
        var item = queue.Dequeue();
        lastApp = new Notice { App = item.App, Name = item.Name };
        ShowCard(item.Name, item.Title, item.Body, item.Icon, item);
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
