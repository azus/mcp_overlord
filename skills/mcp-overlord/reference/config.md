# Write a .overlord file

The file is JSON with the extension `.overlord`. This build accepts `schemaVersion` 1 only. The loader rejects unknown properties, so use only the fields below.

Save it under `%LOCALAPPDATA%\mcp_overlord\`. Create that folder if it is missing. One file can hold every application the user asked for. Pick a file name from the target, such as `notepad.overlord`.

## Fields

Root:

| Field | Required | Rule |
| --- | --- | --- |
| `schemaVersion` | yes | Number `1`, not a string. |
| `applications` | yes | Array. Names must be unique. |
| `server` | no | Leave it out. `--stdio` does not start HTTP. The GUI uses port 5000 on `127.0.0.1` when this object is missing. |

Each application:

| Field | Required | Rule |
| --- | --- | --- |
| `name` | yes | Non-empty. The tools use this string. |
| `executable` | yes | Absolute path of the `.exe`, including the file name. |
| `windowTitle` | yes | Case-insensitive substring of the window title. |
| `processName` | no | Process name without `.exe`. Defaults to the executable's file name. Set it when two windows share a title. |
| `parameters` | no | One command-line string, quotes preserved. |
| `workingDirectory` | no | Absolute, or relative to the `.overlord` file. Omitted means the executable's folder. |
| `description` | no | Shown by `get_application_description`. Say what the agent should do. |
| `clickBackend` | no | `mouseEvent` (default) or `sendInput`. Use `sendInput` when clicks do nothing in a game. |

## Find the window

Ask which application or game to control. Then list visible top-level windows:

```powershell
Get-Process | Where-Object { $_.MainWindowTitle } | ForEach-Object {
    $path = $null
    try { $path = $_.Path } catch {}
    [pscustomobject]@{
        Id = $_.Id
        ProcessName = $_.ProcessName
        MainWindowTitle = $_.MainWindowTitle
        Path = $path
    }
}
```

Some windows do not appear here. If the user's target is missing, ask them for the window title and the executable path.

Choose `windowTitle` as a short stable substring. A title that includes a document name will change; use the part that stays, such as `Notepad`. Set `processName` to `ProcessName` from the same row when another window could contain that substring.

`Path` is `executable`. Skip a row whose `Path` is empty.

## Minimal file

```json
{
  "schemaVersion": 1,
  "applications": [
    {
      "name": "Notepad",
      "executable": "C:\\Windows\\System32\\notepad.exe",
      "windowTitle": "Notepad"
    }
  ]
}
```

## Game file

Two entries can share a title when `processName` differs. `sendInput` is the usual choice for a game that ignores the default mouse events.

```json
{
  "schemaVersion": 1,
  "applications": [
    {
      "name": "Game",
      "executable": "C:\\Games\\Example\\Example.exe",
      "parameters": "-windowed",
      "workingDirectory": "C:\\Games\\Example",
      "windowTitle": "Example",
      "processName": "Example",
      "clickBackend": "sendInput",
      "description": "Launch the game, then click Play."
    }
  ]
}
```

## Write it

Escape backslashes in JSON (`\\`). Use a number for `schemaVersion`. Do not add fields that are not in the table.

```powershell
$dir = Join-Path $env:LOCALAPPDATA "mcp_overlord"
New-Item -ItemType Directory -Force -Path $dir | Out-Null
$path = Join-Path $dir "notepad.overlord"
$utf8 = New-Object System.Text.UTF8Encoding $false
[System.IO.File]::WriteAllText($path, $json, $utf8)
```

Tell the user the full path.

## Optional review in the GUI

Opening the file starts the window and the HTTP listener on port 5000 (or whatever `server.httpPort` says). Something else may already be using that port. The listener then stays stopped and the window still opens. Closing the window stops that listener. The stdio server registered later does not use the port.

```powershell
$exe = Join-Path $env:LOCALAPPDATA "Apps\MCP Overlord\mcp_overlord.exe"
Start-Process -FilePath $exe -ArgumentList @($path)
```

Ask before launching the GUI. The user can also open MCP Overlord from the Start menu and use Load.
