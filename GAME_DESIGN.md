# The Curse of Kuldhara - Horror Game (Unity, Mobile-first)

First-person horror game set in the abandoned village of Kuldhara, Jaisalmer (Rajasthan). Fictional supernatural story inspired by folklore; never present it as history.
Main scene: `Assets/_Kuldhara/Scenes/GameScene.unity`.

**Story authority:** `Docs/STORY_CANON.md` (final, 2026-12-17). It overrides anything in this file. The old story ("Kuldhara: The Last Silence") is archived in `Docs/_Archive/` and must not be used.

## Status legend

**[DONE]** built and working · **[MODIFY]** exists, needs changes · **[NEW]** must be built · **[OPT]** optional improvement

---

## 1. Story overview (canon: `Docs/STORY_CANON.md`)

- **Genre:** first-person psychological + supernatural horror, no combat. 30-45 min. Prologue + 3 chapters + finale + ending.
- **Premise:** Aarav comes to Kuldhara to find his younger brother Kabir, who went there to film a documentary and sent a last voice message asking Aarav to come if he stopped answering.
- **Truth:** Kabir removed a ritual object and broke the protective seal over the Mukhiya's daughter's spirit. The curse turned Kabir into **The Silent One**; his consciousness is still inside and sometimes resists.
- **Ending:** the ritual (anklet + temple seal + daughter's last memory) frees the daughter and restores Kabir. Dawn walk out. Twist: "Main toh tujhe sirf ek baar bula paya tha..." (sequel hook, not a failed rescue).
- **Horror:** Scripted Horror Director only; no free-roaming monster.

## 2. Characters

| Character | Role | Asset status |
|---|---|---|
| **Aarav** | Player (FPP), searching for his brother | [DONE] FPP controller |
| **Kabir / The Silent One** | Younger brother, transformed by the curse. Very tall, very thin, long fingers, burnt surface, face obscured | [NEW] model; `SilentOne_Placeholder.prefab` meanwhile. Human Kabir for the ending [NEW] |
| **Mukhiya's daughter (spirit)** | Victim bound to the underground chamber; helps complete the ritual | [NEW] spirit visual + voice |
| **Salim Singh** | Backstory context only (diary). Never an enemy | text only |

## 3. Chapter progression → locations

| Part | Scenario | Beats (summary) | Location |
|---|---|---|---|
| **Prologue: The Arrival** | Outer | Drive, Kabir's message, vehicle stops, Kabir's clue points to the haveli, distant silhouette | South entrance, gate, first street |
| **Ch1: The House of Memories** | Outer | Haveli, family photos puzzle → silver anklet; sightings, no chase | `HauntedHaveli` (north) |
| **Ch2: The Forgotten Temple** | Outer | 4 memory symbols → bell → temple seal; closer encounters; first chase → underground entrance | `AncientTemple` (centre) → route to underground |
| **Ch3: The Underground Curse** | Underground | Kabir's camera + recording; stalking, hiding, voice deception; broken-seal puzzle | Underground zone (not built) |
| **Finale + Ending** | Underground → Outer | Daughter's truth, "Bhai... ghar chalein?", ritual, Kabir restored, dawn exit, twist | Final chamber, village exit |

Full beat ledger: `STORY_MAP.md`.

## 4. Existing systems: reuse map

| System | New-story use |
|---|---|
| `PlayerController`, `PlayerInteractor`, Mobile* | Keep as is (move, sprint, crouch, hide, interact) |
| `TorchController` | Flashlight; flashlight-reveal beat in Ch2 |
| `CameraViewfinder` + `PastReveal` | Kabir's camera reveals the hidden wall symbol (Ch3) |
| `PhotoTarget`, `Pickup` (Key/Note/Battery/Item/Recording), `Door` | Clues, diary, photos, anklet, seal, Kabir's recording; locks |
| `StoryTrigger` | One-shot scripted encounters (show/hide, vanish, look-at, door lock, clip, `requiresKey`) |
| `ScareFigure` | Posed Silent One close encounters |
| `GhostChaser` | Silent One movement: stalk / chase. Not in the scene now; re-attach to the Silent One model |
| `HidingSpot` | Ch3 hiding sections |
| `HorrorAudio` (`silent_*` SFX), `LightFlicker` | Audio scares, flicker beats |
| `GameManager` | Beats per chapter, objectives, journal, checkpoints |
| `IntroDrive` | Prologue drive |
| `KuldharaLevelBuilder` / `KuldharaUIBuilder` | Village layout and UI. Story objects live under `_Gameplay/Story`, outside the builder |

## 5. New work required

- **Mechanics:** `SequencePuzzle` (photos Ch1, tablets Ch2, final memory), ritual sockets (anklet, seal), thin `HorrorDirector` (single Silent One, appear/vanish/chase, cooldown).
- **Characters:** Silent One model + anims (tall, thin, long fingers, burnt, face obscured); human Kabir (ending); daughter's spirit.
- **Props:** family photos, diary, silver anklet, four memory tablets, temple bell, temple seal, Kabir's camera + bag, altar, broken seal structure.
- **Environment:** haveli interior, temple courtyard/side passage, chase route, underground passages + final chamber.
- **Audio:** Kabir lines (drive message, Ch3 recording, "Bhai... ghar chalein?", ending, twist), Aarav line, daughter's lines, bell, underground ambience.

## 6. Environment and level-design changes

- Keep the whole village and builder layout.
- Make enterable: haveli (Ch1), temple courtyard + side passage (Ch2).
- Underground: separate zone in the same scene (proposed entry: Baori steps at the end of the Ch2 chase).
- Block the temple until Ch2 (it sits between the entrance and the haveli).
- Lighting: Prologue/Ch1 late day, Ch2 dusk/night, underground dark, ending dawn.

## 7. Horror atmosphere and visual direction

Goal: **premium modern mobile horror**, grounded in Rajasthan sandstone, getting darker and colder as the story goes on.

- **Lighting:** baked GI per preset (lightmaps + light probes) for the village and interiors. Real-time only for the flashlight (shadow-casting spot), 1–2 hero lights per scene, and candles (no shadows, Forward+ handles many). The flashlight is the "main character light": cookie texture, soft falloff, slight sway.
- **Atmosphere:** height fog (URP fog + gradient), fake volumetric shafts (additive cone meshes / particles) in haveli windows, temple doors and tunnel cracks, dust motes, sand gusts outdoors, drifting fog underground.
- **Materials:** PBR sandstone with normal + detail maps, vertex-colour dirt/sand blending, decals (footprints, soot, stains). Replace the flat KuldharaKit/HorrorProps (see Model review) first in camera-visible spots.
- **Grading:** a per-chapter Volume profile (warm desaturated day → teal moonlight → near-monochrome underground with warm flashlight), vignette, film grain, subtle chromatic aberration on scares only.
- **Camera:** FPP head-bob, lean on peek, short controlled shakes on major beats only, letterbox fade for cinematics, never long loss of control.
- **Composition:** stage silhouettes against light (window, street end, temple doorway). 

## 8. Mobile graphics and optimisation plan

**Current state (measured):** URP `Mobile_RPAsset`, Unity 6000.3, Android, **one** quality level, HDR off, MSAA off, render scale 0.8, shadow distance 45 with 1 cascade, soft shadows off, **no lightmaps**, 7 real-time lights, occlusion culling baked, fog on, 1 global Volume. That looks "old mobile" mostly because of no baked GI, no HDR (weak bloom/grading) and flat placeholder models.

**Tiers (one URP asset + quality level each, picked on first launch by device RAM/GPU, changeable in Settings):**

| Setting | Low | Medium (target) | High |
|---|---|---|---|
| Target FPS | 30 | 30 locked | 30 (60 option) |
| Render scale | 0.7 + FSR1 upscale | 0.85 + FSR1 | 1.0 |
| HDR / post | Off, LUT grading only | On: bloom, grading, vignette | + film grain, CA on scares, SSAO (low) |
| MSAA | Off | 2x | 4x |
| Main shadows | 1 cascade, 25 m, hard | 2 cascades, 40 m, soft | 2 cascades, 50 m, soft high |
| Flashlight shadow | Off | On (512) | On (1024) |
| Additional lights | 2 | 4 (Forward+) | 8 (Forward+) |
| Lightmaps | Same baked GI for all tiers (cheap at runtime) | | |
| Textures | Mip limit 1 | Full + mip streaming | Full + mip streaming |
| Fog shafts / particles | Few | Full | Full + extra dust |

**Hardware (recommended, to verify on devices):** minimum is a Snapdragon 720G / Adreno 618-class phone, 4 GB RAM, Vulkan, Android 10 (Low). Target is Snapdragon 7-series Gen 1+ / Dimensity 8000-class, 6–8 GB (Medium). High is Snapdragon 8 Gen 2+ (High). Thermal target: 30 fps sustained for 20 minutes.

**Techniques:** SRP Batcher on; GPU instancing for rocks/vegetation; LOD groups on all buildings/props (3 levels + cull); keep occlusion baking; texture mipmap streaming with ASTC (6x6 environment, 4x4 hero/characters); baked lightmaps + light probes (APV only on High if tests allow); Forward+ for candle-heavy rooms; one real-time shadow caster (sun *or* flashlight); additive-scene streaming for interiors/underground; audio pooling + compressed Vorbis ambience; budget ~200 draw calls (Medium), ~150k–250k visible triangles; avoid overdraw from stacked transparent fog (use few large soft particles); skinned characters ≤ 15k tris, entity ≤ 20k.

## 9. Dependencies and technical risks

| Risk | Mitigation |
|---|---|
| Haveli / temple interiors (solid meshes today) | Modular sandstone kit, small rooms |
| Underground does not exist | Greybox first, then dress |
| Silent One model/anims | Placeholder (`SilentOne_Placeholder.prefab`) until a rigged model exists |
| Voice lines (Hindi) | Record early; filter for curse mimicry |
| Builder regen wipes hand-placed objects | Keep story objects under `_Gameplay/Story` |
| Save: `MainMenu` checks `PlayerPrefs` but nothing writes it | Add a save at chapter checkpoints |

## 10. Roadmap (story migration, 2026-12-17)

| Phase | Contents | Status |
|---|---|---|
| **1** | Archive old docs, canon copy, new `STORY_MAP.md`, prologue intro text + chapter titles | DONE |
| **2** | Prologue to canon (message plays in the drive, Kabir's clue → haveli); remove Ch1 street beats that conflict (camera video, ceiling drop, "RUN") | TODO |
| **3** | `HorrorDirector` (single Silent One actor, appear/vanish/chase, cooldown) over `StoryTrigger` + `GhostChaser` + `ScareFigure` | TODO |
| **4** | Ch1 haveli interior + photo puzzle + anklet; Ch2 temple + tablets + bell + seal + chase | TODO |
| **5** | Underground, Ch3, finale, ending | TODO |

**Highest risk:** Silent One model, haveli interior, underground.

## 11. Open decisions

1. Aarav's own camera (jeep pickup, photo mode) is not in canon. Keep as a gameplay tool or remove?
2. The temple (centre) sits between the entrance and the haveli (north). Block the temple until Ch2, or swap locations?
3. Underground entrance: temple side passage → Baori stepwell (proposed) or under the temple?
4. Kabir voice lines to record: drive message (canon wording), Ch3 recording, "Bhai... ghar chalein?", ending dialogue, twist.
5. Death sequence on a caught chase (current: retry from checkpoint).

---

## Project layout (restructured 2026-12-10)

```
Assets/_Kuldhara/        the game: Art/{Characters,Props,Environment,Shaders,Textures}, Animation/Mixamo, Audio/{Music,Ambience,SFX},
                         Scenes (MainMenu = build 0, GameScene = 1), Scripts/{Core,Player,AI,Interaction,UI}, Editor (builders), UI, Generated
Assets/ThirdParty/       packs the game uses: Layer Lab (UI shapes/icons), DesertPack (skull), nTools (PrefabPainter)
Assets/ThirdParty/_Unused  packs no scene uses (~3 GB: Mixamo rest, Pizza&Games, Desert Buildings, cars, skies...): delete after a check
Assets/Settings, Assets/TextMesh Pro, InputSystem_Actions  stay at the root (URP / TMP / Input System expect them)
```

## Map (real Kuldhara layout)

Walled rectangle running north-south, with 3 parallel streets and cross lanes. The temple stands in the middle, the
chaupal is just inside the south gate, the bazaar is on the east street and the haveli is to the north. Outside the
walls: the baori to the east, the cursed well to the west, and the dry Kakni riverbed further west.
All layout constants sit at the top of `Editor/KuldharaLevelBuilder.cs`.
Rebuild: **Tools > Kuldhara > Build Level**, then **Bake Map Texture**, then **Bake Occlusion**, then **Check Navigation**.

## Code (`Assets/_Kuldhara/Scripts`)

| Script | Job |
|--------|-----|
| GameManager | HUD, objectives, story beats, journal, toasts, checkpoints, retry |
| PlayerController | FPS movement, sprint/stamina, mobile input, `IsHidden` |
| TorchController | Flashlight on/off (F), battery drain, low-battery flicker, sway |
| CameraViewfinder | Camera raise (Q / camera button): zoom, REC overlay, auto-photo when a PhotoTarget is held in the centre for 1 s; `InView()` used by PastReveal; raised camera lures the Silent One |
| PhotoTarget | Evidence to photograph; sets key `photo:<id>`, journal note, `onPhotographed` event |
| Pickup (Recording) | Plays an AudioClip, transcript shown as toast + saved to journal |
| PastReveal | Object visible only through the camera |
| HidingSpot | Trigger zone that hides the player |
| GhostChaser | Silent One movement: hidden, watch, stalk, notice, chase, attack |
| StoryTrigger / ScareFigure | Scripted encounters / posed scares |
| HorrorAudio, LightFlicker, MapUI, Mobile*, SettingsUI | Audio, lights, map, mobile UI, settings |
| MainMenu | **Separate menu scene** (`Scenes/MainMenu.unity`, build index 0): Continue (only with save `save_chapter`), New Game (confirms overwrite), Settings, Quit; async-loads GameScene behind a fade |
| Interactable / PlayerInteractor / Door / Pickup | Look + E / contextual Use button. Door (key lock, scripted `Lock()`/`Close()`), Pickup (key, note, battery, item). `onInteract` UnityEvent for story hooks |
| PlayerController (crouch), TorchController (battery) | Crouch/crawl (C / button, headroom check); flashlight battery 300 s, low flicker, pickups refill |

Editor: `KuldharaLevelBuilder` (village), `KuldharaUIBuilder` (all UI: **Build UI** for GameScene, **Build Main Menu** for the menu scene). UI follows `Kuldhara_The_Last_Silence_UI_UX_Guidelines.md`: charcoal/off-white/ochre, IBM Plex Sans + Cinzel (OFL, `UI/Fonts`), contextual HUD (objective hint fades, battery/stamina only when relevant, no minimap). Menu backdrop: `UI/MenuBackground.png` (rendered from the village). Edit the builder, never the generated UI by hand.

## Model review

| Model | Status |
|-------|--------|
| Sketchfab: AartiThali, AncientClayPots, DeadTree, GhostWoman, JaisalmerHaveliDoor | Good, keep |
| Haveli, Flashlight, Ruined_Structure_SM | OK, keep |
| Diya (3k tris), RajasthaniWell (12k) | In game |
| Sketchfab/OldWell, Sketchfab/GoldenRitualLamp | Replaced by RajasthaniWell / Diya, **deleted** |
| KuldharaKit (houses, walls, pillar, jharokha, temple, stairs, platform) | Flat orange boxes with no stone detail. Replace the most visible ones: houses, temple, jharokha, pillar |
| Kit_Awning | Flat pink plane. Replace |
| HorrorProps (bushes, cart, charpoy, fences, dead trees, rocks, debris) | Very low-detail placeholders. Replace bush, cart, charpoy, rocks |

## Image prompts for image-to-3D (one image per model)

Every prompt asks for one object on a plain background, which is the best input for image-to-3D tools.
Generate the image, then convert it to 3D. Keep phone triangle budgets in mind: props under 5k triangles,
houses under 15k.

### New models needed

**1. Diya (clay oil lamp)**
> A single traditional Indian clay diya oil lamp, hand-made terracotta, small round shallow bowl with a pinched spout, cracked and soot-blackened rim, old and weathered, a cotton wick in the spout, no flame, isolated object centered, full view, 3/4 top angle, plain light grey background, soft even studio lighting, no shadows, no text, photorealistic PBR textures, game asset

**2. Rajasthani village well (kuan)**
> A single old Rajasthani village well from the Thar desert, round raised platform built of yellow Jaisalmer sandstone blocks, two carved sandstone pillars on opposite sides holding a stone crossbeam with an iron pulley wheel, frayed rope, worn steps up to the rim, cracks and sand in the joints, abandoned for 200 years, isolated object centered, full view, 3/4 angle, plain light grey background, soft even studio lighting, no shadows, no text, photorealistic PBR textures, game asset

### New story models, P1 (Prologue + Chapter 1 vertical slice)

Same rules: one object, plain background, PBR. Budgets: characters 15–20k triangles, props < 5k, house shells < 15k.
Items 1–2 need rigs: run `Tools/Blender/rig.py` (humanoid); the Silent One then gets custom creepy clips.

**S1. The Silent One (main enemy)**
> Full body of a tall emaciated humanoid creature about 8 feet tall, extremely thin body with unnaturally long arms, long bony fingers reaching to the knees, smooth almost-human face with no eyes, nose or mouth, head slightly tilted, dark dusty burnt-looking cracked skin like charred clay, no clothes, no hair, standing upright in neutral A-pose with arms slightly away from the body, facing camera, plain light grey background, soft even lighting, no shadows, no text, realistic, horror game character

**S2. First-person arms (Aarav)**
> Not a good image-to-3D target (needs clean topology + rig). Use Mixamo / Unity Asset Store FPS arms, short sleeves of a dark utility jacket, Indian skin tone; animations: idle hold, hold flashlight, raise camera, reach / pick up, open door.

**S3. Handheld video camera (Aarav's, held in FPP view)**
> A single modern compact handheld camcorder, matte black body with worn edges, flip-out side screen open, short lens with lens hood, small red record light, a wrist strap, used and dusty, isolated object centered, 3/4 angle, plain light grey background, soft even studio lighting, no shadows, no text, no logos, photorealistic PBR textures, game asset

**S4. Kabir's damaged camera (Chapter 1 key item)**
> A single small handheld action camera with a cracked lens, scratched dark grey plastic body, sand in the seams, a frayed fabric strap, a sticker half peeled off, lying on its side, isolated object centered, 3/4 top angle, plain light grey background, soft even studio lighting, no shadows, no text, no logos, photorealistic PBR textures, game asset

**S5. Old broken-down jeep (Prologue, ending)**: done. Uses the Willys MB (`Art/Props/Jeep/Jeep_Willys.fbx`, decimated to 108k tris, 3.4 m, left-hand drive); the prompt below is kept for reference only.
> A single old open-top Indian off-road jeep like a 1990s Mahindra style utility vehicle, faded olive green paint, dusty and sun-bleached, canvas soft top folded, spare wheel on the back, bonnet slightly open, one flat front tyre, side mirror intact, desert dust on the body, isolated vehicle centered, full view, 3/4 front angle, plain light grey background, soft even lighting, no shadows, no text, no logos, photorealistic PBR textures, game asset

**S6. Audio recorder / phone (recordings, ending call)**
> A single old smartphone lying face up with a cracked screen and a worn rubber case, next to nothing else, dusty, isolated object centered, top 3/4 angle, plain light grey background, soft even studio lighting, no shadows, no text, no logos, photorealistic PBR textures, game asset

**S7. Small stone courtyard gate (Prologue: Kabir's voice behind it)**
> A single small old Rajasthani courtyard gate in a short yellow sandstone wall, arched opening with a weathered wooden two-panel door with iron studs and a rusted ring handle, about 2 metres tall, sand at the base, isolated object centered, full view, front 3/4 angle, plain light grey background, soft even lighting, no shadows, no text, photorealistic PBR textures, game asset

**S8. Abandoned meal (Chapter 1 evidence)**
> A single traditional brass thali plate on the floor with a half-eaten dried-up meal, broken roti pieces, two small steel katoris tipped over, a brass lota cup lying on its side, dust over everything, isolated object centered, top 3/4 angle, plain light grey background, soft even lighting, no shadows, no text, photorealistic PBR textures, game asset

**S9. Old photo frame (Chapter 1 evidence)**
> A single small old wooden photo frame with cracked glass, the photo inside faded and blank, lying slightly tilted, dusty, isolated object centered, 3/4 angle, plain light grey background, soft even lighting, no shadows, no text, photorealistic PBR textures, game asset

**S10. Wooden cupboard (hiding spot)**
> A single tall old Rajasthani wooden cupboard almirah, two doors with simple carved panels and iron hinges, one door slightly open, faded blue paint flaking off, dusty, isolated object centered, full view, front 3/4 angle, plain light grey background, soft even lighting, no shadows, no text, photorealistic PBR textures, game asset

**S11. Enterable house shell (replaces House_Small for Chapter 1 interiors)**
> A single small abandoned Kuldhara village house in Rajasthan, one storey, rough yellow-brown sandstone walls, flat stone roof, an open empty doorway with no door, two small open windows, the interior visible through the doorway as one empty room, walls of even thickness, sand-blown, isolated building centered, full view, 3/4 angle, plain light grey background, soft even lighting, no shadows, no text, photorealistic PBR textures, game asset
> Note: image-to-3D usually closes doorways. If it does, build the shell from KuldharaKit wall pieces in Unity and use this model only for the exterior look.

**S12. Flashlight battery pickup**
> A single pair of old AA batteries held together with a rubber band, worn labels with no text, slightly dirty, isolated object centered, 3/4 top angle, plain light grey background, soft even studio lighting, no shadows, no text, no logos, photorealistic PBR textures, game asset

**S13. Iron key**
> A single old hand-forged iron door key with a ring bow, rusty, about 10 cm long, isolated object centered, top 3/4 angle, plain light grey background, soft even studio lighting, no shadows, no text, photorealistic PBR textures, game asset

Footprints in sand = a decal texture, not a model.

### Replacements for weak models

**9. Kuldhara house, intact (replaces House_Small)**
> A single small abandoned Kuldhara village house in Rajasthan, one storey, walls of rough yellow-brown Jaisalmer sandstone blocks with mud plaster patches, flat roof of stone slabs, small wooden doorway, tiny square windows, a stone platform at the front, weathered and sand-blown, isolated building centered, full view, 3/4 angle, plain light grey background, soft even lighting, no shadows, no text, photorealistic PBR textures, game asset

**10. Kuldhara house, ruined (replaces House_Ruined)**
> A single ruined Kuldhara village house in Rajasthan, roofless, broken yellow-brown sandstone walls of different heights, a collapsed corner with rubble, an empty doorway, remains of a wall niche, sand drifted inside, isolated building centered, full view, 3/4 angle, plain light grey background, soft even lighting, no shadows, no text, photorealistic PBR textures, game asset

**11. Village temple (replaces Temple)**
> A single small old Hindu village temple of the Thar desert, yellow sandstone, a raised plinth with steps, small pillared porch, curved shikhara tower with carved bands, weathered and partly broken, isolated building centered, full view, 3/4 angle, plain light grey background, soft even lighting, no shadows, no text, photorealistic PBR textures, game asset

**12. Jharokha balcony (replaces Kit_Jharokha_Domed)**
> A single Rajasthani jharokha overhanging balcony window, carved yellow sandstone, small dome on top, lattice jali screen, supported by carved brackets, weathered and chipped, isolated object centered, front 3/4 angle, plain light grey background, soft even lighting, no shadows, no text, photorealistic PBR textures, game asset

**13. Carved pillar (replaces Kit_Pillar_Carved)**
> A single carved sandstone pillar from an old Rajasthani village, square base, octagonal shaft with carved bands, bracket capital on top, cracked and eroded, yellow Jaisalmer stone, isolated object centered, full view, plain light grey background, soft even lighting, no shadows, no text, photorealistic PBR textures, game asset

**14. Bazaar shop awning (replaces Kit_Awning)**
> A single old village shop front awning, torn faded saffron cotton cloth stretched over crooked wooden poles and a bamboo frame, dusty and sun-bleached, isolated object centered, 3/4 angle, plain light grey background, soft even lighting, no shadows, no text, photorealistic PBR textures, game asset

**15. Desert thorn bush (replaces Bush_Thicket, used as hiding spot)**
> A single dense dry desert khejri thorn bush from the Thar desert, thick tangle of grey-brown branches with few dusty green leaves, about 2 metres tall and wide, isolated object centered, full view, plain light grey background, soft even lighting, no shadows, no text, photorealistic, game asset

**16. Bullock cart (replaces Cart_Abandoned)**
> A single abandoned old Rajasthani bullock cart, wooden flatbed with two large wooden spoked wheels, one wheel broken, cracked weathered wood, iron rim rust, tilted on the ground, isolated object centered, full view, 3/4 angle, plain light grey background, soft even lighting, no shadows, no text, photorealistic PBR textures, game asset

**17. Broken charpai (replaces Charpoy_Broken)**
> A single old Indian charpai cot, wooden frame and legs, woven jute rope bed torn and sagging, one leg broken, dusty, isolated object centered, 3/4 top angle, plain light grey background, soft even lighting, no shadows, no text, photorealistic PBR textures, game asset

**18. Desert rocks (replaces Rock_Round / Rock_Slab)**
> A single cluster of weathered yellow-brown sandstone desert rocks, layered and eroded, partly buried in sand, isolated object centered, full view, 3/4 angle, plain light grey background, soft even lighting, no shadows, no text, photorealistic PBR textures, game asset

### After generating

Generated OBJs come in at about 1.5M triangles each. Two scripts in `Tools/Blender/` handle them:
`optimize.py` (decimate, URP textures, FBX) and `rig.py` (auto humanoid rig). Usage is in each file's first line. Blender-exported meshes are Z-up, so the prefab root needs
**+90 X** rotation (`UprightWell` in the builder does this for the well).

1. Import into `Assets/_Kuldhara/Art/<Characters|Props|Environment>/<Name>/` and set scale so one unit equals one metre.
2. Tell Claude the file name. The builder's `P("<Name>", ...)` and `PF(path, ...)` calls pick up the new model,
   then run **Build Level** again.
