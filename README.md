# Universe Station Shop Quantity Input

An unofficial add-on for [Universe: Interplanetary Exploration](https://steamcommunity.com/sharedfiles/filedetails/?id=3858351775) that lets you enter an exact quantity when trading at station shops.

![Station shop quantity input preview](About/Preview.png)

## Features

- Click the selected item's quantity in a station shop to open the quantity editor.
- Enter a whole number and press **Enter** or **Apply**.
- Values above the current stock or inventory are capped at the available maximum.
- The editor rechecks availability before applying the quantity.

## Requirements

- RimWorld **1.7**
- [Universe: Interplanetary Exploration](https://steamcommunity.com/sharedfiles/filedetails/?id=3858351775), version 1.12.2 or compatible
- [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077)

Enable the add-on after Universe and Harmony in the mod list.

## Installation

Copy or extract this folder into RimWorld's `Mods` directory, then enable **Universe Station Shop Quantity Input** in the game's Mods menu. The compiled mod assembly is included in `1.7/Assemblies`.

The add-on can be installed manually with either the GOG or Steam version of RimWorld. Steam Workshop publishing is separate from the game's installation source.

## Building from source

The project targets .NET 10, matching RimWorld 1.7. Install the .NET 10 SDK and build with the game and dependency paths:

```powershell
dotnet build Source\UniverseStationShopQuantity.csproj `
  -p:GameDir="C:\Path\To\RimWorld" `
  -p:UniverseModDir="C:\Path\To\RimWorld\Mods\3858351775" `
  -p:HarmonyModDir="C:\Path\To\RimWorld\Mods\2009463077"
```

The project does not redistribute RimWorld, Universe, or Harmony assemblies.

## Compatibility

This add-on patches a private method and reads private fields in Universe's station shop UI. A Universe update may change those internals and require an add-on update. If the patch cannot find the expected members, it reports an error in the RimWorld log.

## Credits

See [CREDITS.md](CREDITS.md) for attribution and dependency details.

## License

The original code, documentation, and artwork in this add-on are licensed under the [MIT License](LICENSE). You may use, modify, and redistribute them, including commercially, provided you retain the copyright and license notice. RimWorld, Universe, Harmony, and their assets are separate works and are not covered by this license.
