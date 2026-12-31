# Slide for StellarDrive

![An astronaut sliding down a hill](media/thumbnail.png)

Sprint, then crouch, to slide. Needs MelonLoader. It adds no blocks or items, so you can remove it at any time.

> **Early version.** The movement is tested outside the game and has only been played a little.

- A slide starts with a small push and lasts about 2.5 seconds on flat ground.
- Hills speed you up, to 20 m/s at most, and steeper is faster. Very gentle slopes just make the slide longer. Uphill stops you.
- Steer a little with the movement keys. Let go of crouch to run again.
- Jump out of a slide to keep your speed. Land holding crouch to slide again.
- Sliding into something does not hurt. Jumping into it at high speed still can.

## Multiplayer
The host and each player who wants to slide need the same version of the mod. Without it on the host, sliding turns off. Players without the mod move as normal.

## Settings
In `UserData/MelonPreferences.cfg`, under `[Slide]`. In multiplayer the host's settings are used.

## Build
    dotnet build Slide.csproj -c Release -p:OutputPath=out/
    dotnet run --project tests -- <full path to Slide.dll>

## License
MIT. See [LICENSE](LICENSE).
