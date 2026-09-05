# Pathfinder

This Slay the Spire 2 mod generates a preview of encounters available for each path on the map. It's helpful for deciding which path you prefer to go up on the spire without having to scroll the path to count up encounter types.

## Path Guide

Hover over a normal map node to see the maximum number of unknown, merchant, treasure, rest, enemy, and elite encounters available along routes starting at that node. Counts include the hovered node's own encounter.

Click entries in the in-game map legend to select which encounter types the guide shows. A dot marks each selected entry; click it again to deselect it. Multiple types can be selected. With nothing selected, the guide shows all encounter types with nonzero counts. If none of the selected types occur at or ahead of the hovered node, the guide is hidden. Selections remain while closing and reopening the same map screen and reset when that screen is destroyed. The legend’s existing hover highlights still work.

Each encounter type is maximized independently. For example, the displayed elite maximum and rest maximum may come from different routes after a branch.

Counts appear in gold with a dark outline when they tie for the highest count of that encounter type among all nodes in the same map row. For example, elite counts of 1, 2, 2 highlight both 2s. Comparisons include all branches in that row, regardless of whether they are still reachable from the player's current position. A sole node or a row where every count ties also highlights its nonzero maximums.

The preview uses the game's own room symbols, parchment legend background, and font. Rows with a zero count are hidden; the remaining rows follow the legend order: unknown, merchant, treasure, rest, enemy, elite. Symbols render at 35 UI units with right-aligned counts on a 128 UI-unit-wide parchment whose height adjusts to the number of visible rows (240 UI units for all six). If every count is zero, no preview is shown.

The guide sits 96 map-local UI units to the right of the node, so cursor clearance scales with the game's UI rather than monitor pixels. It switches to the left near the right edge and stays within the viewport while scrolling or resizing.

The preview uses the game's existing node focus behavior, so it works with mouse and controller navigation. It ignores mouse input, allowing map clicks to pass through.

## Map Terminology

- **Node** (game code: `MapPoint`): a location on the map with an encounter type.
- **Row** (`coord.row`): a horizontal level of nodes. Use "same row" when comparing choices; "depth" and "elevation" are unnecessary here.
- **Column** (`coord.col`): a node's horizontal position. Query map dimensions rather than assuming a fixed maximum width.
- **Path** or **route**: a sequence of connected nodes traveled upward toward the boss. **Path length** is the number of connections traversed; say "encounters remaining" when counting encounters instead.
- **Ahead / above**: toward the boss. In code, `Children` are the next connected nodes, and **descendants** are nodes reachable by continuing forward.
- **Behind / below**: toward the start. In code, `parents` are the preceding connected nodes, and **ancestors** are nodes connected farther back.
- **Row maximum**: the highest remaining count for one encounter type among nodes in the same row, including ties.

The game API also uses `GetRowCount()`, `GetColumnCount()`, `GetPointsInRow()`, `IsInTheSameRow()`, `GetFirstCommonDescendant()`, and `GetCommonAncestor()`. Parent/child describes travel direction even though the map is drawn growing upward. Prefer "ahead" and "behind" in player-facing text to avoid ambiguity about upstream/downstream.

## Development Setup

Requirements:

- Slay the Spire 2 installed through Steam
- [.NET SDK 9](https://dotnet.microsoft.com/download/dotnet/9.0)

Build and install the mod into the standard local Steam installation:

```sh
./install.sh
```

The script requires the .NET 9 SDK. It locates the standard Steam installation, compiles `Pathfinder.dll`, and copies it with `Pathfinder.json` to the game's local `mods/Pathfinder` directory. Restart the game after installing.

If Steam or the game uses a nonstandard location, pass an MSBuild property to the script. For example:

```sh
./install.sh -p:Sts2Path="/path/to/Slay the Spire 2"
```

You can similarly override `Sts2DataDir` or `ModsPath`.

If upgrading from Compass, remove the old `mods/Compass` directory before launching the game with Pathfinder installed, so both copies do not load.

Pathfinder is a code-only informational mod. It does not require Harmony, BaseLib, or a Godot `.pck`. It discovers map points through Godot's scene tree and uses their public focus signals.

## Planned Features

- [x] Show encounter counts when hovering over a map node
- [ ] Toggle whether the count of encounter types is always rendered beside each node in the map, or if they are only shown when hovering over a map node
- [x] Toggle which encounter types are displayed in the summary through the map legend
- [ ] Re-order the encounter types
- [x] Highlight the highest encounter counts in each map row, including ties
- [x] Toggle encounter types from the map view, rather than a mod settings menu
