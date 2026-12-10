# Kuldhara: The Last Silence - Horror Game (Unity, Mobile-first + PC)

First-person horror game based on the real abandoned village of Kuldhara, Jaisalmer (Rajasthan).
Main scene: `Assets/_Kuldhara/Scenes/GameScene.unity`.

## Status legend

**[DONE]** built and working · **[MODIFY]** exists, needs changes · **[NEW]** must be built · **[OPT]** optional improvement

---

## 1. Story overview (NEW canon: "Kuldhara: The Last Silence")

Source: `Kuldhara_The_Last_Silence_Story.md` (Downloads, Dec 2026). It **replaces** the earlier Paliwal/Diwan story (kept below as *Legacy story*).

- **Genre:** psychological + supernatural survival horror, **first person only**, no combat, no weapons.
- **Setting:** Kuldhara, present day. Prologue + 6 chapters + ending + post-credit scene. Tagline: *"Some villages are abandoned. Some are waiting."*
- **Premise:** Aarav Mehta, a documentary filmmaker, follows a recording from his missing brother Kabir ("Bhai... yahan koi rehta hai... Agar meri awaaz sunai de... toh jawab mat dena", with a temple bell in the background). His jeep breaks down near the village and he goes in on foot.
- **Truth:** 15 years ago Aarav (child) and Kabir found an underground passage. Kabir got trapped and Aarav ran. The family never spoke of it and Aarav buried the memory. The Silent One kept Kabir's voice and used it to lure Aarav back.
- **Ending (canonical, dark):** Aarav wakes at the entrance at dawn. His camera footage shows the Silent One behind him. Kabir's voice calls: "tu sach mein Aarav hai?" His jeep-mirror reflection tilts its head and smiles. **The thing that left may not be Aarav.** Post-credit: a tourist gets Aarav's voice message "Please... yahan mat aana", and a silhouette stands far inside the village.
- **Disclaimer (keep):** real place, fictional entity, ritual, mythology and events. Never present them as history.

## 2. Characters

| Character | Role | Asset status |
|---|---|---|
| **Aarav Mehta** (27) | Player (FPP). Camera, flashlight, recorder | [MODIFY] `PlayerMain`; needs FPP hands + held camera [NEW] |
| **Kabir Mehta** (23 now / child then) | Present only through recordings, photos and the entity's voice; child Kabir in Ch5 | [NEW] child model (Ch5 bed scare), voice lines |
| **Old Watchman** | Warns Aarav, gives cryptic answers, vanishes | [MODIFY] reuse **Villager** model (fixed rig, Mixamo idle) with older material/props |
| **The Silent One** | Only enemy. ~8 ft, very thin, long limbs, featureless face, tilted head, burnt skin, unnatural movement | [NEW] model + anims. `GhostChaser` AI reused [MODIFY]. Chudail model does **not** fit |
| Child Aarav, father (Ch5 memories), tourist (post-credit) | Brief / silhouette | [NEW] can be silhouettes; the tourist is not seen in detail |

**Entity rules:** it does not move while the player looks at it, and it repositions when the player looks away. It imitates voices (Kabir, Aarav). Show it rarely, only as silhouettes and reflections until Ch3, with the full reveal in Ch6. Signature whisper: "Sun raha hoon...". AI states: Dormant, Observing, Stalking, Hunting, Psychological Attack, Attack.

## 3. Chapter progression → existing locations → mechanics

| Ch | Story beats | Existing location | Reuse | New work |
|---|---|---|---|---|
| **Prologue: The Invitation** | Jeep breaks down; collect camera; photograph the entrance; play Kabir's recording; shadow in a window disappears; Kabir's voice behind a small stone gate; open it, nobody there; tall silhouette at the end of the street; cut to black | South `Gate` + road outside + first houses of `Buildings` | `GameManager` toasts/objectives, `GhostTrigger` (gate scare), `HorrorAudio.Play3D`, Chudail_TriggerScare pattern | Jeep prop [NEW]; camera pickup + **photo mode** [NEW]; recording playback UI [NEW]; window-silhouette trigger [NEW, simple]; small stone gate (kit wall + door) [NEW]; **daytime lighting preset** [NEW] |
| **Ch1: The Empty Streets** | Abandoned houses (half-eaten meals, broken utensils, photos, footprints); Kabir's camera with a final video showing Aarav behind Kabir; find 3 recordings; photograph evidence; unlock the sealed room; **door locks, silhouette in corner, ceiling drop, escape**; evidence that Kabir explored here | Streets, `VillageSquare`, `AbandonedShop`, `Buildings`, `Baori`, `CursedWell` (free exploration) | `ObjectiveTrigger` collect-N loop (diyas → **recordings**), map markers, journal, `GhostChaser` stalk/chase, `HidingSpot`, retry-from-checkpoint | **2–3 enterable house interiors** [NEW]; door/drawer/key interaction system [NEW]; video playback (RenderTexture/VideoPlayer) [NEW]; footprint decals [NEW]; scripted door-lock + ceiling-drop sequence [NEW] |
| **Ch2: The House of Whispers** | Haveli; manuscript (pages missing); Watchman dialogue then vanishes; rooms, keys, missing pages; **mirror puzzles**; hidden room; **reflection smiles, hand pushes out**; staircase underground | `HauntedHaveli` (north, already the Ch1 goal) | `ObjectiveTrigger` goal, Villager model as Watchman, journal for manuscript pages | **Haveli interior** [NEW, largest environment task]: the current `Haveli` is a solid mesh with 1 collider. Mirror system (reflection camera → RT, room-only) [NEW]; mirror puzzle [NEW]; dialogue subtitles [NEW]; stair → underground transition [NEW] |
| **Ch3: The Forgotten Temple** | Inscriptions "Uska naam mat lena. Uski awaaz ka jawab mat dena"; 4-symbol sequence puzzle; ring the bell; **all candles go out, flashlight on, entity at the entrance, head tilts, says "Ab ghar chalein?" in Aarav's voice**; passage opens | `AncientTemple` (centre of village) | `LightFlicker`, `TorchController`, `GhostChaser` (Observing), Diya model (as temple candles/lamps) | Temple sanctum interior or walled courtyard [NEW]; symbol puzzle [NEW]; bell (interact + village-wide audio) [NEW]; candle group kill [NEW, small]; passage opening animation [NEW] |
| **Ch4: Beneath the Village** | Tunnels; belongings of missing villagers; chamber of faceless carvings with a fresh carving of Aarav's face; **battery management**; hide; environmental puzzles; **Voice Trap** (Kabir's voice from different tunnels, some false); **crawl, footsteps copy you, entity right behind, chase**; Kabir's final recording ("hum dono yahan pehle bhi aa chuke hain"); childhood photo | **None exists** | `GhostChaser` hunt/chase, `HidingSpot` (cupboards/niches), `HorrorAudio` 3D voices, collect pattern | **Underground level** [NEW], built as an additive scene; flashlight **battery** [MODIFY `TorchController`: oil logic → battery]; **crouch/crawl** [NEW in `PlayerController`]; voice-trap system [NEW]; footstep-mimic sequence [NEW]; carvings props [NEW] |
| **Ch5: The Forgotten Memory** | Memory flashes (child running, child crying in a locked room, a man calling, a hand letting go); photos/recordings reveal the childhood visit; **Kabir on a child's bed, "tu mujhe phir chhod ke jaayega?", face becomes the entity**, distortion, chase, crawls toward the camera; entrance to final chamber | Underground memory chamber + "old haveli" (story says haveli) | Haveli interior (Ch2) re-dressed; `PastReveal` (camera/light-only visibility) for memory ghosts; Villager rig for silhouettes | Memory flashback FX (post-process + fade) [NEW]; child Kabir model [NEW]; bedroom set [NEW]; face-swap/transform moment [NEW]; entity crawl anim [NEW] |
| **Ch6: The Last Silence** | Huge chamber, stone platform, silhouette carvings; final manuscript (entity can only be confined through a person's voice and identity); childhood truth; entity speaks in Kabir's voice; **activate ritual symbols; shaking, flicker, full reveal, multiple voices; grab; black** | Underground (Ch4 scene, end) | Ch3 symbol puzzle reused, `LightFlicker`, camera shake | Final chamber set [NEW]; full-reveal anims + grab cinematic [NEW]; multi-voice audio [NEW] |
| **Ending + post-credit** | Dawn at the entrance; camera beside him; jeep still there; footage shows the entity behind him; phone call; jeep-mirror reflection tilts and smiles; THE END; tourist + voice message + silhouette | South `Gate` + jeep (Prologue area) | Prologue set, mirror system (Ch2), recording UI | **Dawn lighting preset** [NEW]; phone call UI [NEW]; credits [NEW]; short cinematic camera control [NEW] |

**Flow:** chapters chain through `GameManager` chapter state + checkpoint save (one checkpoint per chapter start and before each chase). The overworld village stays loaded. The haveli interior and the underground are **additive scenes** loaded at their doors/stairs, so there is no loading screen mid-chapter (use async load during a short corridor).

## 4. Existing systems: reuse map

| System | Status | New-story use |
|---|---|---|
| `PlayerController` FPS move, sprint/stamina, mobile joystick, `IsHidden` | [DONE] | Keep. [MODIFY] add crouch/crawl, interact raycast, head-bob tuning, FPP hands |
| `TorchController` torch toggle, `InBeam()`, Diya-mode oil | [DONE] | Torch → flashlight with **battery** (reuse oil timer code). Diya-mode → candidate for **camera viewfinder** (see Open decisions) |
| `GhostChaser` hidden/watch/stalk/notice/chase/attack, vanishes when looked away, NavMesh | [MODIFY] | Map onto Silent One states. Add **"freeze while observed"** rule, voice-imitation triggers, scripted hunt toggles per chapter |
| `HidingSpot` trigger zones (bushes) | [DONE] | Reuse for cupboards, under beds, niches. [OPT] hide-peek camera |
| `ObjectiveTrigger` collect N + story text, goal trigger | [MODIFY] | Generalise "diya" → story item (recording, page, photo, key) |
| `GameManager` HUD, quest text, journal, toasts, retry, chapter end | [MODIFY] | Chapter state machine, subtitles/dialogue, checkpoint save. Journal → "Aarav's notes" |
| `PastReveal` beam-only visibility | [DONE: visible only through the camera] | Camera-anomaly reveals / memory ghosts. Story says the village has **no people**, so the 8 `_PastReveals` villagers have no current role |
| `HorrorAudio` (Play3D, vocals), `LightFlicker`, `GhostTrigger`, `MapUI`, `SettingsUI`, Mobile* | [DONE] | Voice traps, candle/flicker scares, gate scare, map, settings (add graphics tier) |
| `KuldharaLevelBuilder` / `KuldharaUIBuilder` | [DONE] | Keep as the single source of layout. New sets (interiors, underground) go in **separate scenes**, not the builder |
| Village layout: gate, square, shop, temple, haveli, baori, cursed well, walls | [DONE] | Prologue/Ch1/Ch3/Ending in place. Baori + cursed well = extra Ch1 exploration/evidence spots |
| Models: Villager (rig fixed), Diya, RajasthaniWell, Haveli door, clay pots, thali, dead tree, Flashlight | [DONE] | Watchman, temple lamps/candles, set dressing, flashlight |

## 5. New assets / mechanics / audio / FX required

**Mechanics [NEW]:** interaction system (doors, drawers, keys, notes, pick up / inspect); camera **photo mode** (viewfinder, zoom, shutter, evidence detection); recording/video player UI; subtitles + dialogue; key/lock inventory (flashlight, camera, keys, notes); symbol sequence puzzle (temple + final chamber); mirror reflection + mirror puzzle; voice-trap director; footstep mimic; crouch/crawl; flashlight battery + pickups; chapter checkpoints/save; short cinematic sequences (cut-to-black, grab, phone call).

**Characters/anims [NEW]:** Silent One (idle tilt, unnatural walk, crawl, ceiling drop, grab, full-reveal bend); child Kabir; FPP arms (hold flashlight, hold camera, open door, pick up). The Watchman uses the Villager + Mixamo idle [MODIFY].

**Environment [NEW]:** jeep; small stone gate; 2–3 house interiors; haveli interior (multi-room, mirror room, hidden room, stairs); temple sanctum/courtyard + bell + 4 symbol stones; underground tunnels (crawl tunnel, carvings chamber, voice-trap junctions, memory chamber, childhood bedroom, final chamber); footprints, food, utensils, photos (decals/props).

**Audio [NEW]:** all voice lines (Kabir adult/child, Aarav, Watchman, entity-as-Aarav/Kabir, multi-voice); "Sun raha hoon..." whisper set; bell + echo; per-zone ambience (wind, creaks, whispers, water drips, crawling); chase footsteps/breathing; phone ring.

**FX [NEW]:** dust motes, sand gusts, fake volumetric light shafts, candle flames (reuse Diya), memory distortion (chromatic/blur/vignette pulse), reality-shift swaps (objects change when unseen), cut-to-black transitions.

## 6. Environment and level-design changes

- **Keep** the whole village and builder layout. No rebuild.
- **Add** a jeep + broken road outside the south gate (Prologue, Ending, post-credit). Add a small stone gate on the first street.
- **Make enterable:** 2–3 `Buildings` houses (Ch1), the **Haveli** (Ch2/Ch5), the **Temple** (Ch3). These are solid meshes today, so interiors must be built (separate interior scenes behind real door meshes are cheapest).
- **New:** underground scene under the temple (entry Ch3) and haveli stair (Ch2 ending). The story has both an underground stair at the haveli and a passage at the temple. Treat them as one connected network: the haveli stair is seen/blocked in Ch2 and used later.
- Legacy-only content (diyas on relics, red ground messages, Shrine_Goal, Baori diya) gets removed or repurposed as Ch1 evidence later. Don't delete until the decisions below are made.
- **Time of day:** the scene is currently night. Story: Prologue/Ch1 muted warm day, mid-game sunset/moonlight, late underground, ending dawn. That needs 3–4 lighting presets (day, sunset, night, dawn).

## 7. Horror atmosphere and visual direction

Goal: **premium modern mobile horror**, grounded in Rajasthan sandstone, getting darker and colder as the story goes on.

- **Lighting:** baked GI per preset (lightmaps + light probes) for the village and interiors. Real-time only for the flashlight (shadow-casting spot), 1–2 hero lights per scene, and candles (no shadows, Forward+ handles many). The flashlight is the "main character light": cookie texture, soft falloff, slight sway.
- **Atmosphere:** height fog (URP fog + gradient), fake volumetric shafts (additive cone meshes / particles) in haveli windows, temple doors and tunnel cracks, dust motes, sand gusts outdoors, drifting fog underground.
- **Materials:** PBR sandstone with normal + detail maps, vertex-colour dirt/sand blending, decals (footprints, soot, stains). Replace the flat KuldharaKit/HorrorProps (see Model review) first in camera-visible spots.
- **Grading:** a per-chapter Volume profile (warm desaturated day → teal moonlight → near-monochrome underground with warm flashlight), vignette, film grain, subtle chromatic aberration on scares only.
- **Camera:** FPP head-bob, lean on peek, short controlled shakes on major beats only, letterbox fade for cinematics, never long loss of control.
- **Composition:** stage silhouettes against light (window, street end, temple doorway). Reflections (mirrors, jeep mirror) are story devices, so render them properly only where they matter.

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
| Mirrors | Static cubemap | RT 512, room-only | RT 1024 |

**Hardware (recommended, to verify on devices):** minimum is a Snapdragon 720G / Adreno 618-class phone, 4 GB RAM, Vulkan, Android 10 (Low). Target is Snapdragon 7-series Gen 1+ / Dimensity 8000-class, 6–8 GB (Medium). High is Snapdragon 8 Gen 2+ (High). Thermal target: 30 fps sustained for 20 minutes.

**Techniques:** SRP Batcher on; GPU instancing for rocks/vegetation; LOD groups on all buildings/props (3 levels + cull); keep occlusion baking; texture mipmap streaming with ASTC (6x6 environment, 4x4 hero/characters); baked lightmaps + light probes (APV only on High if tests allow); Forward+ for candle-heavy rooms; one real-time shadow caster (sun *or* flashlight); additive-scene streaming for interiors/underground; audio pooling + compressed Vorbis ambience; budget ~200 draw calls (Medium), ~150k–250k visible triangles; avoid overdraw from stacked transparent fog (use few large soft particles); skinned characters ≤ 15k tris, entity ≤ 20k.

## 9. Dependencies and technical risks

| Risk | Why | Mitigation |
|---|---|---|
| Interiors (haveli, temple, houses) | Biggest content cost; current meshes are solid | Additive interior scenes, modular sandstone kit, reuse rooms between Ch2 and Ch5 |
| Underground level | Doesn't exist at all; Ch4–6 depend on it | Greybox first, then dress; one scene with streamed sections |
| Silent One model/anims | Hero asset, needs non-human motion; the Chudail model is the wrong silhouette | Commission/generate early; humanoid rig + hand-keyed creepy clips; temporary capsule silhouette for greybox |
| Mirror reflections on mobile | Extra camera render = 2x cost in that room | Room-only, low-res RT, disabled outside trigger; cubemap fallback on Low |
| "Freeze while observed" AI | Needs a reliable visibility test (frustum + raycast) every frame | Already partly in `GhostChaser` (vanish when looked away); extend, don't rewrite |
| Voice-acted lines (Hindi) | Many lines, two Kabir ages, entity versions | Record early; pitch/filter processing for the entity |
| Daylight to night presets | Baked GI per preset multiplies bake time/memory | Bake only what each chapter uses; the overworld needs day/sunset/night/dawn |
| Builder regen | `Build Level` regenerates `_Kuldhara_Level` and can wipe hand-placed story objects | Keep story objects outside `_Kuldhara_Level` (as `_Gameplay`/`_PastReveals` already are) |
| Video playback (Kabir's camera) | VideoPlayer on Android codecs | H.264 baseline, short low-res clips, or in-engine recorded sequences |

## 10. Roadmap (milestones)

| M | Goal | Contents | Depends on |
|---|---|---|---|
| **M0** ✅ | Decisions (core done 2026-12-10; 7–11 still open) | Resolve the Open decisions below; freeze the chapter list | Story approval |
| **M1** | Core FPP kit | Interaction system, inventory, camera photo mode, recording UI, subtitles, flashlight battery, crouch/crawl, chapter/checkpoint manager | M0 |
| **M2** | Graphics baseline | 3 quality tiers, HDR + grading profiles, baked lightmaps on the village (night + day), LODs, mip streaming, device test on 3 phones | parallel to M1 |
| **M3** | Prologue + Ch1 playable | Jeep, small gate, window silhouette, 2–3 house interiors, Kabir camera video, sealed-room + ceiling scare. Silent One greybox AI (freeze rule) | M1 |
| **M4** | Silent One | Model, anims, AI states, voice imitation, whisper signature | start early, needed by M3 polish |
| **M5** | Ch2 + Ch3 | Haveli interior + mirrors + Watchman; temple puzzle + bell scare | M1, M4 |
| **M6** | Ch4–Ch6 | Underground scene, voice trap, crawl chase, memory FX, bedroom scare, final chamber, grab | M4, M5 |
| **M7** | Ending + polish | Dawn preset, phone call, jeep mirror, credits, post-credit, audio pass, performance/thermal pass | M6 |

**Highest risk / start first:** Silent One asset (M4), haveli interior, underground greybox.

## 11. Open decisions (contradictions with the old design)

1. ✅ **RESOLVED (2026-12-10): new story adopted, old story dropped.** ~~Whole story replaced.~~ Paliwal descendant / Dadi's diary / Chudail / Diwan Salim Singh twist / 4 diyas / 1825 Diya-mode is **not in the new story**. Confirm the old story is dropped completely (Chapter 1 "Khaali Gaon" stays playable until replaced).
2. ✅ **RESOLVED: keep `GhostChaser` AI, add the freeze-while-observed rule; the Chudail model stays as a placeholder until the Silent One model exists.** ~~Chudail vs Silent One.~~ Keep the `GhostChaser` logic and replace the model? (recommended) Or keep the Chudail as a second presence? (contradicts "one unique entity")
3. ✅ **RESOLVED: option (a). Diya-mode becomes the camera viewfinder; the villagers become faceless memory ghosts (Ch5).** ~~Diya-mode / `PastReveal` / 8 villagers.~~ The story says the village has no people. Options: (a) repurpose Diya-mode as the **camera viewfinder** that reveals anomalies (story 7.3 "discover anomalies through the camera"), with villagers as faceless memory ghosts in Ch5; (b) remove them. Recommended (a).
4. ✅ **RESOLVED: 4 presets (day, sunset, night, dawn), each with baked lighting and a grade.** ~~Time of day.~~ The scene is night-only; the story wants day → sunset → night → dawn. Approve multiple lighting presets.
5. ✅ **RESOLVED: single canonical dark ending (follows the new story).** ~~Endings.~~ Old plan: 3 endings + secret (84 diyas). New: one canonical dark ending. Confirm single ending.
6. ✅ **RESOLVED: Prologue + 6 chapters (follows the new story).** ~~Chapter count.~~ Old 5 chapters vs new Prologue + 6. Confirm the new structure.
7. **Haveli/temple underground link.** The story has a stair under the haveli (Ch2 end) *and* a passage under the temple (Ch3 end). Confirm they are one network, with the haveli stair blocked until Ch3.
8. **"Old haveli" in Ch5.** The same haveli as Ch2 re-dressed as a memory, or a separate house? Recommended: reuse the Ch2 interior, distorted.
9. **Behind-you scare (scare #2).** The main-story intro says "when he lowers the camera, something is standing directly behind him", but the Prologue chapter only has the window shadow and the street-end silhouette. Confirm where the behind-you moment goes (suggested: right after the window zoom).
10. **Death sequence.** The story names an "Attack → designed death sequence" but gives no detail. Needs design (current: retry from last checkpoint).
11. **PC support.** Old doc says Mobile + PC; the new direction is mobile-first. Confirm PC stays a target.

---

## Legacy story (superseded, kept for reference)

### Old story (Paliwal / Diwan)

- **Real history (base):** In 1825 the Paliwal Brahmins of Kuldhara (84 villages) left in a single night. Nobody saw them go.
  Folklore says Diwan Salim Singh of Jaisalmer crushed them with lagaan (tax) and wanted the mukhiya's daughter.
  Before leaving they cursed the land: "Whoever settles here will be ruined."
- **Player:** A Paliwal descendant who comes to Kuldhara with Dadi's diary. The gate seals behind them and night falls.
- **Goal:** Learn what happened that night and where the villagers went.
- **Twist (final chapter):** The player thinks lighting the diyas frees the villagers' souls. In fact the curse was a
  prison for Diwan Salim Singh's soul, and the player is breaking it. First hint at the end of Chapter 1: a man's voice
  at the haveli says "Shukriya... now come inside". The hidden message at the square warns: "HAVELI MAT JAANA".
- **Disclaimer to show in game:** "Inspired by folklore." The Chudail and the twist are fiction. The Paliwals are
  always shown as victims and heroes, never as villains.

### Old gameplay (Chapter 1 "Khaali Gaon": built and playable)

1. Enter through the south gate. Find **4 diyas**: Chaupal (square), Bazaar (shop), Temple, Cursed Well. Map markers show them.
2. Each diya tells part of the story (toast + Journal).
3. **Torch (F):** normal light.
4. **Diya-mode (Q / candle button):** warm light that shows the village of 1825 (red messages on the ground; the bazaar
   diya exists only in this mode). It runs on about 25 s of oil, and while it burns the Chudail comes 4x sooner and spots you from further away.
5. **Chudail:** stalks, watches, vanishes, then hunts on sight. If she catches you, retry from the last diya.
6. **Survive:** sprint (faster than her while stamina lasts), or hide in a thick bush **with the torch off**.
   If she is more than 10 m away, she loses you.
7. The last diya starts a chase. Run to the haveli (north) to reach "Chapter 1 Complete".

### Old chapter plan

| # | Chapter | Content |
|---|---------|---------|
| 1 | Khaali Gaon | Done (above) |
| 2 | Lagaan | Diwan's oppression, avoid the soldiers' shadows |
| 3 | Mukhiya ki Beti | Inside the haveli, the Chudail's secret |
| 4 | Sukha Kuan | Baori water-channel puzzle (Baori diya already placed, inactive) |
| 5 | Shraap | Final chase, 3 endings + secret ending (84 hidden diyas) |

## Project layout (restructured 2026-12-10)

```
Assets/_Kuldhara/        the game: Art/{Characters,Props,Environment,Shaders,Textures}, Animation/Mixamo, Audio/{Music,Ambience,SFX},
                         Scenes (MainMenu = build 0, GameScene = 1), Scripts/{Core,Player,AI,Interaction,UI}, Editor (builders), UI, Generated
Assets/_Kuldhara/_Legacy old/unused own assets (brick walls, DrunkMen, car scene, old textures/materials): check, then delete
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
| GameManager | Menu, HUD, diyas count, story/journal, retry, chapter end, toasts |
| PlayerController | FPS movement, sprint/stamina, mobile input, `IsHidden` |
| TorchController | Flashlight on/off (F), battery drain, low-battery flicker, sway |
| CameraViewfinder | Camera raise (Q / camera button): zoom, REC overlay, auto-photo when a PhotoTarget is held in the centre for 1 s; `InView()` used by PastReveal; raised camera lures the Silent One |
| PhotoTarget | Evidence to photograph; sets key `photo:<id>`, journal note, `onPhotographed` event |
| Pickup (Recording) | Plays an AudioClip, transcript shown as toast + saved to journal |
| PastReveal | Object visible/collidable only inside the diya beam |
| HidingSpot | Trigger zone that hides the player |
| GhostChaser | Chudail AI: hidden, watch, stalk, notice, chase, attack |
| ObjectiveTrigger | Diya pickup (with story text) / haveli goal |
| HorrorAudio, LightFlicker, MapUI, Mobile*, SettingsUI, GhostTrigger | Audio, lights, map, mobile UI, settings, gate scare |
| MainMenu | **Separate menu scene** (`Scenes/MainMenu.unity`, build index 0): Continue (only with save `save_chapter`), New Game (confirms overwrite), Settings, Quit; async-loads GameScene behind a fade |
| Interactable / PlayerInteractor / Door / Pickup | Look + E / contextual Use button. Door (key lock, scripted `Lock()`/`Close()`), Pickup (key, note, battery, item). `onInteract` UnityEvent for story hooks |
| PlayerController (crouch), TorchController (battery) | Crouch/crawl (C / button, headroom check); flashlight battery 300 s, low flicker, pickups refill |

Editor: `KuldharaLevelBuilder` (village), `KuldharaUIBuilder` (all UI: **Build UI** for GameScene, **Build Main Menu** for the menu scene). UI follows `Kuldhara_The_Last_Silence_UI_UX_Guidelines.md`: charcoal/off-white/ochre, IBM Plex Sans + Cinzel (OFL, `UI/Fonts`), contextual HUD (objective hint fades, battery/stamina only when relevant, no minimap). Menu backdrop: `UI/MenuBackground.png` (rendered from the village). Edit the builder, never the generated UI by hand.

## Model review

| Model | Status |
|-------|--------|
| Sketchfab: AartiThali, AncientClayPots, DeadTree, GhostWoman, JaisalmerHaveliDoor | Good, keep |
| Chudail, Haveli, Flashlight, Ruined_Structure_SM | OK, keep |
| Diya (3k tris), RajasthaniWell (12k), Villager (15k, Humanoid rig; avatar rebuilt Dec 2026, uses Mixamo Idle/IdleLong/walking) | **New, in game.** Diya sits on every relic; the well stands at the chaupal and the cursed well; 8 villagers are `_PastReveals` (shown only in Diya-mode) |
| Sketchfab/OldWell, Sketchfab/GoldenRitualLamp | Replaced by RajasthaniWell / Diya, **deleted** |
| KuldharaKit (houses, walls, pillar, jharokha, temple, stairs, platform) | Flat orange boxes with no stone detail. Replace the most visible ones: houses, temple, jharokha, pillar |
| Kit_Awning | Flat pink plane. Replace |
| HorrorProps (bushes, cart, charpoy, fences, dead trees, rocks, debris) | Very low-detail placeholders. Replace bush, cart, charpoy, rocks |
| Unused (not in level): DrunkMen, Western Town House, BrickWall*, house.fbx, SkullGhost, Ghost1, LowPolyTree, woodenfence, WallLamp | Can be deleted later to cut build size |

## Image prompts for image-to-3D (one image per model)

Every prompt asks for one object on a plain background, which is the best input for image-to-3D tools.
Generate the image, then convert it to 3D. Keep phone triangle budgets in mind: props under 5k triangles,
houses under 15k.

### New models needed

**1. Diya (clay oil lamp)**
> A single traditional Indian clay diya oil lamp, hand-made terracotta, small round shallow bowl with a pinched spout, cracked and soot-blackened rim, old and weathered, a cotton wick in the spout, no flame, isolated object centered, full view, 3/4 top angle, plain light grey background, soft even studio lighting, no shadows, no text, photorealistic PBR textures, game asset

**2. Rajasthani village well (kuan)**
> A single old Rajasthani village well from the Thar desert, round raised platform built of yellow Jaisalmer sandstone blocks, two carved sandstone pillars on opposite sides holding a stone crossbeam with an iron pulley wheel, frayed rope, worn steps up to the rim, cracks and sand in the joints, abandoned for 200 years, isolated object centered, full view, 3/4 angle, plain light grey background, soft even studio lighting, no shadows, no text, photorealistic PBR textures, game asset

**3. Paliwal villager man (1825), for ghost silhouettes**
> Full body of a Rajasthani village man from the early 1800s, Paliwal Brahmin, white dhoti and kurta, red-orange turban, thin build, barefoot, neutral A-pose, arms slightly away from the body, facing camera, plain light grey background, soft even lighting, no shadows, no text, realistic, game character

**4. Paliwal villager woman (1825)**
> Full body of a Rajasthani village woman from the early 1800s, ghagra skirt and odhni veil in faded red and ochre, silver anklets and bangles, barefoot, neutral A-pose, arms slightly away from the body, facing camera, plain light grey background, soft even lighting, no shadows, no text, realistic, game character

**5. Diwan Salim Singh (fictional depiction, Chapter 2+)**
> Full body of a stern 19th-century Rajput court minister, rich dark maroon angrakha robe with gold embroidery, jeweled turban, thick moustache, sword at the waist, cold expression, neutral A-pose, facing camera, plain light grey background, soft even lighting, no shadows, no text, realistic, game character

**6. Mukhiya's daughter (Chapter 3)**
> Full body of a young Rajasthani village woman from the early 1800s, simple ochre ghagra and maroon odhni covering her head, silver jewellery, gentle sad face, barefoot, neutral A-pose, facing camera, plain light grey background, soft even lighting, no shadows, no text, realistic, game character

**7. Lagaan ledger (bahi-khata)**
> A single old Indian red cloth-bound bahi-khata account ledger tied with a cotton string, thick yellowed pages, ink stains, frayed edges, lying closed, isolated object centered, 3/4 top angle, plain light grey background, soft even lighting, no shadows, no text, photorealistic PBR textures, game asset

**8. Dadi's diary**
> A single old leather-bound personal diary, worn brown cover, loose yellowed pages sticking out, a faded marigold flower pressed inside, closed, isolated object centered, 3/4 top angle, plain light grey background, soft even lighting, no shadows, no text, photorealistic PBR textures, game asset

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

**S5. Old broken-down jeep (Prologue, ending)**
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
