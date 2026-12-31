using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using Windows.UI.Notifications;
using Windows.UI.Notifications.Management;

// All notification access requests stay on the UI thread. Only an explicit
// Connect click may ask Windows for permission.
internal static class WindowsNotifications
{
    internal static UserNotificationListenerAccessStatus Access() =>
        UserNotificationListener.Current.GetAccessStatus();

    internal static async Task<IReadOnlyList<UserNotification>> Read(CancellationToken cancellation)
    {
        return await UserNotificationListener.Current
            .GetNotificationsAsync(NotificationKinds.Toast).AsTask(cancellation);
    }

    internal static async Task<BitmapSource> ReadLogo(UserNotification item, CancellationToken cancellation)
    {
        var logo = item.AppInfo.DisplayInfo.GetLogo(new Windows.Foundation.Size(128, 128));
        using var stream = await logo.OpenReadAsync().AsTask(cancellation);
        using var input = stream.AsStreamForRead();
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.StreamSource = input;
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }

    internal static string[] Text(UserNotification item)
    {
        var binding = item.Notification.Visual.GetBinding(KnownNotificationBindings.ToastGeneric);
        return binding?.GetTextElements().Select(line => line.Text).ToArray() ?? Array.Empty<string>();
    }
}
