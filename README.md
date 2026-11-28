# randomchatrepo

R.E.P.O. mods.

## OutOfPocket

Every so often your robot gets "possessed" (like with the love potion) and types and says a random, out-of-pocket line out loud for everyone to hear. The lines come from a model running on your own computer in LM Studio. You can change wildness, interval and more in-game with REPOConfig.

### Install with Gale
1. Download `OutOfPocket-1.0.0.zip` from the [latest release](https://github.com/chiharul/randomchatrepo/releases/latest).
2. In Gale, select your R.E.P.O. profile, then **Import → Local mod** and pick the zip.
3. In LM Studio, load a model and start the local server (`http://127.0.0.1:1234`).

See [the mod's README](game-mod/OutOfPocket/package/README.md) for every setting.

### Build from source
Needs the .NET SDK, R.E.P.O. installed through Steam and a Gale profile with BepInEx. Paths are set in `game-mod/OutOfPocket/OutOfPocket.csproj`.

```
dotnet build game-mod/OutOfPocket -c Release
```
