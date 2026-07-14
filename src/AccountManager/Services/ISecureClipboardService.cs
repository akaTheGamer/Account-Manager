namespace AccountManager.Services;

public interface ISecureClipboardService
{
    void Copy(string value);
    void ClearIfOwned();
}
