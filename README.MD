# VISE.NET

Write C# mods for [VISE](https://github.com/letilav0/VISE) on Windows x64. `Vise.NET.asi` loads .NET 10 and runs managed mods alongside native plugins.

## Build

Install the x64 SDK in [global.json](global.json) and the x64 .NET 10 SDK for its runtime and app host pack. Install Visual Studio with Desktop development with C++. Use CMake 4.2+ with VS 2026 or CMake 3.24+ with VS 2022.

```powershell
git submodule update --init --recursive
./scripts/build.ps1 -OfflineSmoke
```

This builds Release with VS 2026 and runs the SDK host and ABI tests without the game. For VS 2022, pass `-Preset windows-x64-vs2022`. For Debug, pass `-Configuration Debug`.

## Install

Install VISE v0.3.2 in the runner first. With the runner closed, open `out/native/windows-x64-vs2026/VISE.NET.Host.Native/Release/`. Copy `Vise.NET.asi`, `nethost.dll`, the three `VISE.NET.*.dll` files, and the managed host's `.deps.json` and `.runtimeconfig.json` into VISE's `plugins/` directory.

To try the example, copy the output's `managed-mods/` folder into `plugins/` as well. On launch, look for `[HelloWorld] Loaded`. Once VISE dispatches a script tick, look for `[HelloWorld] First tick.` in the console or `vise.log`.

## Write a mod

Start with [HelloWorld](examples/HelloWorld/HelloWorld.cs). Reference [VISE.NET.SDK](VISE.NET.SDK/VISE.NET.SDK.csproj) from a .NET 10 class library and implement `IViseMod` in a public class with a parameterless constructor. Put the compiled DLL in `plugins/managed-mods/` and restart the runner.

`ViseHost` provides logging, capability checks, and native-name lookup. Gameplay invocation and hot reload are still pending.

## Update the bindings

```powershell
./scripts/generate-bindings.ps1
./scripts/generate-bindings.ps1 -Check
```

The generator reads the pinned submodule's `vise.h`. See [hosting and ABI notes](docs/architecture.md) before changing the bridge.
