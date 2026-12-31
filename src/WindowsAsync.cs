using System;
using System.Threading;
using System.Threading.Tasks;

// WinRT may stop responding while Windows resumes or services restart. Limit
// how long callers wait, even if the native operation ignores cancellation.
internal static class WindowsAsync
{
    internal static async Task<T> Within<T>(Func<CancellationToken, Task<T>> start,
        TimeSpan limit, CancellationToken session = default)
    {
        session.ThrowIfCancellationRequested();
        using var cancel = CancellationTokenSource.CreateLinkedTokenSource(session);
        var work = start(cancel.Token);
        if (work.IsCompleted) return await work;
        var deadline = Task.Delay(limit, cancel.Token);
        if (await Task.WhenAny(work, deadline) == work)
        {
            cancel.Cancel();
            return await work;
        }
        // A late completion must never update UI or deliver a stale notification.
        _ = work.ContinueWith(t => { _ = t.Exception; }, CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default);
        cancel.Cancel();
        session.ThrowIfCancellationRequested();
        throw new TimeoutException();
    }

    internal static string Error(Exception error) =>
        error is TimeoutException ? "timeout" : $"0x{error.HResult:X8}";
}
