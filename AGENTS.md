# LAN Messenger continuation

The user chose one shared Git branch with separate Android, Windows and Linux status records.

The user also set a planning-first workflow: on receiving a new implementation task, produce a small-task plan with per-task status, dependencies, notes, acceptance criteria and testing tasks. Do not change application code, build a release, or execute the implementation until the user explicitly asks to start execution. Plan documents and status records may be prepared so another agent can take over.

## Persistent project folder layout preference

When creating or reorganizing a project, use the `project-folder-layout` skill. Default to a project parent with `source` (canonical source and only Git sync boundary), `outputs` (local build/release/test artifacts and caches), and `tools` (local utilities/configuration/secrets/reference data). Use plural `outputs`. Preserve existing work and paths required by build tools. Respect project-specific instructions: if Git is absent or prohibited, do not create it and clearly state that GitHub sync is not active.

- Read `PROJECT_STATUS.md` and the relevant `windows/STATUS.md`, `android/STATUS.md` or `linux/STATUS.md` before continuing platform work. `HANDOFF.md` is historical context, not a claim that every older feature exists identically on every platform.
- Identify each task as Windows, Android, Linux, or Shared. Keep platform-specific work scoped accordingly. Do not infer feature parity or automatically add missing features solely because they exist on another platform.
- Update the affected platform status after changes. Update the comparison when parity or compatibility changes. Separate implemented code, automated verification and actual device acceptance.
- For shared wire/protocol changes, review both implementations and run relevant interoperability checks. Platform UI-only changes do not require rebuilding the other app.
- Canonical source is `D:\Projects AI\LAN-Messenger\source` and is the only GitHub sync folder; local build/release outputs are in sibling `D:\Projects AI\LAN-Messenger\outputs`, with local tools/configuration in sibling `D:\Projects AI\LAN-Messenger\tools`. Keep one source tree; do not create duplicate platform repositories as an organizational shortcut.
- Keep the Android signing key private and preserve upgrade compatibility. Never include signing keys or `tools/private` in source archives.
- Latest user preference is local commits; push only when requested. Do not rename or reconfigure Git branches/remotes as part of routine status maintenance.
- Releases of every platform are sorted: the current one is in sibling `outputs/new/LAN-Messenger-<version>/` (Linux: `outputs/new/LAN-Messenger-Linux-<version-and-build>/`), every earlier one in `outputs/old/LAN-Messenger-<version>/`. Move the previous release of the same platform to `old` when a new one is validated; never delete it and leave nothing loose in `outputs`. The active checkout on this workstation is `D:\Projects AI\LAN-Messenger\LAN-Messenger\source`, with its sibling `outputs`; historical absolute paths elsewhere may refer to the earlier workstation layout. Do not create another repository to match those old paths.
