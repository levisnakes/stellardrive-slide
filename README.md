# Slide for StellarDrive

![An astronaut sliding down a hill](media/thumbnail.png)

Sprint, then crouch, to slide. Needs MelonLoader. It adds no blocks or items, so you can remove it at any time.

> **Early version.** The movement is tested outside the game, but it has not been played yet.

- A slide starts with a small push and lasts about 1.5 seconds on flat ground.
- Hills of about 15 degrees or more speed you up, to 16 m/s at most. Gentler slopes make the slide longer. Uphill stops you.
- Steer a little with the movement keys. Let go of crouch to run again.
- Jump out of a slide to keep your speed. Land holding crouch to slide again.
- Sliding into something does not hurt. Jumping into it at high speed still can.

## Multiplayer
The host and each player who wants to slide need the mod. Without it on the host, sliding turns off. Players without the mod move as normal.

## Settings
In `UserData/MelonPreferences.cfg`, under `[Slide]`. In multiplayer the host's settings are used.

## Build
    dotnet build Slide.csproj -c Release -p:OutputPath=out/
    dotnet run --project tests -- <full path to Slide.dll>

## License
MIT. See [LICENSE](LICENSE).
