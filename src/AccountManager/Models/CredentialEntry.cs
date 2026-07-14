namespace AccountManager.Models;

public sealed class CredentialEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string WebsiteUrl { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset ModifiedAt { get; set; } = DateTimeOffset.UtcNow;

    public CredentialEntry Clone() => new()
    {
        Id = Id,
        Name = Name,
        WebsiteUrl = WebsiteUrl,
        Username = Username,
        Password = Password,
        Notes = Notes,
        CreatedAt = CreatedAt,
        ModifiedAt = ModifiedAt
    };
}
