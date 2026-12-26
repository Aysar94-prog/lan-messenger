# LAN Messenger for Linux Mint — 3.3.3

Native Linux desktop client, built from the LAN Messenger 3.3.3 engine. Primary target:
Linux Mint 22.x x64. The first release, 3.1.0, was tested on Linux Mint 22.3 XFCE/X11; 3.3.3 was built on
Windows and has not run on Linux yet. See RELEASE-NOTES-LINUX-3.3.3.md and `linux/STATUS.md`.

## Install

Install the supplied package from the folder containing it:

```sh
sudo apt install ./lan-messenger_3.3.3_amd64.deb
```

Quit the running app first when you update. Your identity, history and keyring entry stay as they are.

Launch **LAN Messenger** from the application menu, or run `lan-messenger`.
No separate .NET installation is needed; .NET runtime 9.0.22 is bundled. The self-contained portable archive can
also be extracted and launched with `./lan-messenger`, provided the dependencies
listed in the .deb are installed. A desktop Secret Service keyring must be available
and unlocked (Mint's Passwords and Keys/gnome-keyring).

## Connect

Keep devices on the same reachable local network. Use Add by IP if discovery does
not find the other device. Compare the COMPLETE safety code on both devices and
verify only when they match. Both devices must verify one another.

Text, Unicode, receipts, groups, membership/ownership changes, avatars, local clear,
offline queueing, ordinary/Fast files, folder ZIPs and voice-message formats use the
existing Windows/Android protocols. A file selection shows a confirmation before
send. Fast file payload bytes are plaintext; their authorization remains protected
by verified TLS. Folders are sent as ZIP attachments, not extracted automatically.

The Linux audio adapter uses PulseAudio/PipeWire; video uses local FFmpeg VP8 with
an independent DTLS/SRTP connection. Camera capture is consent-gated. Missing camera
hardware must report an error; a successful synthetic video test does not establish
physical camera acceptance. Linux uses the first video device. Front/rear camera
selection and remote speaker-route changes are not provided in this initial port.
Trusted call permissions are per verified contact, under Call access. Normal outgoing
calls use an explicit incoming prompt; granting auto-answer can change that behavior.

## Data and removal

The default profile is `~/.local/share/lan-messenger` (or the XDG application-data
location). A private lock prevents a second instance for the same profile. New data
files are private to the Unix user. Linux encrypts identity/history keys using an
AES-GCM key held in the desktop Secret Service. Keep both your data and keyring;
restoring only the encrypted files does not restore access. This does not migrate
Windows DPAPI data or Android Keystore data.

```sh
sudo apt remove lan-messenger
```

Uninstalling removes program files and retains the user's profile/keyring. Deleting
the profile or keyring manually can permanently lose identity and history.

## Build and verification

Requires the SDK pinned by `global.json` (9.0.305), network access for the pinned
Avalonia/Linux runtime packages, and Python 3 (with Pillow, or ImageMagick) for the packages.

```sh
bash linux/build.sh
bash linux/package.sh
```

Generated output lives in sibling `outputs/.build/linux-release`. On Windows, run the `dotnet publish` line of
`build.sh` with `-o <build root>/app`, then `python linux/package.py <build root>`; the packages are the same kind.
`tests/LinuxWindow` starts the real Linux window on Windows with a stand-in for the keyring. For diagnostics,
use an isolated disposable profile, never your production data:

```sh
./lan-messenger --self-test --data-dir /tmp/lan-messenger-check-unique
```

The self-test uses isolated encrypted profiles, loopback peers, physical Pulse audio
input and synthetic VP8 video. It does not prove audible microphone/speaker quality
or a physical camera call. See `linux/STATUS.md` for exact acceptance results.

Ports: UDP 43871 discovery, TCP 43872 messaging/TLS, negotiated temporary TCP Fast
payload ports, and negotiated UDP WebRTC media. Router isolation/firewall policy can
block peers. The application does not change firewall rules or contact cloud servers.

The optional `tests/LinuxInterop/run.py` drives a Windows test peer and this Linux
client's isolated diagnostic peer. `--tunnel` explicitly uses temporary SSH TCP forwards
when Windows inbound firewall policy blocks the test process; report that distinction.
