using AccountManager.Models;

namespace AccountManager.Services;

public sealed class CredentialRepository : ICredentialRepository
{
    private readonly List<CredentialEntry> _entries = [];

    public IReadOnlyList<CredentialEntry> All => _entries;

    public void ReplaceAll(IEnumerable<CredentialEntry> entries)
    {
        _entries.Clear();
        _entries.AddRange(entries.Select(x => x.Clone()));
    }

    public void Add(CredentialEntry entry)
    {
        if (_entries.Any(x => x.Id == entry.Id))
            throw new InvalidOperationException("An entry with that identifier already exists.");
        _entries.Add(entry.Clone());
    }

    public void Update(CredentialEntry entry)
    {
        var index = _entries.FindIndex(x => x.Id == entry.Id);
        if (index < 0)
            throw new KeyNotFoundException("Credential entry not found.");
        _entries[index] = entry.Clone();
    }

    public bool Delete(Guid id)
    {
        var index = _entries.FindIndex(x => x.Id == id);
        if (index < 0)
            return false;
        _entries.RemoveAt(index);
        return true;
    }

    public IReadOnlyList<CredentialEntry> Search(string? query)
    {
        var normalized = query?.Trim();
        var source = string.IsNullOrWhiteSpace(normalized)
            ? _entries
            : _entries.Where(x =>
                x.Name.Contains(normalized, StringComparison.OrdinalIgnoreCase) ||
                x.WebsiteUrl.Contains(normalized, StringComparison.OrdinalIgnoreCase) ||
                x.Username.Contains(normalized, StringComparison.OrdinalIgnoreCase));

        return source.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase).Select(x => x.Clone()).ToList();
    }

    public void Clear()
    {
        foreach (var entry in _entries)
        {
            entry.Password = string.Empty;
            entry.Username = string.Empty;
            entry.Notes = null;
        }
        _entries.Clear();
    }
}
