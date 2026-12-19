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

## v0.0.11
Base: 535f8d2e44799b7cd2731ccd91a7c2fa84d3940b
- Check releases at startup and every 60 seconds; show green indicator; install only on user click.
- Preserve native IME open/conversion/sentence state on focus loss and restore only for matching keyboard layout; retain ImeMode.NoControl. Save state locally for restart.
- Attachment, send, docking and updater executable unchanged. Windows IME behavior requires real-device verification.

## v0.0.12
Base: c3acdedbf3dca123a6e391e91b9bb04ebef86750
- Move existing update button and green indicator to the right of the title row; remove separate update row. No update logic or IME changes.

## v0.0.13
Base: 250178ec26a56eb30c30819531934f5fcdc87a9e
- Six selectable persistent skins using a shared native WinForms theme renderer.
- On native input focus, select installed ABC layout if identifiable, request Chinese native mode and Chinese punctuation with half-width alphanumerics. No changes to other applications or Caps Lock.
- Preserve existing send, attachment, docking and update logic. Legacy IME compliance and visual appearance require Windows testing.

## v0.0.14
Base: 3854078abcd8c95ce913e77c71eb2da11b036494
- Remove header branding, compact update button to 88 px and place 128 px skin selector immediately to its left. Remove separate skin row. No behavior changes.

## v0.0.15
Base: 40ba9d331cfa7ac65ce46f307cfeeecbeae53076
- Retain the existing F green palette only; remove skin selector, other palettes and skin selection persistence. Keep shared renderer and all functional logic unchanged.

## v0.0.16
Base: 0601f48125a7fa88eee2409d313ebbfebc6605b9
- Redirect verified ChatGPT composer focus to helper when idle; reuse existing focus restoration and IME defaults.
- Replace existing composer text with helper draft before verified send.
- Add update button pulse, progress, retry and version tooltip; retain 60-second checks and manual install.
- Existing IME flags retained; legacy ABC behavior, attachment retention and focus timing require Windows verification.

## v0.0.17
Base: 8827afc2b0a1bbdaad92b68a95f12786fc718663
- Fix composer focus handoff using temporary Windows input-thread attachment, native SetFocus and foreground/keyboard focus verification; retry on subsequent existing timer ticks when composer remains focused.
- Preserve all other modules and existing IME settings. Windows runtime verification required.

## v0.0.18
Base: f341370358831816671ada0b130d5613d835c232
- Cache composer and send controls, refresh invalid controls; reverse focus handoff and bounded paste retries before a single send invocation.
- Embed selected B ABC badge icon from approved preview (64px source).
- IME, theme and update agent unchanged. Windows runtime testing required.

## v0.0.19
Base: fedc7b7cbd7ee57d9ab303174c0a5d3819b649bc
- Advance send immediately after paste; dedicated 35ms timer only while a send is pending. Keep elapsed-time retry spacing and six-second confirmation limits. Invoke send once per attempt; preserve draft on failure.
- Existing cached controls, IME, attachment, docking, icon and updater unchanged. Sub-second target requires Windows measurement.

## v0.0.20
Base: 3054f2f9675cd5b673cc6d86eb9da47a1ce2b51d
- Disable maximize and minimize window controls. Preserve docking and automatic hide/restore.

## v0.0.21
Base: 30690cba34854258f9c90ffc36e6f82a4709f3cd
- Hide intermediate send status messages and unify normal connected status. Keep existing send verification, retries, error messages, attachment and update status unchanged.

## v0.0.22
Base: c488e04f07ebf608efc48548c4343a0b14bfb951
- Text sending uses UI Automation ValuePattern.SetValue and existing InvokePattern only. No clipboard, simulated keys or explicit focus transfer in text write path. Preserve draft on unsupported direct write. Attachment paste and other modules unchanged.
- Chromium input-event compatibility requires live testing.

## v0.0.23
Base: 265d9fc9e7e3c06cab83170d87233e52b43bbbe9
- Recognize visible invokable attachment links even when Chromium hides sandbox URL; require confirmation for unverified or multiple candidates. Inspect additional accessibility metadata. Keep direct Invoke and existing preview/save flow. Text sending unchanged.

## v0.0.24
Base: dd001e31922d326666bfbd87c83270c0e8efe67f
- Temporary read-only UIA diagnostic button; local report with explicit save. No changes to send or download execution. Future operations must use direct APIs, no simulated input fallback.

## v0.0.25
Base: 6720a74548a9e9ae032f1364c2559b5ec618bca5
- Use observed Chinese UIA attachment preview button, selected tab, matching pane and file actions download button. Remove temporary diagnostics. Preserve send and existing save mechanism; verify save filename. No simulated input added.

## v0.0.26
Base: df564e628c769afbbfc083fd5a6d189e9e485169
- Resolve duplicate attachment tabs by selecting only the currently selected matching tab; preserve preview and save APIs.

## v0.0.27
Base: 537a5c9d81880e336e64cb29fef91afb40c3dec0
- Extend existing FindTarget name matching for ChatGPT Work; retain writable ValuePattern and unique match requirements. No send or download changes.
