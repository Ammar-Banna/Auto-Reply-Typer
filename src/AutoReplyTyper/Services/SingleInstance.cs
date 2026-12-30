using System.Windows;
using AutoReplyTyper.Views;

namespace AutoReplyTyper.Services;

/// <summary>Keeps one copy running. Starting the program again shows the panel that is already there.</summary>
sealed class SingleInstance
{
    const string Name = @"Local\AutoReplyTyper-6C0E3B52";

    readonly Mutex _mutex; // held until the process ends
    readonly EventWaitHandle _showRequest;

    SingleInstance(Mutex mutex, EventWaitHandle showRequest) => (_mutex, _showRequest) = (mutex, showRequest);

    /// <summary>Null when another copy is running.</summary>
    public static SingleInstance? TryClaim()
    {
        try
        {
            var mutex = new Mutex(true, Name, out var isFirst);
            var showRequest = new EventWaitHandle(false, EventResetMode.AutoReset, Name + "-show");
            if (isFirst) return new(mutex, showRequest);

            Native.AllowSetForegroundWindow(Native.ASFW_ANY);
            showRequest.Set();
        }
        catch (UnauthorizedAccessException)
        {
            // The other copy was started as administrator, so this one may not signal it.
            Alert.Show(App.Text("AlreadyRunning"), MessageBoxImage.Information);
        }
        return null;
    }

    /// <summary>The callback runs on a thread pool thread.</summary>
    public void OnShowRequested(Action show) =>
        ThreadPool.RegisterWaitForSingleObject(_showRequest, (_, _) => show(), null, Timeout.Infinite, executeOnlyOnce: false);
}
