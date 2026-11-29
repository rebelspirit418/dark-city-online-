# Dark City Online - Server

Standalone .NET 8 console server. Does not need Unity.

## Run (Windows)
1. Install the .NET 8 SDK.
2. In this folder: `dotnet run -c Release`
3. Optional arguments: `dotnet run -c Release -- 27850 D:\DarkCityData` (port, data folder).

Publish a single .exe: `dotnet publish -c Release -r win-x64 --self-contained -p:PublishSingleFile=true`

## What it does
- Login by handle; first login issues a secret token stored by the client (no passwords, no emails).
- Character creation (faction, body preset, coat color), saved as JSON per account in `data/`.
- Position sync at 10 Hz with area-of-interest filtering and a speed check against teleport hacks.
- Area and faction chat with rate limiting.
- Missions: server validates faction/level and grants rewards from `missions.json`.
- PvP hits between different factions with range and damage limits.
- Autosave every minute and on shutdown (Ctrl+C).

## Protocol
JSON lines over TCP. Message classes live in `Assets/_Project/Scripts/Shared/Protocol.cs`,
shared with the Unity client. Order: `hello` -> `login` -> (`create_character`) -> `move`/`chat`/...
