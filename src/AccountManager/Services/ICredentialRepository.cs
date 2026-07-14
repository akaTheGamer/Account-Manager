using AccountManager.Models;

namespace AccountManager.Services;

public interface ICredentialRepository
{
    IReadOnlyList<CredentialEntry> All { get; }
    void ReplaceAll(IEnumerable<CredentialEntry> entries);
    void Add(CredentialEntry entry);
    void Update(CredentialEntry entry);
    bool Delete(Guid id);
    IReadOnlyList<CredentialEntry> Search(string? query);
    void Clear();
}
