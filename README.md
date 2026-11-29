# DARK CITY ONLINE

Online-focused action RPG set inside a simulated city.
Operatives "jack in", choose a faction, take missions and fight using martial arts and code abilities.
Engine: Unity 6 LTS (URP). Target platform: Windows (x64 .exe).

## Status
Pre-production. Repository scaffold only.

## Scope plan
Online games are large. The project grows in stages:
1. Single-player prototype: city hub, missions, combat, abilities.
2. Co-op for 2-4 players (host-based networking).
3. Dedicated server, persistent characters, factions.

## Repository layout
```
Assets/_Project/        all project-owned content
Assets/ThirdParty/      imported store assets
Server/                 dedicated server code (stage 3)
docs/                   design documents
```

## Setup
1. Install Unity Hub and the latest Unity 6 LTS with "Windows Build Support".
2. Install Git and Git LFS, then run `git lfs install` once.
3. Clone and open the folder in Unity Hub.

## License
All rights reserved unless stated otherwise. Third-party assets keep their own licenses.
