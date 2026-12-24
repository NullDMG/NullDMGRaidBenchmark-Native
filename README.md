# NullDMG / IL2CPP VM Raid Benchmark

This Unity project measures how **NullDMG / IL2CPP VM** affects client frame rate and frame time during a 256 vs. 256 MMORPG battle.

This repository provides the **Native baseline** for Windows x64 and Android ARM64. It uses Unity's standard IL2CPP toolchain. The VM package is separate.

## Battle scenario

Both teams start with 16 players and march for six seconds before combat begins. Reinforcements arrive every two seconds from second 8 through second 16, bringing each side to 256 players and three bosses. The bundled recording lets both builds process the same network messages in the same order.

## Play the scene

1. Open this folder in Unity Hub with **Unity 6000.0.85f2**.
2. Open `Assets/Emberfall.unity` and press **Play**. The bundled recording in `Assets/StreamingAssets/Vanguard.ndmg` works offline.
3. Use **1–4** for camera presets, **WASD** or middle drag to pan, right drag to orbit and the wheel to zoom. **Tab** cycles units, **Space** pauses, **R** restarts, **H** toggles the HUD and **F1** toggles statistics.

Use the standalone player for measurements. The Editor is for inspecting the scene.

## Build

Install Windows Build Support (IL2CPP), the Visual Studio C++ desktop tools and a Windows SDK. For Android, install Unity's Android Build Support with the SDK, NDK and OpenJDK, including Android API 35.

Select the platform in **File > Build Profiles** and switch to it. Run **NullDMG > Build Windows x64** or **NullDMG > Build Android ARM64**. Both use Release IL2CPP.

The build writes to a sibling directory named after the project with `-Output` appended. Keep the Windows executable and its data folders together.

| Target | File inside the output directory |
| --- | --- |
| Windows x64 | `Windows/NullDMG.exe` |
| Android ARM64 | `Android/NullDMG-Native.apk` |

## Run a Windows benchmark

Run the commands below in **PowerShell 7** from the project root. Build the Windows player first. The recorded benchmark needs no server.

```powershell
./Server/Run.ps1 Benchmark
```

The player runs at 1600 × 900 using Direct3D 11 with rendering enabled and VSync off. It warms up for 20 seconds, resets to the first packet and measures 120 seconds with a fixed camera. Keep the window size unchanged and let the player close automatically. Launch the executable directly for interactive playback.

## Run the local server

Install the **.NET 8 SDK**. The launcher builds `Server/RaidHost.csproj` in the sibling output directory. The server compiles the protocol and simulation files directly from `Assets/Combat`. Keep these folders together.

| Command | What it does |
| --- | --- |
| `./Server/Run.ps1 Verify` | Replays the bundled file without Unity and checks the event sequence and world state at each tick. |
| `./Server/Run.ps1 Record` | Starts the server, bots and a recorder without Unity. Saves a new `raid.ndmg`. |
| `./Server/Run.ps1 Live` | Starts the server, bots and the Windows player as a live observer. Captures the stream without a warmup. |
| `./Server/Run.ps1 Benchmark -Tape "D:\Captures\raid.ndmg"` | Benchmarks a recording you supply. Replace the example path with the file from a recording session. |

The server listens on `127.0.0.1:42690`. One bot process opens 512 TCP connections. One observer receives the authoritative stream at 30 ticks per second. Use `-Port 42691` with Live or Record if the default port is busy. Allow two minutes and leave the processes running until the launcher returns.

Use the same recording for every comparison. A fresh live session can differ because input arrival times vary.

## Compare Native and IL2CPP VM

Run this Native build and a separate build of the same project with IL2CPP VM enabled. Use the same device, Unity version, graphics settings and recording for both runs. Each build warms up for 20 seconds, then replays the full 120-second battle from the beginning.

On Windows, the launcher prints the path to each run's folder under `<project>-Output/Runs`. Open `run.json` for a rendered run. The CSV files contain the summary, phase breakdown and one-second timeline.

- Compare `fullBattleFps`, `fullBattleMeanMs` and `fullBattleP99Ms` for the sustained battle from second 28 to second 120. The `fps` field covers the entire measured run.
- Check that `complete` and `locked` are true, `steps` is 3600, `firstMismatch` is -1 and `pendingAtEnd` is 0.
- Before comparing performance, confirm that `sequence`, `state` and `forecastEnd` match across both builds.

## Run on Android

Use an ARM64 device running Android 8.0 or later. The APK is signed for local testing. With one authorized device connected and `adb` on PATH, run the following from the project root.

```powershell
$out = (Get-Location).Path + '-Output'
adb install -r "$out\Android\NullDMG-Native.apk"
```

Open **NullDMG Native** on the phone. Keep the app in the foreground until the results screen appears. The app replays the bundled recording with the same warmup and timing. It requests high refresh, but the device controls the actual refresh rate. Check both displayed refresh readings before comparing runs.

To copy the latest successful run, use the same PowerShell session.

```powershell
$remote = '/sdcard/Android/data/com.nulldmg.raid.nativeapp/files/Benchmarks'
$id = (adb shell cat "$remote/latest.txt").Trim()
if ($id -match '^\d{8}-\d{6}-\d{3}$') {
    New-Item -ItemType Directory -Force -Path "$out\Device" | Out-Null
    adb pull "$remote/$id" "$out\Device"
}
```
