# Charlie Don't Surf for Sea Power

Source code of the plugin in *Charlie Don't Surf*, the Vietnam mod for Sea Power: Hueys, OH-6, PBR, the LST that supports them, and napalm.

- **Steam Workshop:** not published yet
- **Version of the plugin:** Napalm 1.0.0
- **Requires:** Keel (or Anchor Chain), and [PsyOps](https://github.com/bender2k2k/SeaPower-PsyOps) for the loudspeakers
- **Napalm:** [docs/NAPALM.md](docs/NAPALM.md)

This repository holds the source code of `Napalm.dll`, the only DLL of the mod. Aircraft, boats, bombs and missions are data files and are in the Workshop item. To play, use the Workshop: you do not need anything from here.

## Why a plugin

Data files can make a bomb and its explosion. They cannot make a fire that goes on burning, hurts what stands in it, and sets ships alight. That is all the plugin does, and only for the bombs of this mod (`nap_*`).

## Building

You need the .NET SDK 8 (see `global.json`), Sea Power with BepInEx 5, and Anchor Chain from the Workshop.

```
dotnet build src/Napalm/Napalm.csproj -c Release
```

If the game is not in the default Steam folder:

```
dotnet build src/Napalm/Napalm.csproj -c Release /p:GameDir="D:\SteamLibrary\steamapps\common\Sea Power"
```

The result is in `src/Napalm/bin/Release/netstandard2.1/`. The build is deterministic: the same source, the same game and Anchor Chain versions and the same SDK give the same file. No game, BepInEx or Anchor Chain files are included here; they are read from your own installation.

## Bench

`tests/StripBench` runs the mod's own `Strip.cs` outside the game: shape of the strip and how it dies out.

```
dotnet run --project tests/StripBench -c Release
```

## Published builds

The DLL on the Workshop is the one this source gives. Its SHA-256:

| Version | File | SHA-256 |
|---|---|---|
| 1.0.0 | `Napalm.dll` | `44065e4335aebf61fda13841a8283bb67329fbf21770ab87fbbf2c6da7ee12af` |

## License

[MIT](LICENSE). Sea Power is by Triassic Games and published by MicroProse; this is an unofficial mod.
