# Install MCP Overlord

The app is a per-user MSI. It does not need an administrator account unless an older all-users install is still present. Ask the user before downloading or installing. Stop if they say no.

Release: **1.0.2** (`release_3`).

| File | URL |
| --- | --- |
| MSI | https://github.com/azus/mcp_overlord/releases/download/release_3/mcp_overlord-1.0.2-win-x64.msi |
| SHA256 | https://github.com/azus/mcp_overlord/releases/download/release_3/mcp_overlord-1.0.2-win-x64.msi.sha256 |

The hash file's first line starts with 64 hex characters. That is the SHA256 of the MSI.

Installed executable:

`%LocalAppData%\Apps\MCP Overlord\mcp_overlord.exe`

## Already installed

```powershell
$exe = Join-Path $env:LOCALAPPDATA "Apps\MCP Overlord\mcp_overlord.exe"
$installed = $null
if (Test-Path -LiteralPath $exe) {
    $raw = (Get-Item -LiteralPath $exe).VersionInfo.FileVersion
    if (-not $raw) { $raw = ((Get-Item -LiteralPath $exe).VersionInfo.ProductVersion -split '\+')[0] }
    $installed = [version](($raw -split '\s+')[0])
}
$release = [version]"1.0.2"
```

- Missing executable: install.
- `$installed -ge $release`: stop. Tell the user 1.0.2 or newer is already there.
- `$installed -lt $release`: tell the user the installed version and ask before upgrading. The same install command replaces the older per-user copy.

## Download and check

```powershell
$dir = Join-Path $env:TEMP "mcp-overlord-1.0.2"
New-Item -ItemType Directory -Force -Path $dir | Out-Null
$msi = Join-Path $dir "mcp_overlord-1.0.2-win-x64.msi"
$hashFile = "$msi.sha256"
Invoke-WebRequest -Uri "https://github.com/azus/mcp_overlord/releases/download/release_3/mcp_overlord-1.0.2-win-x64.msi" -OutFile $msi
Invoke-WebRequest -Uri "https://github.com/azus/mcp_overlord/releases/download/release_3/mcp_overlord-1.0.2-win-x64.msi.sha256" -OutFile $hashFile
Unblock-File -LiteralPath $msi
$expected = (Get-Content -Raw -LiteralPath $hashFile).Trim().Split()[0].ToLowerInvariant()
$actual = (Get-FileHash -Algorithm SHA256 -LiteralPath $msi).Hash.ToLowerInvariant()
if ($actual -ne $expected) { Remove-Item -LiteralPath $msi; throw "SHA256 mismatch. The MSI was not installed." }
```

A mismatch means stop. Do not install that file.

## Install

```powershell
$proc = Start-Process -FilePath msiexec.exe -ArgumentList @("/i", $msi, "/qb") -Wait -PassThru
$proc.ExitCode
```

Exit code 0 or 3010 means the install finished. Any other code means it failed. 1618 means another install is running; wait and try once.

This package installs for the current user into `%LocalAppData%\Apps\MCP Overlord`. If an older all-users copy is installed, `/qb` may not be able to remove it. In that case start the downloaded MSI by double-clicking it so Windows can ask for administrator permission, then continue for the current user.

## Smoke test

```powershell
$exe = Join-Path $env:LOCALAPPDATA "Apps\MCP Overlord\mcp_overlord.exe"
& $exe --help
```

Exit code 0 and usage text that mentions `--stdio` means the new build is running. `--help` exits before the window opens.

## If Windows blocks it

The installer is not code-signed. SmartScreen or antivirus software can warn about an app that sends mouse and keyboard input.

Tell the user the file is the MSI from https://github.com/azus/mcp_overlord/releases/tag/release_3 and that the SHA256 matched. They can choose More info, then Run anyway, on a SmartScreen prompt. Do not tell them to turn antivirus off. If they decline, stop.
