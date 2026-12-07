# Aporia

Aporia is a VRChat client for MelonLoader (ML port). It ships two front ends backed by the same state:

- A desktop **ImGui overlay** (toggle with `Insert`): Players, Visuals, Safety, Misc, Utilities and Config tabs, plus an optional watermark / statistics HUD.
- A native in-game **Quick Menu** tab (`APORIA`) built on the ported VRTool button API.

## Build

The project targets `net6.0` and references the MelonLoader / Il2Cpp assemblies from a local VRChat install.

```powershell
dotnet build Aporia.csproj -c Release -p:GameDir="C:\Path\To\VRChat"
```

`GameDir` must point at an install that contains `MelonLoader\`, `UserLibs\ImGui.NET.dll` and `MelonLoader\Il2CppAssemblies\`. The output drops `Aporia.dll` into `$(GameDir)\Mods\`.

## Layout

- `src/AporiaMod.cs` — MelonLoader entry point
- `src/AporiaImGui.cs` — ImGui host / overlay
- `src/AporiaMenu.cs` — desktop overlay tabs
- `src/AporiaQm.cs` — Quick Menu tab
- `src/AporiaConfig.cs` — shared client state
- `src/vendor/` — ported VRTool / button API
- `assets/`, `Resources/` — embedded logo and sprites
- `standalone/` — standalone C++ (Win32 + DirectX 11 + ImGui) UI port, buildable and runnable without VRChat

## Standalone build

A standalone Windows C++ port of the UI ships in [`standalone/`](standalone/README.md):

```powershell
cmake -S standalone -B standalone/build -G "Visual Studio 18 2026" -A x64
cmake --build standalone/build --config Release
```

Run `standalone/build/Release/AporiaStandalone.exe`. `Insert` toggles the overlay and `F1` toggles the Quick Menu preview.

## Status

`ml` build 0.1.0. Many toggles are UI scaffolding; VRChat wiring lands module by module. The standalone port reproduces the UI, theme, config and branding only.
