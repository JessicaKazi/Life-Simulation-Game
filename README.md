# Life.exe

A top-down pixel-art life simulation built with **C# and MonoGame DesktopGL**.

## Run locally

The project targets .NET 9. On Fedora, install the .NET 9 SDK and the Noto Sans font package first:

```bash
sudo dnf install google-noto-sans-fonts fontconfig
```

From the repository root:

```bash
bash LifeGame/prepare-content-font.sh
dotnet restore LifeGame/LifeGame.csproj
dotnet run --project LifeGame/LifeGame.csproj
```

The font preparation script copies the installed Noto Sans font beside the SpriteFont source. The generated copy is ignored by Git.

## Current playable neighbourhood

The `feature/playable-neighbourhood` branch adds the first explorable Willow Creek scene:

- WASD or arrow keys to walk in eight directions
- Hold Shift to run
- Camera follows the player and stays inside the world
- Buildings and trees block movement
- Press E near a location to use its activity
- Needs, money, skills, career and housing remain connected to the existing game systems
- J opens the job board; H opens the home board; Q leaves a job
- F5 saves; Escape returns to the main menu
- Eight residents wander around the neighbourhood; press E near one to talk and build a saved relationship score
- Player world position and NPC relationship scores are included in save files

## Development roadmap

1. **Playable foundation** — neighbourhood movement, camera, collision, location activities and reliable builds
2. **People and relationships** — richer NPC schedules, 8-direction sprite animations, dialogue choices, friendship and romance
3. **Homes and interiors** — enterable buildings, room transitions, furniture placement and decorating
4. **Life systems** — needs-driven routines, meals, sleep, hygiene, hobbies and skill progression
5. **Economy and progression** — jobs, shifts, pay, shopping, inventory and bills
6. **Long-term life** — pets, family, children, education, vehicles and gardening
7. **Polish** — original pixel-art assets, animation, sound, music, accessibility and balancing

The roadmap is intentionally staged. Each milestone should be playable and buildable before the next systems are layered on.
