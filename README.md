# SimpleFastGarage

A lightweight quality-of-life mod for **Car Mechanic Simulator 2021**, designed to speed up repetitive garage operations while preserving the original gameplay experience.

## Features

| Feature | Original | Modded |
|---|---|---|
| Car lift animations | Normal speed | 4x faster |
| Exterior washing | 5 seconds | 2 seconds |
| Interior cleaning | 5 seconds | 2 seconds |
| Cleaning sound effects | Normal speed | Synchronized with accelerated animations |
| Part mounting and unmounting | Original | Unchanged |
| Bolt animations | Original | Unchanged |
| Inventory management | Original | Unchanged |

All features are automatically enabled when the game starts. No hotkeys, manual activation, or configuration required.

## Design Philosophy

SimpleFastGarage focuses exclusively on reducing unnecessary waiting times without compromising the original mechanics of the game.

- Smooth accelerated animations.
- All four car lift transitions supported.
- Synchronized cleaning animations and sound effects.
- No instant part mounting or unmounting.
- No global game speed modifications.
- No unnecessary diagnostic logging.
- Standalone implementation.

## Requirements

Tested environment:

- Car Mechanic Simulator 2021 — v1.0.40
- MelonLoader — v0.5.7
- Unity — 2020.3.49f1
- Windows

## Installation

1. Install MelonLoader for Car Mechanic Simulator 2021.
2. Download `SimpleFastGarage.dll` from the Releases section.
3. Open the game installation directory.
4. Place the DLL inside the `Mods` folder.
5. Launch the game.

All features are enabled automatically.

## Uninstallation

Close the game and remove `SimpleFastGarage.dll` from the `Mods` folder.

## Building from Source

The project uses C# 7.3, .NET Framework 4.7.2, Harmony and MelonLoader.

The required game and MelonLoader assemblies must be available locally in the `libs` directory.

Build using PowerShell:

`.\scripts\build.ps1 -Target Rebuild -Configuration Release`

The compiled assembly will be available at:

`bin\Release\SimpleFastGarage.dll`

To install the compiled mod locally:

`.\scripts\install.ps1`

## Compatibility

Avoid using other mods that modify the same car lift or cleaning animations, as overlapping patches may cause unexpected behavior.

Compatibility with other game and MelonLoader versions has not been verified.

## Disclaimer

This is an unofficial community mod and is not affiliated with Red Dot Games or PlayWay.

## Version

**1.0.0 — Initial stable release**