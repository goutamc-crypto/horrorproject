# Story → Location → Asset ledger (NEW story only)

Local coords = metres from map centre (430,0,355), +z north. Status: DONE / PARTIAL / TODO. "Verified" = checked in the editor; nothing here has been play-tested end to end.

| Location | Story beat | Where | Exterior | Interior | Props / interactables | Triggers | Status |
|---|---|---|---|---|---|---|---|
| Arrival | Prologue: jeep, camera, Kabir recording | (0,-128) | open desert mouth | - | Jeep, Pickup_AaravCamera, Recording_KabirPhone | - | PARTIAL (no Kabir audio clips) |
| Entrance neck | Prologue: "find a way in" | z -122..-96, 5.6 m wide, S-bend | kit walls, ruins, thickets | - | debris, pots | - | DONE (geometry) |
| Gate | Prologue: photo of entrance | (0,-94) | Gate group | - | PhotoTarget | T_PROLOGUE_VILLAGE_GATE_ENTERED | PARTIAL |
| Window house | Prologue: shadow in window | (-8,-85) | House_WindowSighting | none | SilentOne_Window | T_PROLOGUE_FIRST_SILHOUETTE | PARTIAL (silhouette hard to see) |
| Stone gate lane | Prologue: "Bhai... tu aa gaya?" | (16,-105) | walled dead-end lane | - | StoneGate | T_PROLOGUE_KABIR_VOICE_HEARD | PARTIAL (no Door script, no audio) |
| Far street end | Prologue: tall silhouette, cut to black | past square | zigzag houses | - | SilentOne_Silhouette | same trigger chain | PARTIAL (no black cut / chapter end) |
| Village streets | Ch1: abandoned houses, meals, footprints | lanes around square | Buildings, House_Modular | 2 enterable houses | meal, photos, almirah, key, battery | T_CH1_KABIR_CAMERA_FOUND | PARTIAL |
| Locked room house | Ch1: door locks, ceiling drop | (36,-74) | EnterableHouse | 1 room | Door | T_CH1_LOCKED_ROOM_ENCOUNTER | PARTIAL (no Silent One AI/drop) |
| Haveli | Ch2: House of Whispers, mirror, Watchman | north, z>0 | HauntedHaveli | TODO interiors | mirror puzzle TODO | TODO | TODO |
| Temple | Ch3: 4-symbol puzzle, bell | (0,0) | AncientTemple | TODO | TODO | TODO | TODO |
| Underground | Ch4: tunnels, voice trap, chase | not built | entry via Baori/temple | TODO | TODO | TODO | TODO |
| Memory chamber + old haveli | Ch5 | not built | - | TODO | TODO | TODO | TODO |
| Final chamber, dawn | Ch6 + ending | not built | - | TODO | TODO | TODO | TODO |

Recommendation (not in story): build the underground (Ch4-6) as a separate zone far below the terrain in the same scene, reached by a teleport/stairs trigger, so no extra scene is needed.

## Narrative flow: Prologue → Chapter 1 (canon: Kuldhara_The_Last_Silence_Story (1).md, FPP)

Canon facts used: Aarav Mehta, 27, documentary filmmaker; Kabir, 23, younger brother, missing; months ago Kabir sent one recording (temple bell behind it); Aarav traced it to Kuldhara; carries camera, flashlight, recorder; jeep breaks down near the village. **Not in canon, do not invent on screen:** Aarav's home city, the route, how long the drive was. If needed later, show it only as props (a map on the jeep seat, road sign "Jaisalmer"), never as dialogue.

| # | Beat | Technique | Where / system | Status |
|---|---|---|---|---|
| 1 | Aarav's thoughts as subtitles during the drive: Kabir's recording, traced to Kuldhara, engine dies | Subtitle VO, sound | `GameManager.Intro` (`introLines`, `engineDie`) | DONE (no engine clip yet) |
| 1b | FPP opening drive (~80 s): ignition in black, drive in from the east, phone on the passenger seat only buzzes (no recording plays: story decision), mirror glance, 0.6 s glimpse, jeep dies at its Prologue pose, door + steps under black | Cutscene | `Cutscene_Drive` + `IntroDrive.cs`, hooked in `GameManager.Intro` | PARTIAL (placeholder SFX: ignition/engine/wind/phone missing) |
| 2 | Fade in on the road, 24 m out; village is only a wall line on the horizon | Composition | spawn (0,-152), jeep (-4,-150) | DONE |
| 3 | Journal "Aarav's notes": who Kabir is, why Aarav came | Journal | `introNote` | DONE |
| 4 | Camera from jeep → photo of entrance → Kabir's recording → find a way in | Interactive objectives | `PrologueBeat` chain | DONE (existing) |
| 5 | Neck + S-bend hides the gate; window shadow (view is pulled onto it for 2.2 s via `StoryTrigger.lookAt` → `PlayerController.FocusOn`, gone when control returns); voice behind stone gate; nobody there | Level design, audio, silhouette | Prologue_Set, StoryTriggers | DONE (existing) |
| 6 | Turn around: silhouette at street end → **cut to black** (canon) | Hard cut | `T_PROLOGUE_SILHOUETTE_STREET` → `EndPrologue` | DONE |
| 7 | In the dark: rubble falls; "PROLOGUE - THE INVITATION" / "CHAPTER 1 - THE EMPTY STREETS" | Sound + title cards | `EndPrologueRoutine` | DONE |
| 8 | Aarav comes to **where he fell** (no teleport), sun lower, the neck behind him is buried | Continuity, world lock | `prologueSeal` = Prologue_Seal_Collapse at (0,-119), sun -5° | DONE |
| 9 | Ch1 objectives, any order: Kabir's camera = recording 1/3 (final video, Aarav behind him), recording 2 in House_B (-34.5,-61), recording 3 on street (21.5,-77.5) | Discovery, subtitles | `GameManager.Chapter1Beat`, Pickup onInteract | DONE (text only, no Kabir voice clips) |
| 10 | Bare footprints from the street to the sealed house: photograph them (evidence + guidance) | Environmental, photo | `Evidence_Footprints` PhotoTarget | DONE (placeholder quads, swap for decals) |
| 11 | House_A key in House_B → sealed room → Kabir's notebook (the haveli) → door slams, corner figure → flashlight (or 8 s) → it drops from the ceiling → door bursts open | Interactive scare | `Pickup_KabirNotebook` → `T_CH1_LOCKED_ROOM_ENCOUNTER` → `ScareFigure` → `T_CH1_CEILING_DROP` | DONE |
| 12 | Outside the door with all objectives done: "Kabir was here... and then the haveli." Objective: go to the haveli. No black screen | Continuity | `T_CH1_ESCAPED` → `EndChapter1` | DONE (Ch2 haveli interior not built) |

World-lock rules: the collapse seals the way back to the jeep for Ch1–Ch6 (the ending returns to the entrance at dawn via a scripted wake-up, so the rubble never needs clearing in play). The stone-gate lane stays open (dead end, no harm). Any later lock must be a door/collapse the player sees or hears.

Pacing: Intro/arrival = curiosity (no threat, daylight). Neck/gate = unease (silence, shadow in window). Stone gate = first direct contact (voice). Silhouette = first real fear, then a cut, never a chase. Ch1 = investigation first, entity only in the sealed-room scare.

Silent One: all `SilentOne_*` use `Art/Props/SilentOne_Placeholder.prefab` (primitive figure, 2.45 m, tilted featureless head) until a real rigged model exists. House_A/House_B scaled (2, 1.5, 2): interiors ~6 x 10 m, 4.5 m ceiling, 2.7 m door. Chudail removed from the scene (`GhostChaser` script kept for the Silent One AI).

## Recording rules (story decision 2026-12-16)
- Opening drive: **no recording plays**. The phone only buzzes.
- Prologue: one recording, Kabir's invitation on the phone (`Recording_KabirPhone`, `Kabir_Voice_A`). Stone gate voice: `Kabir_TuAaGaya`.
- Chapter 1: **one** recording only, the video on Kabir's camera (`Pickup_KabirCamera` → `T_CH1_KABIR_CAMERA_FOUND`). Line: "Bhai, mujhe lagta hai koi meri copy kar raha hai."; Aarav appears behind Kabir. Voice clip still missing.
- Chapter 4 "final recording" is **fake** (made by the Silent One), like every recent recording (Ch5 reveal).
- Clues in Prologue/Ch1 come only from the story doc and the level design doc.
- `Kabir_Rec2` and `Kabir_Rec3` are no longer used (their non-canon pickups were removed).

