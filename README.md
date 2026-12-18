# ChatGPT InputHelper
Unofficial 32-bit Windows native input helper for the official ChatGPT Windows app.

## Release
Run the GitHub Actions workflow `Build and publish Windows x86` on the `SourceCode` branch.
Download `ABCInput.exe` and `ABCUpdater.exe` from the same GitHub Release; keep both files together in a writable directory.

## Behavior
- Legacy Windows IME is controlled by Windows (`ImeMode.NoControl`), not by this application.
- Enter sends, Ctrl+Enter inserts newline. While IME is composing, Enter does not submit.
- Windows UI Automation identifies ChatGPT and invokes the existing send button. Image paste and drag/drop rely on the current clipboard code.
- The helper follows ChatGPT and docks at the right edge (v0.0.8 mechanism).
- The `下载附件` button is at the top; automatic saving to Desktop is **not guaranteed** for all ChatGPT views.
- On launch and every minute, checks the latest GitHub Release; shows a green indicator and installs only after clicking the update button. Before replacing, downloads and SHA256-verifies the new main EXE. Skips installation while a draft is present.
- The separate `ABCUpdater.exe` waits for the old process to exit, replaces it with rollback backup, starts the new EXE and deletes the old backup on success. Never modifies the official ChatGPT installation.

## Update rules
Bump `VERSION.txt`, `AssemblyVersion` and `AssemblyFileVersion` together, and commit a DIFF and hash comparison. Release assets are immutable; do not republish a tag.
