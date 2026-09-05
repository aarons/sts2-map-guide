# Compass

This Slay the Spire 2 mod generates a preview of encounters available for each path on the map. It's helpful for deciding which path you prefer to go up on the spire without having to scroll the path to count up encounter types.

## Path Guide

Hover over a normal map node to see the maximum number of unknown, merchant, treasure, rest, enemy, and elite encounters available from that node. The hovered node is included in its count.

Each encounter type is maximized independently. For example, the displayed elite maximum and rest maximum may come from different routes after a branch.

The preview uses the game's own room symbols, parchment legend background, and font. Its six rows follow the legend order: unknown, merchant, treasure, rest, enemy, elite. Symbols render at 35 UI units on a 128 × 240 UI-unit parchment, with right-aligned counts.

The guide sits 96 map-local UI units to the right of the node, so cursor clearance scales with the game's UI rather than monitor pixels. It switches to the left near the right edge and stays within the viewport while scrolling or resizing.

The preview uses the game's existing node focus behavior, so it works with mouse and controller navigation. It ignores mouse input, allowing map clicks to pass through.

## Development Setup

Requirements:

- Slay the Spire 2 installed through Steam
- [.NET SDK 9](https://dotnet.microsoft.com/download/dotnet/9.0)

Build and install the mod into the standard local Steam installation:

```sh
./install.sh
```

The script requires the .NET 9 SDK. It locates the standard Steam installation, compiles `Compass.dll`, and copies it with `Compass.json` to the game's local `mods/Compass` directory. Restart the game after installing.

If Steam or the game uses a nonstandard location, pass an MSBuild property to the script. For example:

```sh
./install.sh -p:Sts2Path="/path/to/Slay the Spire 2"
```

You can similarly override `Sts2DataDir` or `ModsPath`.

Compass is a code-only informational mod. It does not require Harmony, BaseLib, or a Godot `.pck`. It discovers map points through Godot's scene tree and uses their public focus signals.

## Planned Features

- [x] Show encounter counts when hovering over a map node
- [ ] Toggle whether the count of encounter types is always rendered beside each node in the map, or if they are only shown when hovering over a map node
- [ ] Toggle which encounter types are displayed in the summary (sometimes players just care about elite encounters for example)
- [ ] Re-order the encounter types
- [ ] Highlight the highest count available on the map; for example, if there are three available paths, and elite encounters are 2, 3, 3 respectively, the two options with '3' would have their elite legends shown in bold (or similar)
- [ ] Ability to toggle and re-order the legends from the map view, rather than mod settings menu
