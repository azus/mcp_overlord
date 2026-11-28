# Register the stdio server

Use the installed executable and the absolute path of the `.overlord` file. In JSON, backslashes are escaped.

```text
command: %LocalAppData%\Apps\MCP Overlord\mcp_overlord.exe
args:    --stdio  --config  <absolute path of the .overlord file>
```

Do not pass `--elevate` or `--register-shell` with `--stdio`.

Merge into the client's existing MCP file. Do not overwrite other servers. If an entry named `overlord` already exists, update that entry. Tell the user to reload MCP after the edit. One `.overlord` file can list several applications, so do not add a second server for the same file.

Example paths below use `C:\\Users\\me\\...`. Substitute the real paths.

## Cursor

User-wide file: `%USERPROFILE%\.cursor\mcp.json`

Project file, only when the user wants it in one repo: `.cursor\mcp.json`

```json
{
  "mcpServers": {
    "overlord": {
      "command": "C:\\Users\\me\\AppData\\Local\\Apps\\MCP Overlord\\mcp_overlord.exe",
      "args": ["--stdio", "--config", "C:\\Users\\me\\AppData\\Local\\mcp_overlord\\notepad.overlord"]
    }
  }
}
```

Create the file with that object when it is missing. When it exists, add or replace only the `overlord` property inside `mcpServers`. Reload MCP from Cursor's MCP settings, or restart Cursor.

## Claude Code

Prefer user scope. The path is this machine's path, so project scope would write it into `.mcp.json` for the repo.

```powershell
claude mcp add --transport stdio --scope user overlord -- "C:\Users\me\AppData\Local\Apps\MCP Overlord\mcp_overlord.exe" --stdio --config "C:\Users\me\AppData\Local\mcp_overlord\notepad.overlord"
```

Everything after `--` is the server command. Claude's own flags stay before the name. If `overlord` is already registered, run `claude mcp remove --scope user overlord` and add it again. A new Claude Code session picks up the server. If `claude` is not on `PATH`, say so and use the generic block instead.

## VS Code and Copilot

Copilot in VS Code uses the same file. Workspace file: `.vscode\mcp.json`. Prefer the user file when the path is local to this machine (Command Palette: `MCP: Open User Configuration`).

```json
{
  "servers": {
    "overlord": {
      "type": "stdio",
      "command": "C:\\Users\\me\\AppData\\Local\\Apps\\MCP Overlord\\mcp_overlord.exe",
      "args": ["--stdio", "--config", "C:\\Users\\me\\AppData\\Local\\mcp_overlord\\notepad.overlord"]
    }
  }
}
```

The key is `servers`, and `type` is required. Reload the window or run `MCP: Restart Server`.

## Any other client

Give the user this block and tell them to put it in that client's MCP server list. Some clients call the top-level key `mcpServers`. Keep `command` and `args` as written.

```json
{
  "mcpServers": {
    "overlord": {
      "command": "C:\\Users\\me\\AppData\\Local\\Apps\\MCP Overlord\\mcp_overlord.exe",
      "args": ["--stdio", "--config", "C:\\Users\\me\\AppData\\Local\\mcp_overlord\\notepad.overlord"]
    }
  }
}
```
