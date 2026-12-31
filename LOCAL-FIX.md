# kOS 1.2.1 for KSP 1.12.5

This branch starts at upstream tag `v1.2.1.0` (cf157ab). The assembly version remains 1.2.1.0 for compatibility. The patched file version is 1.2.1.1.

- A voice checks the Unity lifetime of its AudioSource before accessing it. It skips missing waveforms, invalid periods and destroyed clips. Stopping a queued note cancels the pending start.
- All settings readers recover from XML parse failures. kOS first moves the unreadable file to a unique `config.xml.invalid-*.bak` path beside the original, then asks KSP to save defaults. This preserves the broken file for inspection. Fresh settings keep telnet disabled. Valid settings are left alone.
- The vector label uses a screen-space UI Text instead of the GUIText API removed from Unity in KSP 1.12.5.

## Build and check

On Windows with Visual Studio C# build tools, point the script at KSP 1.12.5 with the original kOS 1.2.1.0 files installed. The game libraries, SharpZipLib and kOS.Safe are read locally.

```powershell
.\Build-LocalFix.ps1 -KspDir 'D:\KSP' -Test
```

The script compiles the source files listed in the kOS project using Roslyn. It leaves the game untouched. Specify `-Compiler` for a custom path to csc.exe. Only `src\kOS\bin\LocalFix\kOS.dll` is needed at runtime. With KSP closed, back up the original plugin and settings outside GameData, then replace `GameData\kOS\Plugins\kOS.dll`. Keep the upstream kOS.Safe.dll and other installation files. No manual changes to a working config.xml are needed.

The tests compile the real Voice and settings loader against small stand-ins. They cover 2,500,000 callbacks after audio teardown, normal playback, pause and release, stopped queued notes, a missing clip, missing and valid settings, zero-filled and truncated XML, and backup preservation. For a live check, load and unload a flight, stage the vehicle, verify audio, vector labels and toolbar persistence, and check KSP.log for recurring exceptions.

Distributed under the upstream GPL-3.0 terms in LICENSE.md.

