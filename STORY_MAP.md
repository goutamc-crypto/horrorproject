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
