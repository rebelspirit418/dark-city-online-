# DARK CITY ONLINE - Fixed Requirements

These requirements are permanent. Every feature, asset choice and code change must respect them.
Machine-checked values live in `Assets/_Project/Scripts/Core/WorldRules.cs`.

## D1. Open world, always night
- Open city of roughly the scale of a mid-2000s online city game: several districts, walkable end to end.
- **The sky is always night.** No day cycle. Variation comes from rain, fog, cloud cover and city light only.

## D2. Enterable buildings
- Buildings can be entered: lobbies, apartments, offices, clubs, subway, rooftops. Doors lead to interiors
  (additive interior scenes) so the city stays light to render.

## D3. Visual style
- Look and feel of a mid-2000s cinematic action game set in a simulated city: cold green-tinted grading,
  rain, sodium street lights, glossy black clothing, heavy contrast, motion blur in slow motion.
- Difference from that era: **free exploration everywhere**, not corridor levels.

## D4. Districts
- Downtown towers, old industrial zone, slums, subway, harbor, and an **East-Asian quarter** (dojo, tea houses,
  markets, rooftop gardens). Training dojo for martial arts practice.

## D5. Combat
- Cinematic martial arts with slow motion focus, wall runs, counters, throws, aerial attacks, multi-enemy fights.
- **Movement must be smoother and more fluid than mid-2000s games**: modern animation blending, root motion,
  motion matching where possible. No stiff, robotic transitions.

## D6. Character creation before entering
- Character is created before first entry into the simulation: face/body preset, clothing, coat color,
  sunglasses, faction, starting ability tree.
- **No voice-over. Narration is shown as on-screen text only** (typewriter text over dark screens).

## D7. Homage, not copying
- The city is full of nods that evoke the classic simulated-reality film genre: ringing payphones as exits,
  green code motifs, white rabbit graffiti, mirrors, red/blue choices, rooftop jumps, déjà vu glitches.
- **No names, characters, logos, quotes or terms owned by any film or game franchise.**

## D8. Shooting
- Firearms are available (pistols, SMGs, shotguns), with slow-motion dives and wall-run shooting.
- Melee remains the main path; guns are strong but limited by ammo and focus.

## D9. NPCs and traffic
- Living city: pedestrians and traffic cars.
- **Some NPCs are "possessed" by the system**: their eyes glow green with code. They can suddenly turn hostile and attack.

## D10. Platform and fidelity
- Windows .exe, up to 4K. Online via the standalone server in `Server/`.
- Original universe, names and characters only.
