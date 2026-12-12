# Project notes for Claude

Dark City Online: online action RPG inside a simulated city (original universe), mood of a mid-2000s
"digital rain" MMO. Godot 4.7 client (GDScript, Windows x64) plus a standalone .NET 8 server in `Server/`.
The client is based on OpenCity (MIT code, CC0 assets, https://github.com/webgl-games/opencity); see `docs/UPSTREAM_README.md`.
The old Unity client is kept in the `old` branch only. Unity is not used any more.

**`docs/REQUIREMENTS.md` (D1-D10) is binding for every change.** `docs/DESIGN.md` describes the target game.

## Rules
- All code, comments, identifiers and in-repo text in English. No personal data anywhere in the repo.
- Original names only: no names, characters, logos or terms owned by existing film or game franchises.
- NO new primitive-drawn visible geometry for buildings, people or props; the inherited procedural city is to be replaced by real models (MIT / CC0 / CC BY only, listed in `CREDITS.md`).
- Keep `LICENSE` (OpenCity MIT notice) and every asset licence file.
- Server is authoritative for rewards, factions, levels, movement limits. Never trust client-reported rewards.
- Target fidelity: 2005-2007 era graphics, always night, rain, cold green grade, running up to 4K.

## Build
GitHub Actions (`.github/workflows/build-windows.yml`) imports the project with Godot 4.7.2 headless (fails on any
GDScript error), exports ONE file `DarkCityOnline.exe` (pck embedded) and uploads it to the `latest` release:
https://github.com/rebelspirit418/dark-city-online-/releases/latest/download/DarkCityOnline.exe
The user does not run Godot locally.

## User feedback 2026-12-13 (binding, next steps)
- Keep: night, rain, general player physics. Car physics stays as is (this is not a racing game).
- Fix: the ground is a flat plane with no relief. Needs realistic terrain (hills, slopes, embankments), real kerbs and sidewalks, realistic buildings, shop signs.
- Geography: the map is 4 small towns. Tall towers ONLY in each town centre (4 clusters on the whole map); everything else low-rise. Rivers with bridges, realistic layout.
- Other characters: varied people, not the same mannequin.
- Combat is mandatory (martial arts + guns, slow-mo), in the style of the mid-2000s simulated-city action games.
