# ARC Norbanner shell patch

ARC Ecosystem 0.0.1 uses a lightly modified Norbanner 0.2.45. Norbanner is by the Norbanner and Muelle contributors (MIT); see LICENSE-Norbanner.txt. This root is a third-party patch, not a replacement for upstream licensing or branding references.

Upstream release: https://github.com/NobodyNot543/Norbanner/releases/tag/v0.2.45
Source: https://github.com/NobodyNot543/Norbanner/archive/refs/tags/v0.2.45.zip
Commit (tag): 0130c7a

Prerequisites: 64-bit Windows, Rust stable with MSVC toolchain, Visual Studio C++ Build Tools; Git; Node.js and pnpm for settings UI development (not required for shell only). Install upstream Norbanner using its official v0.2.45 installer separately to obtain settings and dependencies. Do not copy private user settings or disable Windows protections.

From the folder containing this README, use PowerShell:
```powershell
$patchDir = (Get-Location).Path
git clone --depth 1 --branch v0.2.45 https://github.com/NobodyNot543/Norbanner.git norbanner-src
Set-Location norbanner-src
git apply --check (Join-Path $patchDir 'norbanner-v0.2.45-arc.patch')
git apply (Join-Path $patchDir 'norbanner-v0.2.45-arc.patch')
Copy-Item -LiteralPath (Join-Path $patchDir 'assets/norbanner.ico') -Destination assets/brand/norbanner.ico
Copy-Item -LiteralPath (Join-Path $patchDir 'assets/norbanner-1024.png') -Destination assets/brand/norbanner-1024.png
cargo build --locked --release -p norbanner
```
The compiled shell is target/release/norbanner.exe. Before installing it, stop the upstream shell, back up its executable, and place the compiled shell in the original Norbanner program directory. Do not overwrite a user's shell.json, widgets.json or other settings.

Changes: display ARC branding, omit the primary-monitor duplicate neon border, hide only the recycle-bin desktop icon without changing its contents, and label ARC/Norbanner settings in the toolbar. The existing music executable annotation recognizes a suffix of ARC Identity/Music/Arc.exe; launcher integrations in a different directory may adjust this suffix. The brand icon and PNG are the original ARC Reactor assets, not copies of the stock Norbanner logo.

Keep any full upstream source or packaged assets under their own licenses. No upstream binary or font files are distributed here. Official stock installer: https://github.com/NobodyNot543/Norbanner/releases/download/v0.2.45/Norbanner-Setup.exe