using System.Threading;
using System.Windows;

namespace Strix300Control;

public partial class App : Application
{
    private const string MutexName = @"Local\Strix300Control_SingleInstance";
    private const string ShowEventName = @"Local\Strix300Control_ShowEvent";

    private Mutex? _mutex;
    private EventWaitHandle? _showEvent;
    private CancellationTokenSource? _waitCts;
    private MainWindow? _mainWindow;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _mutex = new Mutex(true, MutexName, out bool createdNew);
        if (!createdNew)
        {
            try
            {
                using var existing = EventWaitHandle.OpenExisting(ShowEventName);
                existing.Set();
            }
            catch
            {
                // Ignored if the other instance is still initializing or shutting down.
            }
            Shutdown();
            return;
        }

        _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
        _waitCts = new CancellationTokenSource();
        var token = _waitCts.Token;

        var startMinimized = e.Args.Any(a =>
            string.Equals(a, "--minimized", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(a, "-m", StringComparison.OrdinalIgnoreCase));

        _mainWindow = new MainWindow(startMinimized);
        MainWindow = _mainWindow;

        ThreadPool.QueueUserWorkItem(_ =>
        {
            var handles = new WaitHandle[] { _showEvent, token.WaitHandle };
            while (!token.IsCancellationRequested)
            {
                int idx = WaitHandle.WaitAny(handles);
                if (idx == 0)
                {
                    Dispatcher.BeginInvoke(() => _mainWindow?.RestoreFromTray());
                }
                else
                {
                    break;
                }
            }
        });

        if (!startMinimized)
        {
            _mainWindow.Show();
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _waitCts?.Cancel();
        _showEvent?.Dispose();
        _waitCts?.Dispose();
        _mutex?.ReleaseMutex();
        _mutex?.Dispose();
        base.OnExit(e);
    }
}
