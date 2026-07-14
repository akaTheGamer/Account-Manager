using AccountManager.Models;

namespace AccountManager.Services;

public static class CredentialValidator
{
    public static bool TryValidateAndNormalize(CredentialEntry entry, out string error)
    {
        entry.Name = entry.Name.Trim();
        entry.Username = entry.Username.Trim();
        entry.WebsiteUrl = entry.WebsiteUrl.Trim();
        entry.Notes = string.IsNullOrWhiteSpace(entry.Notes) ? null : entry.Notes.Trim();

        if (string.IsNullOrWhiteSpace(entry.Name))
        {
            error = "Enter a name for this account.";
            return false;
        }
        if (string.IsNullOrWhiteSpace(entry.Username))
        {
            error = "Enter a username or email address.";
            return false;
        }
        if (string.IsNullOrEmpty(entry.Password))
        {
            error = "Enter a password.";
            return false;
        }
        if (!entry.WebsiteUrl.Contains("://", StringComparison.Ordinal))
            entry.WebsiteUrl = "https://" + entry.WebsiteUrl;
        if (!Uri.TryCreate(entry.WebsiteUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) ||
            string.IsNullOrWhiteSpace(uri.Host))
        {
            error = "Enter a valid HTTP or HTTPS website address.";
            return false;
        }

        entry.WebsiteUrl = uri.AbsoluteUri;
        error = string.Empty;
        return true;
    }
}
