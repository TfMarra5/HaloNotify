using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Windows.UI.Notifications;

// Send a short-lived Windows toast through the same path as an incoming app
// notification. A successful Show() alone tells us nothing about delivery.
partial class Halo
{
    readonly Button testDelivery = new Button
    {
        Content = "Test delivery", Width = 108, Height = 36,
        Margin = new Thickness(0, 0, 8, 0),
        ToolTip = "Send a silent test through Windows to the monitor showing these settings."
    };
    readonly DispatcherTimer deliveryDeadline = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
    string? pendingTitle;
    const string TestTag = "HaloLiveTest";
    const string TestSender = "TfMarra5.HaloNotify_td4hpyqymdb2e!Halo";

    void BindDeliveryCheck(DockPanel panel)
    {
        StyleAction(testDelivery);
        DockPanel.SetDock(testDelivery, Dock.Right);
        panel.Children.Add(testDelivery);
        testDelivery.Click += (_, __) => StartDeliveryCheck();
        deliveryDeadline.Tick += (_, __) =>
            EndDeliveryCheck("No test banner appeared within 15 seconds. Check Windows notifications for HaloNotify.");
    }

    void StartDeliveryCheck()
    {
        if (!connected || pendingTitle != null || silentTest) return;
        if (muted.ContainsKey(TestSender) || Suppress() || popup != null || queue.Count != 0)
        {
            status.Text = "Wait for banners to clear and make sure HaloNotify is not muted or paused.";
            return;
        }
        try
        {
            var sender = ToastNotificationManager.CreateToastNotifier(TestSender);
            if (sender.Setting != NotificationSetting.Enabled)
            {
                status.Text = $"Windows notifications for HaloNotify are off ({sender.Setting}).";
                return;
            }
            pendingTitle = "Delivery test " + Guid.NewGuid().ToString("N").Substring(0, 8);
            var xml = new Windows.Data.Xml.Dom.XmlDocument();
            xml.LoadXml($"<toast><visual><binding template='ToastGeneric'><text>{pendingTitle}</text>" +
                "<text>Sent through Windows Notification Center.</text></binding></visual><audio silent='true'/></toast>");
            var toast = new ToastNotification(xml)
            {
                Tag = TestTag, SuppressPopup = true, ExpirationTime = DateTimeOffset.Now.AddSeconds(15)
            };
            sender.Show(toast);
            testDelivery.IsEnabled = false;
            deliveryDeadline.Start();
            status.Text = "Waiting for Windows to deliver the test notification...";
        }
        catch (Exception ex) { EndDeliveryCheck($"Windows could not send the test ({WindowsAsync.Error(ex)})."); }
    }

    bool IsDeliveryCheck(string sender, string? title) =>
        pendingTitle != null && sender == TestSender && title == pendingTitle;

    void EndDeliveryCheck(string? message = null)
    {
        deliveryDeadline.Stop();
        if (pendingTitle != null && !silentTest)
        {
            try { ToastNotificationManager.History.Remove(TestTag, "", TestSender); }
            catch (Exception) { /* The test expires automatically. */ }
        }
        pendingTitle = null;
        testDelivery.IsEnabled = true;
        if (message != null) status.Text = message;
    }
}
