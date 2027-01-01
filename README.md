# Vegeta, Prince of All Saiyans!

The proud Prince of all Saiyans joins the Spire. A full new character for **Slay the Spire 2**, with nearly 150 cards of his own, relics, events, transformations and a Cell Games boss fight.

**[Download the latest version](../../releases/latest)** · **[Steam Workshop page](https://steamcommunity.com/sharedfiles/filedetails/?id=3841593658)**

![Vegeta's character screen with the Gravity Training Room](images/character_select_gravity_room.jpg)

## How he plays

- **Ki** is Vegeta's fuel. Gain it by playing Strikes, taking hits and charging up, then spend it to keep his forms going.
- **Ego** fills from Ego cards and from taking damage. At 100 Ego, Ultra Ego is added to your hand.
- **Transformations:** Super Saiyan 1, 2 and 3, Super Vegeta, Majin Vegeta, Super Saiyan God, Super Saiyan Blue, Blue Evolved, Super Saiyan 4, Great Ape, Ultra Ego and Ultra Ego Destroyer. Every form has its own look, strengths and costs.
- **Fusions:** Gogeta by the Fusion Dance and Vegito by the Potara Earrings, each with their own deck. Each fusion lasts 4 turns.
- **The Gravity Training Room:** pick a gravity level from Normal up to 1000x. Higher gravity means tougher enemies, a heavier Vegeta and better rewards.
- **The scouter:** a bar that shows how close your next form is and what your current form costs each turn. It can scan your enemies' power levels too.
- **The Cell Games:** a boss fight against Cell in three phases.
- **Two elites** of his own in Act 1.

It works in co-op and with a controller. The text is in English, Spanish (Spain and Latin America), Japanese, Russian and Simplified Chinese. The voices are in English and Japanese.

| | |
|---|---|
| ![A fight under gravity](images/fight_gravity_numbers.jpg) | ![Ultra Ego](images/ultra_ego.png) |
| ![Train and Meditate at a rest site](images/rest_site_train_meditate.jpg) | |

## Requirements

- Slay the Spire 2 v0.111.1 or newer (0.82.7 was tested on v0.111.1 and on the v0.115.0 public beta)
- [BaseLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3737335127) v3.4.9 or newer

## Install

**The easy way:** subscribe on the [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3841593658). Steam keeps it up to date.

**By hand:**

1. Install BaseLib.
2. Download `Vegeta-0.82.7.zip` from [Releases](../../releases/latest). The "Source code" files there are only the code; they do not work as a mod.
3. Open your Slay the Spire 2 folder (in Steam: right-click the game, Manage, Browse local files) and make a folder named `mods` if there isn't one.
4. Unpack the zip into `mods`, so that you have `mods\Vegeta\Vegeta.dll`.

Use either the Workshop or the zip, not both. In co-op, every player needs the same version.

## Building from source

This repository holds the mod's C# code. The art, sounds, scenes and text are in `Vegeta.pck`, which is in the release download and not in this repository.

You need Windows, Slay the Spire 2 v0.115.0, BaseLib, and Visual Studio or its Build Tools (2022 or newer). Then, in PowerShell:

```powershell
.\tools\build.ps1 -Game "C:\Program Files (x86)\Steam\steamapps\common\Slay the Spire 2"
```

This writes `build\Vegeta.dll`. To try it, put it in place of the `Vegeta.dll` from the release download. The options are explained at the top of the script.

- `src`: the code, one file per class
- `project`: the version number
- `tools`: the build script

## Notes

This mod uses AI code and generative AI art for the models, as I am not an artist.

NZL's [Kakarot mod](https://steamcommunity.com/sharedfiles/filedetails/?id=3749037087) was a huge inspiration for this one. The two run side by side, so you can play with your best buddy as Geetz and Kakarot.

## License

The code is under the [MIT License](LICENSE). Dragon Ball, Vegeta and all related names and characters belong to their respective owners and are not covered by it. This is a free fan project, not connected to them or to the makers of Slay the Spire 2.
