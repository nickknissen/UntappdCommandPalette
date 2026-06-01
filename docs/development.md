# Development

## Build

```powershell
dotnet build .\UntappdCommandPalette.sln -c Debug
```

## Build an MSIX

```powershell
.\UntappdCommandPalette\build-msix.ps1 -Version 0.1.0 -Platforms x64
```

The package is written to:

```text
UntappdCommandPalette\bin\Release\msix\UntappdCommandPalette_0.1.0.0_x64.msix
```

## Deploy locally

The local deploy script follows the same flow as the other Command Palette extensions:

1. build MSIX
2. sign with the shared CmdPal signing certificate from 1Password
3. uninstall existing local package
4. install the new MSIX
5. relaunch Command Palette

```powershell
.\scripts\dev-deploy.ps1
```

Useful options:

```powershell
.\scripts\dev-deploy.ps1 -Version 0.1.0
.\scripts\dev-deploy.ps1 -Platform arm64
.\scripts\dev-deploy.ps1 -LaunchDelaySeconds 5
```

`-SkipSign` only builds and attempts to install an unsigned MSIX; Windows will reject it unless unsigned sideloading/trust is already handled locally.

## Uninstall

```powershell
.\scripts\uninstall.ps1
```

## Signing

```powershell
.\scripts\sign-local.ps1 -Path .\UntappdCommandPalette\bin\Release\msix\*.msix
```

This expects the 1Password CLI and the shared `Private/CmdPal Signing Cert` item.
