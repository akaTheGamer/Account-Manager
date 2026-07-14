using System.Diagnostics;
using System.IO;

namespace AccountManager.Services;

public sealed class BrowserService
{
    public void Open(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            throw new ArgumentException("Only HTTP and HTTPS website links can be opened.", nameof(url));

        Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
    }

    public void ShowVaultFile(string vaultPath)
    {
        var directory = Path.GetDirectoryName(vaultPath)!;
        Directory.CreateDirectory(directory);
        if (File.Exists(vaultPath))
            Process.Start("explorer.exe", $"/select,\"{vaultPath}\"");
        else
            Process.Start("explorer.exe", $"\"{directory}\"");
    }
}
