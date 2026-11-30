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
| Combat | Health, FocusMeter (slow-mo), MartialCombat (strings, throw, perfect-block counter), AgentAI (Thug..Agent ranks, CharacterController, no NavMesh), Gunplay (guns, slow-mo dive) |
| Abilities | AbilityDefinition, AbilityLoadout (4 slots, swap at hardlines) |
| Missions | MissionDefinition, MissionSystem, MissionMarker |
| World | Hardline (spawn, fast travel, loadout, save point), NightSky (always night), BuildingDoor (scene or same-scene `target` doors) + InteriorSpawn, FacadeTiling |
| Npc | PossessedNpc (wanders, green code eyes, turns hostile; more likely at high alert) |
| Progression | OperativeProgress (XP/levels/money/inventory save), SystemAlert (calm/watched/hunted/lockdown), EnemySpawner, OperativeLife (alert from fights/shots, respawn at hardline) |
| UI | CharacterCreator (text-only narration), OperativeHud, UiState, ProximityMenu, ConnectScreen, ChatUi, InventoryMenu, VendorMenu, AbilityTrainer, HardlineTravelMenu, MissionContact, SocialPrompts |
| Data | GameData (client copy of Server/*.json in StreamingAssets/Data, regenerate when server data changes) |
| Animation | AnimEvents, ProceduralHumanoid, ProceduralAnimator (fallback), HumanoidLibrary, HumanoidVisuals (skinned Mixamo body or fallback), MixamoAnimator |
| Net | NetClient (TCP JSON lines, protocol v2, heartbeat), RemotePlayerManager, NetGameBridge (kills, missions, hardlines, teleports, PvP, world events) |
| Shared | Protocol |
| Server | Program, GameServer (+ .Economy .Progress .Social .Admin partials), Session, Party, CharacterStore, Catalogs, MissionCatalog, Json, Log; data: items/abilities/hardlines/missions/server.json |

## Art pipeline
- Editor helpers: `RealAssets` (ambientCG textures, Poly Haven HDRI), `MixamoRig` (avatar, clips, controller, Human prefab), `LanternDistrict` (East-Asian quarter + in-scene interiors).
- Third-party art in `Assets/ThirdParty/` is plain git (no LFS: uploads are blocked from the build agent). Mixamo FBX are re-exported by `tools/mixamo_strip.py` (Blender bpy) to drop embedded textures.

## Status
Compiles and builds. Windows .exe is produced by GitHub Actions (`.github/workflows/build-windows.yml`, game-ci, Unity 6000.3.27f2).
The build method in `Assets/_Project/Editor/CiBuild.cs` generates the prototype scene from code. The user does not run Unity locally.
On build failure, the `report` job pushes the Unity log to the `ci-logs` branch (`errors.txt`, `build.log`): read it with
`git fetch origin +ci-logs:refs/remotes/origin/ci-logs && git show origin/ci-logs:errors.txt`.
CI also builds the server (`server` job, .NET 8).
Never change scripting defines or input handling inside the build method (causes "script class layout is incompatible").
