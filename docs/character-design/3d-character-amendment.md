# Dead Man’s Hand — 3D character amendment

**Status:** Proposed. Replaces the uploaded character-amendment workflow.
**Editor:** Unity `6000.0.32f1` on your machine, driven from Cursor Desktop.
**Shipped table:** the Three.js scene in `Web/CinematicPoker.Web`, wrapped for iOS. Unity stays the place you build characters. The iOS app does not start loading Unity prefabs.

Poker logic, NPC brains, profiles, coaching, UI, camera, save data, and the harness stay as they are. This amendment covers character prefabs, the local Editor connection, and the export that seats those prefabs in the existing viewport.

## Who does what

You work in the open Unity Editor:

1. Choose the character model.
2. Apply the animations on that model.
3. Save a prefab in the folder below.

Cursor does not pick models, download packs, or author clips. After you save a prefab, Cursor Desktop finds it through the Unity API and runs one project export command. That command writes the GLB and the catalogue entry the web table already knows how to load.

A cloud agent has no path to your Editor. Discovery and export run in Cursor Desktop while that Editor is open on the same machine.

## Connect Cursor Desktop to the local Editor

Use Unity’s current local bridge: the [Unity CLI](https://docs.unity.com/en-us/unity-cli/replace-mcp-server-unity-cli) `unity mcp` server, backed by the Unity Pipeline package. It talks to the Editor on localhost only. It is free and separate from Unity AI. The older MCP server inside `com.unity.ai.assistant` is deprecated; do not install that package for this work. A third-party bridge such as Coplay is unnecessary once `unity mcp` connects.

Do this once, on the machine where you open the project. A cloud session cannot do it for you.

1. Install the [Unity CLI](https://docs.unity.com/en-us/unity-cli/use-unity-cli) and confirm `unity --version`.
2. Open this project in Unity 6 and leave the Editor running.
3. In a terminal, from the project root: `unity auth login`, then `unity pipeline install`. Return to the Editor and let it recompile. `unity pipeline install` adds the Pipeline package to `Packages/manifest.json`. That manifest change is part of connecting the Editor; review the diff before you commit it.
4. `unity pipeline editors` should report Pipeline installed. `unity status` should report this Editor reachable.
5. Preview the Cursor config with `unity mcp configure cursor --dry-run`, then write it with `unity mcp configure cursor`. Unity’s command keeps every other MCP entry. Prefer the user-level Cursor config it writes. Do not commit account tokens. If more than one Editor is open, pin this project with `--project-path` or `UNITY_PROJECT_PATH`.
6. `unity skill install cursor` so Desktop has Unity’s own Editor skills.
7. Restart Cursor Desktop and enable the Unity MCP server. Ask it to read the Unity Console. Approve the tool call. The first connection may also need an Accept in the Editor.

`unity pipeline install` is the approval gate for touching the Unity project. Until you run it, no package is added from this plan.

## Prefab contract

Put finished prefabs here:

| Scene | Folder |
|---|---|
| Saloon | `Assets/Characters/Table/Saloon/` |
| Octagon | `Assets/Characters/Table/Octagon/` |

A prefab is ready for export when all of these are true:

- You saved it in the matching folder.
- The Animator uses the clip names the table already plays: `Check`, `Bet`, `Fold`, `FoldShake`, `IdleHoldCards01`–`03`, `IdleSit01`–`06`, `IdleSitArmsFolded01`, `Win01`–`03`, `Lose01`–`04`. Extra celebration clips can sit on the same controller; missing names fall back to the current idle.
- A small marker component names the appearance id and the scene (`saloon` or `octagon`). Cursor reads that component. It does not guess from mesh names or from profile skill.
- The id is unique inside that scene. One prefab is one seated body.

Appearance stays separate from gameplay profiles. The same id can be pinned to a seat later. Selection for a table uses a visual hash, not the poker RNG. Gender, skin, and clothing do not change how a seat plays.

## What Cursor runs after the prefab exists

With the Editor open, a Cursor Desktop request does only this:

1. Find prefabs under `Assets/Characters/Table/` through the Unity API (`AssetDatabase`, `PrefabUtility`, the marker component).
2. Read the Animator clip names, rig, and materials. Report anything missing. Do not repair the art.
3. Call one Editor menu, added for this amendment: `Cinematic Poker → Characters → Export Ready Prefabs`. Default is a dry run that lists what it would write.
4. On your explicit export request, that command writes:
   - one GLB per prefab into `Web/CinematicPoker.Web/wwwroot/models/characters/western/` or `.../street/`
   - one catalogue entry the lineup in `table-lineup.js` can read
5. Leave the current Jacob, Sheriff, Bandit, Cowboy Girl, and fighter GLBs in place. A failed export keeps the seat on those files.
6. Print the prefab path, GLB path, clip list, and byte size. Commit the GLB, the catalogue, and a row in `ASSET_LICENSES.md` together.

The menu is the Unity API path. Cursor invokes it. Cursor does not re-export by clicking through the Editor, and it does not add a second animation system in JavaScript. Seating, scale, and the shared clip player stay in `makeCharacter` (`poker-scene.js`). Per-model seated offsets live on the marker and are applied only when the GLB is placed.

The export utility is still to be written. It waits until you have connected Desktop and saved the first prefab. It follows the existing Editor menu style in `Assets/Scripts/Editor/` (`Cinematic Poker → …`). Authoring FBX and Unity packages stay out of `wwwroot`.

## Roster, motion, and budget

These targets are unchanged and still provisional:

- Six distinct appearances per scene, enough for the six seats, with more than one female body in the saloon. Recolouring one mesh is not a second character. The saloon today seats Cowboy Girl twice and tints her skin. The octagon has two female fighter GLBs and two male bodies that also ship as variations.
- You supply the motion on the prefab. Use captured or purchased clips you trust. Generated skeletal keyframes are not the source.
- Face, eyes, and hands stay the quality priority. Starting budget, to be checked on a real iPhone 13: 30 FPS minimum, about 20–40k triangles on a visible character, face textures up to 2048, clothing at 1024 where that holds up, about 2–4 materials.
- No new CDN, remote packs, or Addressables migration. Share meshes and clips when the export can do it without duplicating payloads.
- Spend stays at zero until you decide a licensed pack is required. Record every new asset in `ASSET_LICENSES.md` before it is exported. Do not use Rockstar, or any other unlicensed likeness.

## Verified baseline

Checked in the repo. Device frame time, thermal behaviour, and TestFlight download size are unmeasured.

| Item | Fact |
|---|---|
| Seats | 6 in both scenes (`table-lineup.js`) |
| Live characters | Western: `Jacob.glb` (18 MB), `Sheriff.glb`, `Bandit.glb`, `CowboyGirl.glb`. Shared mood clips: `mighty-cat.glb`. Octagon: four fighter GLBs plus `FemaleFighter1.glb` and `FemaleFighter2.glb` |
| On-disk character folder | about 82 MB under `wwwroot/models/characters/` |
| Not seated | `Hunter.glb`, `Jimmy.glb`, and the Kenney FBX prototypes under `Assets/Resources/Poker/Models/Characters/` |
| Memory safety | After a crash, graphics tier 2 skips Sheriff and Bandit (`poker-scene.js`). A heavier face is judged on a full table, including that tier |
| Existing bake path | Blender scripts `tools/bake_western_npc.py`, `tools/retarget_western_biped.mjs`, `tools/retarget_cowgirl.mjs`, `tools/bake_female_fighters.py`. The Editor already has `Cinematic Poker → Bake Mighty Cat onto Jacob (Humanoid)` for one clip set. New bodies go through the prefab export above once it exists |

## Sequence

| Stage | Who | Gate |
|---|---|---|
| A | You connect Cursor Desktop with the steps above. This document is the scope. | `unity status` sees the Editor. Console read from Desktop succeeds. Pipeline manifest diff reviewed. |
| B | You build one saloon prefab and apply its clips. Desktop finds it and dry-runs the export, then exports once when you say so. | The GLB sits in the real saloon camera. One physical iPhone 13 pass. The old body returns if load fails. |
| C | You build a second prefab with a clearly different proportion. Same export. | Shared clip names play on both. |
| D | The export writes catalogue entries: fixed id, unique-per-table, legacy fallback. | Existing harness passes. Same seed plays the same hand with the new visuals on or off. |
| E | You fill both scene folders. Desktop exports the ready set, not unfinished prefabs. | Both tables field distinct bodies. Each file has a licence row. |
| F | Measure download size and the full table on the iPhone 13. | Numbers compared with the 82 MB folder and a thinned TestFlight build. No claim of a smaller download until that report exists. |

## Tests

Keep the current harness. When the catalogue exists, add cases for a valid marker, a missing prefab, a duplicate id, deterministic seat assignment, and fallback to the current GLB. Do not change global thresholds.

## Rollback

The export writes new files beside the current GLBs. Removing a catalogue entry returns that seat to Jacob, Sheriff, Bandit, Cowboy Girl, or the current fighter. Your Unity prefab stays where you saved it. Disconnecting MCP is turning off the Unity server in Cursor Desktop; the Editor and the prefabs remain.
