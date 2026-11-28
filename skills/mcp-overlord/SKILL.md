---
name: mcp-overlord
description: >-
  Drives a named Windows window from an AI agent: screenshots, mouse, and
  keyboard, through the MCP Overlord desktop app. Use when the user wants an
  agent to see or control a Windows application or game, or asks to install,
  configure, or connect MCP Overlord.
---

# MCP Overlord

Windows only. This skill does not contain the app. Install the MSI, write a `.overlord` file for the windows the user named, register one stdio server, then call the tools.

Do the steps in order. Read the matching reference file before each step. Ask the user before downloading or installing anything, and before the first click or keystroke into their window.

## 1. Install

Read [reference/install.md](reference/install.md).

The executable, after a normal install, is:

`%LocalAppData%\Apps\MCP Overlord\mcp_overlord.exe`

## 2. Write the configuration

Read [reference/config.md](reference/config.md).

Find the target window, write one `.overlord` file under `%LOCALAPPDATA%\mcp_overlord\`, and show the user the path. Opening that file in the GUI is optional and starts the HTTP listener (port 5000 unless the file says otherwise).

## 3. Register the server

Read [reference/clients.md](reference/clients.md).

Use `command` as the installed executable and `args` as `--stdio`, `--config`, and the absolute path of the file from step 2. `--stdio` without that file fails. Do not add `--elevate` or `--register-shell`.

The user has to reload or restart MCP in their client before the tools exist. One file can list several applications, so one server entry is enough.

## 4. Use the tools

1. `list_applications`
2. `get_application_description` when the list says a description exists
3. `launch_application` when the process is stopped and the entry is launchable
4. `take_screenshot` of the whole window
5. Click or type using pixels of that image (`coordinateSpace` `image`, the default)

`is_locked` reports the workstation lock. `lock` locks the screen. There is no unlock tool. While the screen is locked, mouse and keyboard tools fail.

The window opens minimized while stdio is running. Restore it from the taskbar to read the log. Standard output is only the protocol. HTTP and HTTPS settings in the file are not started in this mode.
