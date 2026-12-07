# Aporia Standalone (C++ / DirectX 11)

A standalone Windows port of Aporia's UI layer: the same menu, theme, config
state, watermark and branding as the C# client, rendered with **Win32 + DirectX
11 + Dear ImGui**. It runs as a normal desktop application and needs no game,
no injection and no VRChat install.

This is the **UI/state** port. The C# client's feature toggles are UI
scaffolding, so there is no game logic to port yet; a clean `IGameBridge`
interface (`src/IGameBridge.h`) is the seam where real game data will plug in.

## Build

Requirements:

- Visual Studio 2022/2026 with the **Desktop development with C++** workload
- CMake 3.20+
- Internet access on the first configure (Dear ImGui is fetched automatically)

```powershell
cmake -S standalone -B standalone/build -G "Visual Studio 18 2026" -A x64
cmake --build standalone/build --config Release
```

If you use VS 2022 instead, swap the generator:

```powershell
cmake -S standalone -B standalone/build -G "Visual Studio 17 2022" -A x64
```

The executable is written to:

```
standalone/build/Release/AporiaStandalone.exe
```

The build copies `assets/aporia_logo.png` and `assets/aporia_mark.png` next to
the executable. A source-tree fallback (`standalone/../assets`) is baked in, so
running from the build tree also works.

## Run

Launch `AporiaStandalone.exe`.

| Key | Action |
| --- | --- |
| `Insert` | Toggle the main overlay |
| `F1` | Toggle the Quick Menu preview |
| Mouse | Move / resize windows normally |

The watermark / statistics bar is top-left; the tabbed overlay opens at 80,80;
the Quick Menu preview opens at 670,80.

## What is ported 1:1

- `AporiaTheme` — exact colours, rounding, padding and spacing (`#a75cf6` accent)
- `AporiaConfig` — every state field and default value
- `AporiaMenu` — HUD watermark/stat line and the Players, Visuals, Safety, Misc,
  Utilities and Config tabs, with the original labels and layout
- `AporiaQm` — the full Quick Menu tab as a preview window: Visuals, the complete
  Safety grid, Misc, and the “Open overlay” action
- Branding — the generated `aporia_logo.png` and `aporia_mark.png`

Added for the standalone build:

- Real config persistence: **Save / Load / Reset** write `aporia.cfg` next to the
  executable. The accent picker recolours accent-driven widgets live.
- Debug log at `aporia.log` next to the executable.
- `IGameBridge` + `StubGameBridge` (reports “not connected”), wired into the
  Players tab.

## Layout

```
standalone/
  CMakeLists.txt
  src/
    main.cpp          Win32 + D3D11 + ImGui host, hotkeys, render loop
    AporiaConfig.h/.cpp
    AporiaTheme.h/.cpp
    AporiaAssets.h/.cpp   WIC PNG -> D3D11 texture
    AporiaMenu.h/.cpp
    AporiaQm.h/.cpp
    IGameBridge.h
    Log.h/.cpp
```

## Not included

No game hooks, no injection, no ESP/chams/tracer renderer, no VRChat-specific
runtime. Those require per-version reverse engineering and are out of scope for
this standalone UI port.
