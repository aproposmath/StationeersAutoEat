# Stationeers Auto Eat Mod

Automatically eats and drinks from the backpack you are wearing when nutrition or hydration runs low.

- Uses the normal backpack slots. No new items, slots or save data, the mod can be removed from an existing save at any time.
- Raw food, plants and pills are never consumed.
- Respects the difficulty setting for eating/drinking with a closed helmet (can be disabled, see below).
- Client only, no server installation required in multiplayer. It sends the same request as eating by hand, including the usual eating time.

## Configuration

Use the StationeersLaunchPad config tool or edit `BepInEx/config/stationeers-auto-eat-mod.cfg`.

- `EatBelow`: eat when nutrition drops below this percentage (default 50, 0 = never). The game warns below 30%.
- `DrinkBelow`: drink when hydration drops below this percentage (default 50, 0 = never). The game warns below 40%.
- `IgnoreClosedHelmet`: allow eating and drinking with a closed helmet like in easy difficulty, also by hand (default false). Only works in single player or as host, other servers do their own check.

## Build

Run `dotnet build`. The version number is generated from git tags, so at least one commit with a tag like `v0.1.0` is needed.

## Installation

This mod requires [Stationeers Launchpad](https://github.com/StationeersLaunchPad/StationeersLaunchPad) and [BepInEx](https://github.com/BepInEx/BepInEx).
Extract the release into the `mods` folder in `Documents/My Games/Stationeers`.
