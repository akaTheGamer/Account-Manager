# Account Manager

A local Windows 10/11 password vault with one master password, encrypted storage, protected clipboard copying, website shortcuts, search, and password generation.

## Download

Download the latest Windows installer from the [GitHub Releases page](https://github.com/akaTheGamer/Account-Manager/releases/latest).

## Run from source

Requirements: Windows x64 and the .NET 9 SDK.

```powershell
dotnet run --project .\src\AccountManager\AccountManager.csproj
```

On first launch, create a master password of at least 12 characters. There is intentionally no recovery mechanism. The encrypted vault is stored at `%LOCALAPPDATA%\AccountManager\vault.json`; the app can open that location from its header.

## Security behavior

- The entire vault is encrypted with AES-256-GCM.
- The encryption key is derived with PBKDF2-HMAC-SHA256, a random 256-bit salt, and 600,000 iterations.
- Every save uses a new nonce and atomically replaces the previous encrypted file.
- Copied credentials are marked as excluded from Windows clipboard history and cloud clipboard, then conditionally cleared after 30 seconds.
- The vault locks after five minutes without keyboard or mouse activity, when minimized, or when **Lock** is selected.
- Changing the master password re-encrypts both the primary vault and its backup; the old password cannot unlock either file.

## Build and test

```powershell
dotnet test .\AccountManager.slnx -c Release
.\build.ps1 -SkipInstaller
```

The publish command creates a self-contained Windows x64 application under `artifacts\publish`.

To also create `artifacts\installer\AccountManager-Setup.exe`, install Inno Setup 6 and run:

```powershell
winget install --id JRSoftware.InnoSetup --exact --scope user
.\build.ps1
```

The installer is per-user, creates a Start-menu shortcut, offers an optional desktop shortcut, and deliberately leaves the encrypted vault in place when the application is uninstalled.

## Manual UI verification

1. Create a vault, restart, and confirm both successful and failed unlock behavior.
2. Add, edit, search, open, copy, reveal, and delete an account.
3. Confirm generated passwords meet the selected length and character options.
4. Confirm copied values do not appear under `Win+V`, clear after 30 seconds when unchanged, and remain untouched if another value was copied afterward.
5. Minimize the unlocked app and confirm it returns locked; also confirm the five-minute inactivity lock.
6. Switch the Windows app theme and confirm the open application follows it.
7. Change the master password and confirm the old password no longer works after restart.
