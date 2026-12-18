## v0.0.9
Base: ABC Input x86 v0.0.8, SHA256 ZIP f4203cedb150bf3daf49a3b5d09a108c5f7d28e0c935a838b7eeca850eb21447.
- Move download action to the upper header; simplify x86 UI.
- Retain existing WinForms native input, button-driven send, 16ms dock, and attachment identification behavior.
- Add standalone GitHub Releases updater with SHA256 validation, safe process replacement and restart.
- Add GitHub Actions x86 build and versioned release.
- Do not promise automatic Desktop attachment saving for every ChatGPT file preview.

## v0.0.10
Base: 45dca452faf1ec27cb10cbed91091ba681e210f5
- Restrict attachment recognition to filename buttons or sandbox-identified links; reject external URLs and generic download labels.
- Prefer last visible candidate; invoke unique preview download button only when matching filename is visible.
- Preserve existing Desktop save dialog handling. Direct downloads and preview closing are not verified.
- Align release workflow with renamed SourceCode branch. Input, docking and updater unchanged.
