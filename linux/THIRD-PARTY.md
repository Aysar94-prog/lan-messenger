# Third-party components

This package reuses the project's existing cryptographic and media dependencies and
adds Avalonia's Linux desktop runtime. Preserve the installed assemblies and their
upstream license notices. Exact package versions are pinned in `LanMessenger.Linux.csproj`
and listed in the published `lan-messenger.deps.json`.

- .NET runtime — Microsoft, MIT: https://github.com/dotnet/runtime/blob/main/LICENSE.TXT
- Avalonia and Inter font integration — MIT: https://github.com/AvaloniaUI/Avalonia/blob/master/licence.md
- Inter typeface — SIL Open Font License: https://github.com/rsms/inter/blob/master/LICENSE.txt
- SkiaSharp — MIT, with Skia/BSD and native third-party notices: https://github.com/mono/SkiaSharp
- Bouncy Castle C# — MIT: https://github.com/bcgit/bc-csharp/blob/master/LICENSE.md
- SIPSorcery and transitive media packages — upstream license: https://github.com/sipsorcery-org/sipsorcery/blob/master/LICENSE.md
- HarfBuzzSharp — MIT, with native notices: https://github.com/mono/SkiaSharp

FFmpeg, PulseAudio utilities, GTK and Secret Service are distribution dependencies,
not bundled binaries. Their licenses and notices are installed by Linux Mint's package
manager under `/usr/share/doc`. No libwebrtc Windows static archive is shipped in
the Linux package. No signing keys, SSH keys, personal profiles or test fixtures belong
in the distributable.
