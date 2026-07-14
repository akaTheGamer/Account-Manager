using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Threading;

namespace AccountManager.Services;

public sealed class SecureClipboardService : ISecureClipboardService
{
    private const uint GmemMoveable = 0x0002;
    private const uint CfUnicodeText = 13;
    private readonly DispatcherTimer _timer;
    private string? _ownedValue;

    public SecureClipboardService()
    {
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(30) };
        _timer.Tick += (_, _) => ClearIfOwned();
    }

    public void Copy(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        SetProtectedClipboardText(value);
        _ownedValue = value;
        _timer.Stop();
        _timer.Start();
    }

    public void ClearIfOwned()
    {
        _timer.Stop();
        if (_ownedValue is null)
            return;

        try
        {
            if (System.Windows.Clipboard.ContainsText() && System.Windows.Clipboard.GetText() == _ownedValue)
                System.Windows.Clipboard.Clear();
        }
        catch (COMException)
        {
            // Another process can briefly own the clipboard; never erase content we could not verify.
        }
        finally
        {
            _ownedValue = null;
        }
    }

    private static void SetProtectedClipboardText(string value)
    {
        if (!OpenClipboard(IntPtr.Zero))
            throw new Win32Exception(Marshal.GetLastWin32Error(), "The clipboard is currently unavailable.");

        try
        {
            if (!EmptyClipboard())
                throw new Win32Exception(Marshal.GetLastWin32Error());

            SetTextData(value);
            SetDwordFormat("CanIncludeInClipboardHistory", 0);
            SetDwordFormat("CanUploadToCloudClipboard", 0);
            SetDwordFormat("ExcludeClipboardContentFromMonitorProcessing", 1);
        }
        finally
        {
            CloseClipboard();
        }
    }

    private static void SetTextData(string value)
    {
        var bytes = System.Text.Encoding.Unicode.GetBytes(value + '\0');
        var handle = GlobalAlloc(GmemMoveable, (nuint)bytes.Length);
        if (handle == IntPtr.Zero)
            throw new Win32Exception(Marshal.GetLastWin32Error());

        var memory = GlobalLock(handle);
        if (memory == IntPtr.Zero)
        {
            GlobalFree(handle);
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        Marshal.Copy(bytes, 0, memory, bytes.Length);
        GlobalUnlock(handle);
        if (SetClipboardData(CfUnicodeText, handle) == IntPtr.Zero)
        {
            GlobalFree(handle);
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
    }

    private static void SetDwordFormat(string formatName, uint value)
    {
        var format = RegisterClipboardFormat(formatName);
        if (format == 0)
            throw new Win32Exception(Marshal.GetLastWin32Error());

        var handle = GlobalAlloc(GmemMoveable, sizeof(uint));
        if (handle == IntPtr.Zero)
            throw new Win32Exception(Marshal.GetLastWin32Error());

        var memory = GlobalLock(handle);
        if (memory == IntPtr.Zero)
        {
            GlobalFree(handle);
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        Marshal.WriteInt32(memory, unchecked((int)value));
        GlobalUnlock(handle);
        if (SetClipboardData(format, handle) == IntPtr.Zero)
        {
            GlobalFree(handle);
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
    }

    [DllImport("user32.dll", SetLastError = true)] private static extern bool OpenClipboard(IntPtr owner);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool CloseClipboard();
    [DllImport("user32.dll", SetLastError = true)] private static extern bool EmptyClipboard();
    [DllImport("user32.dll", SetLastError = true)] private static extern IntPtr SetClipboardData(uint format, IntPtr memory);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern uint RegisterClipboardFormat(string format);
    [DllImport("kernel32.dll", SetLastError = true)] private static extern IntPtr GlobalAlloc(uint flags, nuint bytes);
    [DllImport("kernel32.dll", SetLastError = true)] private static extern IntPtr GlobalLock(IntPtr memory);
    [DllImport("kernel32.dll", SetLastError = true)] private static extern bool GlobalUnlock(IntPtr memory);
    [DllImport("kernel32.dll", SetLastError = true)] private static extern IntPtr GlobalFree(IntPtr memory);
}
