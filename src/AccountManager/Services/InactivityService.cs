using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace AccountManager.Services;

public sealed class InactivityService : IDisposable
{
    private readonly Window _window;
    private readonly Func<bool> _isActive;
    private readonly Action _onTimeout;
    private readonly DispatcherTimer _timer;

    public InactivityService(Window window, Func<bool> isActive, Action onTimeout)
    {
        _window = window;
        _isActive = isActive;
        _onTimeout = onTimeout;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(5) };
        _timer.Tick += OnTimeout;
        _window.PreviewKeyDown += OnActivity;
        _window.PreviewMouseDown += OnActivity;
        _window.PreviewMouseMove += OnActivity;
        _window.StateChanged += OnStateChanged;
        Reset();
    }

    public void Reset()
    {
        _timer.Stop();
        if (_isActive()) _timer.Start();
    }

    private void OnActivity(object sender, InputEventArgs e)
    {
        if (_isActive()) Reset();
    }

    private void OnStateChanged(object? sender, EventArgs e)
    {
        if (_window.WindowState == WindowState.Minimized && _isActive())
            _onTimeout();
    }

    private void OnTimeout(object? sender, EventArgs e)
    {
        _timer.Stop();
        if (_isActive()) _onTimeout();
    }

    public void Dispose()
    {
        _timer.Stop();
        _window.PreviewKeyDown -= OnActivity;
        _window.PreviewMouseDown -= OnActivity;
        _window.PreviewMouseMove -= OnActivity;
        _window.StateChanged -= OnStateChanged;
    }
}
