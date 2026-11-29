# Project notes for Claude

Dark City Online: online action RPG inside a simulated city (original universe). Unity 6 LTS client (URP, Windows x64)
plus a standalone .NET 8 server in `Server/`. Read `docs/DESIGN.md` for the design.

**`docs/REQUIREMENTS.md` (D1-D10) is binding for every change.** Rule constants: `Core/WorldRules.cs`.

## Rules
- All code, comments, identifiers and in-repo text in English. No personal data anywhere in the repo.
- Original names only: no names, characters, logos or terms owned by existing film or game franchises.
- Client code in `Assets/_Project/`, store assets in `Assets/ThirdParty/` (never edited in place).
- Namespace root `DarkCity.*`; folder = namespace segment. One MonoBehaviour / ScriptableObject per file, file name = class name.
- `Assets/_Project/Scripts/Shared/Protocol.cs` is compiled by BOTH Unity and the server. Keep it plain C#
  (no UnityEngine, no System.Text.Json), public fields only, so JsonUtility and System.Text.Json agree.
- Server is authoritative for rewards, factions, levels, movement limits. Never trust client-reported rewards.
- The user is not a Unity expert: explain editor steps click by click.

## Scripts overview
| Area | Scripts |
|------|---------|
| Core | InputReader, WorldRules |
| Player | OperativeController (run, double jump, wall run, wall jump, dodge), OrbitCamera |
| Combat | Health, FocusMeter (slow-mo), MartialCombat (strings, throw, perfect-block counter), AgentAI (Thug..Agent ranks), Gunplay (guns, slow-mo dive) |
| Abilities | AbilityDefinition, AbilityLoadout (4 slots, swap at hardlines) |
| Missions | MissionDefinition, MissionSystem, MissionMarker |
| World | Hardline (spawn, fast travel, loadout, save point), NightSky (always night), BuildingDoor + InteriorSpawn (enterable buildings) |
| Npc | PossessedNpc (green code eyes, turns hostile) |
| UI | CharacterCreator (text-only narration, no voice-over) |
| Net | NetClient (TCP JSON lines), RemotePlayerManager |
| Shared | Protocol |
| Server | Program, GameServer, Session, CharacterStore, MissionCatalog, Json, Log |

## Status
Written without compiling (no compiler was available). First build may need small fixes.
