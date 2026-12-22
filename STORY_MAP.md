# Story → Location → Asset ledger

> Layout (rebuilt to the scene arrangement plan): south gate (0,-92) → haveli on the west at (-54,-8), facade east, steps at x≈-34 → well square (6,0) → temple north (8,80) → baori / underground entrance outside the NE wall (90,38), stair top (90,14). Chase: temple east side (20,83) → lane → baori stairs (~96 m).

Canon: `Docs/STORY_CANON.md` (final, 2026-12-17). Old ledger archived in `Docs/_Archive/STORY_MAP_LastSilence.md`.
Local coords = metres from map centre (430,0,355), +z north. Status: DONE / PARTIAL / TODO / CONFLICT (built for the old story, must change).

## Prologue - The Arrival (Outer)

| Beat | Where / system | Status |
|---|---|---|
| Drive; Kabir's last voice message plays on the phone | `Cutscene_Drive` + `IntroDrive.cs` (phone only buzzes now); message is the `Recording_KabirPhone` pickup (`Kabir_Voice_A`) after the drive | CONFLICT (canon: plays during the drive; clip wording must match canon) |
| Aarav's thoughts during the drive, engine dies | `GameManager.introLines` (scene value) | DONE (canon text) |
| Exit vehicle, quiet village | spawn (0,-152), jeep (-4,-150) | DONE |
| Camera from jeep, photograph entrance | `PrologueBeat`, `PhotoTarget` at the maze mouth (0,-144.6) | Not in canon (open decision) |
| The Farewell Lamps: walled maze x -14..14, z -144..-124; three lamps in the order of the inscription (water (-12.9,-138) → bread (3.1,-125.7) → threshold (13,-139)) open the iron gate (0,-124) | `PrologueMazeBuilder` (Tools/Kuldhara/Build Prologue Maze), `PZ_FarewellLamps` (SequencePuzzle `PROLOGUE_FAREWELL_LAMPS`), `Maze_Gate`, `T_PROLOGUE_MAZE_*` | DONE (play-tested; not in canon document, added on request 2026-12-22) |
| Neck + S-bend, gate (0,-94) | Prologue_Set, `T_PROLOGUE_VILLAGE_GATE_ENTERED` | DONE |
| Window silhouette (-8,-85) | `SilentOne_Window`, `T_PROLOGUE_FIRST_SILHOUETTE` | DONE (canon: distant hint) |
| Voice behind stone gate "Bhai... tu aa gaya?" (16,-105) | `T_PROLOGUE_KABIR_VOICE_HEARD`, `Kabir_TuAaGaya` | DONE (curse mimicry: supports the final twist) |
| Kabir's clue pointing to the haveli | `Pickup_KabirNotebook`, moved to the stone-gate yard (23,-105.5) | DONE |
| Silhouette at street end → cut to black | `T_PROLOGUE_SILHOUETTE_STREET` → `EndPrologue` | DONE |
| Title cards "PROLOGUE - THE ARRIVAL" / "CHAPTER 1 - THE HOUSE OF MEMORIES"; objective "Find the haveli" | `EndPrologueRoutine` | DONE |

## Chapter 1 - The House of Memories (Outer, haveli)

| Beat | Where / system | Status |
|---|---|---|
| Haveli interior | `_Sets/Haveli_Interior` pocket set, world (430,-40,465), entered by `HaveliDoor_Enter` (ZonePortal on the facade door, world (430,4.22,456.86)); exit `HaveliDoor_Exit` | DONE (play-tested both ways) |
| 3 photos (Naming → Bell → Anklet), 2 diaries, chronology puzzle → shrine lid → silver anklet + father's note | `Pickup_Photo1-3`, `Pickup_Diary1/2`, `PZ_PhotoWall` (SequencePuzzle `CH1_PHOTOWALL`), `T_CH1_PHOTOS_SOLVED` | DONE (play-tested; anklet mesh is a placeholder) |
| Encounters: rooftop silhouette (E/W street, one id), haveli jharokha figure, corridor figure after Diary 2, chowk figure after anklet | `SO_C1_Rooftop_E/W`, `SO_C1_HaveliWindow`, `SO_C1_Corridor`, `SO_C1_Chowk` (ScareFigure appearOffscreen/vanishWhenUnseen) | DONE |
| Clue to the temple, leave haveli | `T_CH1_ANKLET_TAKEN` objective; also reveals the 4 tablets | DONE |

## Chapter 2 - The Forgotten Temple (Outer)

| Beat | Where / system | Status |
|---|---|---|
| Frieze hint for the order; four tablets (-6,-17) (-12,-2) (12,-2) (0,12) → porch slab (0,2.9,-6.6) → bell → sanctum panel → temple seal | `T_CH2_FRIEZE`, `Tablet_*`, `PZ_TabletSlab` (`CH2_TABLETS`), `T_CH2_BELL`, `Pickup_TempleSeal` | DONE (play-tested; tablet carvings, bell and seal meshes are placeholders) |
| Entrance figure (flashlight vanish), footsteps behind, close encounter | `SO_C2_Entrance`, `T_CH2_FOOTSTEPS_BEHIND`, `T_CH2_CLOSE_ENCOUNTER` | DONE |
| First chase → Baori stairs | `SilentOne_Chaser` (GhostChaser + authored `ChaseRoute` R0-R9), `Baori_StairBridge` slab, `T_CH2_CHASE_END` at the landing; caught → Retry restarts the chase | DONE (in-game movement test passed: escape with stamina, catch, retry) |

## Chapter 3 - The Underground Curse (Underground)

Built by `Tools/Kuldhara/Build Ch3 + Finale` (`StoryBuilderCh3.cs`, rerunnable). Pocket set `_Sets/Underground` at (600,-40,465); entered by `Underground_Mouth` (ZonePortal, Use) at the baori bottom under the north wall, locked until `CH2_CHASE_END`. Regression: `Tools/Kuldhara/Run Ch3-Ending Walkthrough` in Play mode.

| Beat | Where / system | Status |
|---|---|---|
| Title card, Kabir's bag + camera, recording (canon text) | `T_CH3_START`, `T_CH3_BAG` (enables CameraViewfinder), `T_CH3_RECORDING` | DONE (play-tested; no voice clip, transcript only; bag/camera are box placeholders) |
| Far-tunnel figure, beam-edge figure | `SO_C3_Far` / `T_CH3_FAR_SIGHTING`, `SO_C3_Edge` / `T_CH3_BEAM_EDGE` | DONE |
| Voice lure (Kabir's recorded words) west; lamp + scratched anklet clue east | `Lure_KabirVoice` (Kabir_TuAaGaya, 3D), `T_CH3_VOICE_LURE`, dead end `T_CH3_WRONG_WAY` + `SO_C3_Lure` | DONE |
| Controlled pursuit + hiding | `T_CH3_STALK` -> `SilentOne_Chaser.UseRoute(ChaseRoute_Ch3)` + `StartChase`; 2 `Hide_Niche`; `T_CH3_CHASE_END` stops him | DONE (play-tested: caught -> retry, hide with torch off breaks the chase) |
| Broken seal: anklet -> seal -> camera reveals marks -> stones cradle/bell/anklet -> passage | `Use_PlaceAnklet`, `Use_PlaceSeal`, `Seal_HiddenSymbol` (PastReveal + PhotoTarget), `PZ_SealStones` (`CH3_SEAL`), `T_CH3_SEAL_OPEN` | DONE (play-tested incl. wrong order) |

## Finale + Ending

| Beat | Where / system | Status |
|---|---|---|
| Title, daughter's truth, Silent One hesitates: "Bhai... ghar chalein?" | `T_FINALE_START` -> `T_FINALE_TRUTH(_2)` -> `T_FINALE_HESITATE(_2)`; `Daughter_Spirit`, `SO_Finale` | DONE (spirit is a glowing capsule placeholder; no voice clips) |
| Ritual: anklet on altar, seal, her memory in the Ch2 tablet order | `Use_AltarAnklet`, `Use_AltarSeal`, `PZ_FinalMemory` (`FINALE_RITUAL`) | DONE (play-tested incl. wrong order) |
| Release, Kabir returns, dialogue, spirit leaves | `T_FINALE_RELEASE` -> `T_ENDING_KABIR` -> `T_ENDING_AARAV` -> `T_ENDING_SPIRIT_GOES` | DONE (no human Kabir model: transformation told in text) |
| Dawn exit, twist, cut to black, sound, win screen | `Exit_Stair` (ZonePortal to `Arrive_Dawn` at the baori) + `GameManager.EndGame` | DONE (play-tested) |

## Rules
- Silent One = Kabir. No other monster, no other curse origin.
- Mimicry only of Kabir's words or curse voices. "Bhai... ghar chalein?" reserved for the finale.
- Scripted encounters only (`StoryTrigger`-driven). Ch1: no chase. Ch2: one chase.
- World lock: the prologue collapse at (0,-119) seals the way back to the jeep; the ending exit must use another route or a scripted dawn walk.

## Removed old-story content (2026-12-17)
Scene: `_Disabled_OldStory` (sealed room, ceiling drop, escape), Ch1 Kabir camera video + trigger, house key, footprints evidence, `ChaserGhost` (old monster). Assets (Recycle Bin): `_Legacy/`, Chudail, Villager, Ghost1 models, `Kabir_Rec2/3`, laugh/scream SFX. `chud_*` SFX renamed `silent_*`. Code: `Chapter1Beat`/`EndChapter1`.
Neutral props kept in `Village_Optional` (House_A/B, meal, photo frame, almirah, battery, barred door now unlocked).
