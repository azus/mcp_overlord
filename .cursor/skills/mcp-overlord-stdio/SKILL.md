---
name: mcp-overlord-stdio
description: >-
  Connects Cursor to MCP Overlord over stdio so the agent can see and drive a
  configured Windows window. Use when the user mentions MCP Overlord, --stdio,
  a .overlord file, or controlling a configured application through this app.
---

# MCP Overlord over stdio

Register a command server. Do not use an HTTP `url`. The process speaks MCP on stdin and stdout.

The skill other agents install is [skills/mcp-overlord](../../../skills/mcp-overlord/SKILL.md). This file is the local one, including the repo build path.

## Launch

Installed executable:

`%LocalAppData%\Apps\MCP Overlord\mcp_overlord.exe`

Repo build, when the app is not installed: `mcp_overlord.exe` under `src/mcp_overlord/bin/Debug/net9.0-windows10.0.22621.0/`. Pass that file's absolute path as `command`.

Args:

1. `--stdio`
2. `--config`
3. Absolute path of a `.overlord` file that already loads in the app

```json
{
  "mcpServers": {
    "overlord": {
      "command": "C:\\Users\\me\\AppData\\Local\\Apps\\MCP Overlord\\mcp_overlord.exe",
      "args": ["--stdio", "--config", "C:\\path\\to\\game.overlord"]
    }
  }
}
```

`--stdio` without that file fails. The file must pass the app's own config check (`schemaVersion` 1 and the embedded schema). `--elevate` and `--register-shell` are rejected with `--stdio`.

The window opens minimized. Restore it from the taskbar to read the log. HTTP and HTTPS settings in the file are not started. Standard output is only the protocol.

## After it connects

1. `list_applications`
2. `get_application_description` when the list says a description exists
3. `launch_application` when the process is stopped
4. `take_screenshot` of the whole window
5. Click or type using pixels of that image (`coordinateSpace` `image`)

`is_locked` reports the workstation lock. `lock` locks the screen. There is no unlock tool. While the screen is locked, mouse and keyboard tools fail.
