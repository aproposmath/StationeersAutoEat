# Stationeers Auto Eat Mod

Automatically eats and drinks from the backpack you are wearing when nutrition or hydration runs low.

- Uses the normal backpack slots. No new items, slots or save data, the mod can be removed from an existing save at any time.
- Raw food, plants and pills are never consumed.
- Works with a closed helmet in single player, as host and on servers which also have the mod installed. Other servers apply their own difficulty setting.
- No server installation required in multiplayer (except for eating/drinking with a closed helmet, see above). It sends the same request as eating by hand, including the usual eating time.

## Configuration

Use the StationeersLaunchPad config tool or edit `BepInEx/config/stationeers-auto-eat-mod.cfg`.

- `EatBelow`: eat when nutrition drops below this percentage (default 50, 0 = never). The game warns below 30%.
- `DrinkBelow`: drink when hydration drops below this percentage (default 50, 0 = never). The game warns below 40%.

## Build

Run `dotnet build`. The version number is generated from git tags, so at least one commit with a tag like `v0.1.0` is needed.

## Installation

This mod requires [Stationeers Launchpad](https://github.com/StationeersLaunchPad/StationeersLaunchPad) and [BepInEx](https://github.com/BepInEx/BepInEx).
Extract the release into the `mods` folder in `Documents/My Games/Stationeers`.
