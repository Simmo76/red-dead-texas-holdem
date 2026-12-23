# Dead Man’s Hand — Phase 1 (Stage A) baseline & implementation proposal

**Status:** Phase 1 complete — awaiting owner approval before Phase 2 (lighting/material prototype).  
**Branch:** `cursor/dmh-3d-phase1-baseline-b19c`  
**Base commit audited:** `4eaad25` (`origin/main` at audit time)  
**Amendment:** Treats *Dead Man’s Hand 3D Upgrade Plan* as an amendment to the existing strategy.  
**PO art direction (2026-12-15):** Drop Jeremy (too cartoon). Target look = supplied RDR2 poker stills (inspiration only — no Rockstar assets), including **detailed weathered hands** on the card close-up.

Baseline evidence lives outside shipping resources:

- `artifacts/baselines/dmh-3d-phase1/` — screenshots, runtime metrics, size inventory, GLB mesh audit

---

## 1. What actually ships today (critical finding)

| Layer | Reality |
|---|---|
| **Player-facing runtime** | **Blazor WebAssembly + three.js** in Capacitor WKWebView (iOS) / browser / Android wrapper |
| **Unity 6000.0.32f1 + URP** | Present in-repo as parallel prototype / asset tooling source — **not** the shipping renderer |
| **Do not** | Embed Unity in the app, migrate engines, or treat Unity scenes as the production path |

Implication of the upgrade plan: implement cinematic upgrades **in three.js**, using Unity/Blender only as **offline** bake tools (already the house pattern: `tools/bake_*.py`, `tools/build_saloon_backdrop.py`, `tools/retarget_*.mjs`).

---

## 2. Product-owner art direction (locked)

### Rejected

- **Jeremy** (`Jeremy_Dead_Mans_Hand.unitypackage` → `Assets/JEREMY/*`) — **not in game today**, and **explicitly dropped** as too cartoon.
- Caricature / brightly toy-like silhouettes, plastic hat colours, flat clay lighting that fights the RDR2 references.

### Target (inspiration only)

From the owner’s RDR2 poker stills (kept local; **not** committed — Rockstar IP):

1. Warm conical lamp pool over green felt; cool night windows behind.
2. Readable faces in the light cone; deep room falloff.
3. Period grit: leather, wool, wood grain, worn felt — not glossy cartoon plastics.
4. Believable seated weight; cards/chips as physical props under the lamp.
5. Medium-high and close table framings; subtle atmosphere (smoke/haze only if cheap).
6. **Detailed player hands** (owner callout): knuckle form, pores/grime read, dirt in creases, believable card pinch — first-person/over-shoulder hole-card framing must sell weathered skin and aged card stock, not plastic mittens.

**Style budget:** premium stylised semi-realism that *reads* like those stills on an iPhone 13, not desktop AAA photorealism (no realtime SSS skin, strand hair, realtime GI, SSR, or volumetric fog stacks). Hand “detail” should come from **higher-priority hand albedo/normal (or packed) maps, roughness variation, and grip posing** — bake grime into textures rather than expensive skin shaders.

**Implication for sequencing:** after the Phase 2 lighting pass, the two-character proof must treat **seat-0 hand + card hold** as a first-class acceptance shot (match the owner’s hand close-up still in spirit), not an afterthought of body idle clips.

---

## 3. Measured baseline

### 3.1 Identity

| Field | Value |
|---|---|
| Commit | `4eaad25` |
| Branch at measure | `cursor/dmh-3d-phase1-baseline-b19c` |
| Quality tier | 0 (full: MSAA + PCF soft shadows) |
| Capture env | Cloud agent Linux Chromium, **llvmpipe software GL** |
| Viewport (metrics run) | 844×390 CSS @2× → canvas ~1477×682 |
| Device gate | **PENDING** — no physical iPhone 13 on this agent |

### 3.2 Application size (Capacitor-staged Release publish)

`dotnet publish -c Release` then Capacitor staging rules (`rm appstore-design`, strip `.br`/`.gz`):

| Metric | Value |
|---|---:|
| Staged `www/` raw | **~282–292 MB** |
| gzip-6 of staged tree | **~253 MB** (media already compressed ≈ raw) |
| Plan target download | ≤ 150 MB compressed |
| **Conflict** | Baseline is **~1.7× over** the plan’s 150 MB aim |

Category raw (staged, no `appstore-design`):

| Category | ~MB |
|---|---:|
| `img/` (UI, coach plates, cards, victory) | 90.5 |
| `audio/` | 85.3 |
| Western character GLBs | 44.9 |
| Street/octagon GLBs | 37.6 |
| Blazor `_framework` | 11.5 |
| Env GLBs (saloon + street) | 11.2 |
| Props / other | ~11 |

Largest western files: `Jacob.glb` ~18.5 MB, `CowboyGirl` ~7.0, `Bandit` ~6.7, `Sheriff` ~6.4, `mighty-cat` ~3.6, `reactions` ~2.7; saloon `backdrop.glb` ~5.1.

**Owner decision needed:** raise the download budget, or approve a size-reduction program (octagon optional download, audio bitrate cull, coach PNG recompress, Jacob variant strip) *before* adding saloon content.

### 3.3 Runtime scene cost (software GL — structure only)

From `window.pokerScene` on the live saloon table (tier 0):

| Metric | Observed |
|---|---:|
| Seats | 6 |
| Draw calls | ~126–300 (varies with overlays/mode) |
| Triangles submitted | **~0.72M–1.0M** |
| Geometries / textures | ~90–102 / ~168–186 |
| JS heap (Chromium) | ~140 MB used |
| RAF timing | **Not valid for device gates** (llvmpipe ~2–5 FPS) |

Plan investigation targets: ≤100 draw calls, 150–250k visible tris. Current full-table triangle load is **~3–4×** that investigation band — mostly character multi-mesh outfits + 187k-tri saloon backdrop.

### 3.4 Mesh audit (local `gltf-transform` / GLB JSON)

| Asset | ~Triangles (all meshes in file) | Notes |
|---|---:|---|
| `Jacob.glb` | ~195k | Multiple head/outfit variants shipped in one GLB; 69 joints; 9 body clips |
| `Sheriff.glb` | ~99k | 85 joints |
| `Bandit.glb` | ~89k | |
| `CowboyGirl.glb` | ~82k | 104 joints |
| `backdrop.glb` | ~187k | Single merged meshopt mesh |
| `mighty-cat.glb` | 0 mesh | Animation catalogue only |
| Plan LOD0 character | 12–25k | **Current bases are far above** |

Screenshots (own build): `artifacts/baselines/dmh-3d-phase1/01-full-table.jpg`, `02-overhead.jpg`, `03-player-closeup.jpg`, `04-steady-play.jpg`.

### 3.5 Local tooling inventory

| Tool | Status on this agent |
|---|---|
| .NET 8 SDK | Installed for publish (`8.0.428`) |
| Node 22 + Playwright | Used for capture |
| `gltf-transform` | Used for mesh audit |
| Blender | **Not installed** — required for next bake stages |
| Unity Editor | **Not installed** — optional; web path does not need it at runtime |
| Physical iPhone 13 | **Unavailable** — FPS/thermal/size-on-device gates PENDING |

---

## 4. Assets we can reuse (no purchase)

Already licensed / converted and in the web tree (see `ASSET_LICENSES.md`):

| Asset | Role vs RDR2 refs |
|---|---|
| Dead Man’s Hand PUB `backdrop.glb` | Indoor saloon shell — keep; improve lighting/materials rather than replace |
| Western cast: Jacob / Sheriff / Bandit / CowboyGirl | Closest owned semi-real humanoids; **reuse**, but optimise + desaturate toy hat/palette reads |
| Mighty Cat + Cocomotion + reactions clips | Seated poker body language — keep; improve hand/card attachment |
| Poker chips GLB + parchment/Kenney cards | Props — keep; tune materials under warm key |
| PUB chair GLB | Seats — keep |
| Poly Haven wood/felt; Kenney audio | Table surfaces / foley — keep |
| Existing three.js quality tiers + frame governor (30/15 FPS) | Performance scaffolding — keep |

**Do not import Jeremy.** Package also contains Beat ’Em Up template noise unrelated to poker — ignore.

Cheapest path to “closer to the stills” is **not** a new character pack purchase: it is lighting + material grading + LOD/atlas optimisation of the **existing** Western cast and saloon, then a two-character interaction proof.

---

## 5. Recommended implementation path (cost-effective)

Preserve: poker engine, HUD/GUI, coaching, NPC AI, regression harness. Feature-flag presentation changes; legacy path remains fallback.

### Phase 2 — Lighting / materials prototype (approve next)

**Files (primary):**

- `Web/CinematicPoker.Web/wwwroot/js/poker-scene.js` — lantern/key/fill/moon, ACES exposure, fog, shadow cone, contact-shadow blob, felt/wood material params  
- Optional small module split later: `presentation/lighting-saloon.js` (only if it reduces risk; not required for first PR)  
- No engine/GUI/coach/AI edits

**Work:**

1. Lighting-only pass matching ref recipe: warm key pool, cool window fill, one shadow caster, softer contact under chairs/table.  
2. Material pass: reduce plastic specular on hats/buttons; richer felt roughness; wood rail response; card readability preserved.  
3. Before/after screenshots at fixed camera + software and (when available) device timing.  
4. Stop for owner visual approval.

**Est. effort:** small (presentation-only JS + tuning). **Cash cost:** $0.

### Phase 3 — Two-character proof (Jacob + CowboyGirl)

**Reuse:** existing GLBs + mighty-cat clips.  
**Add:** grip anchors, one chip push + one card peek presentation path driven by existing `pokerScene.action` / deal events — presentation timing must not block engine timers.  
**Hands (PO priority):** author/verify `CardHold` offsets so thumbs read as pinching aged cards; prefer keeping **hand mesh detail + 1K hand textures** even when body LOD drops; optional offline bake of dirt/wear into Jacob hand albedo (no new pack). Compare fixed over-shoulder hand shot to owner still.  
**Bake (needs Blender on builder):** strip unused Jacob outfit/head variants from shipping LOD0; generate LOD1/LOD2 offline via existing bake scripts pattern — **do not** decimate player hands as aggressively as torso/props.  
**Est. cash cost:** $0 if we stay on owned packs. **Only seek purchase** if owner rejects David Grette likeness *or* hand fidelity after lighting + texture/grip work.

### Phase 4 — Full-table vertical slice

All seats, deal/call/raise/fold/showdown camera presets, audio markers, quality tiers. Still no gameplay changes.

### Phase 5 — Optimise size & GPU

Priority order by measured baseline:

1. **Download size:** coach UI PNGs (~3 MB each × many), street audio set, optional octagon pack, Jacob multi-variant GLB.  
2. **Triangles:** character LOD + backdrop decimation of unseen backfaces/rooms.  
3. **Draw calls:** material atlas / merge static saloon; instance chips.  
4. Device FPS/thermal on iPhone 13 release build (three matched runs).

### Explicit non-goals until approved

- Buying a new Western pack  
- Unity runtime migration / second engine  
- Jeremy import  
- Broad refactors of `Home.razor`, coaching, AI, or harness  
- Shipping Rockstar reference stills in the repo

---

## 6. Architecture sketch (presentation-only)

Keep one-way data flow (already true for web): Blazor engine snapshots → `window.pokerScene` → three.js.

Suggested isolated additions (names adaptable):

| Module | Responsibility |
|---|---|
| `PresentationTelemetry` | frame interval, draw calls, tris, heap; debug-only |
| `VisualQualityController` | extend existing GFX tiers + frame governor |
| `PokerCameraDirector` | overview / action / showdown blends (0.25–0.5 s) |
| `SeatRig` / `TablePropController` | anchors for cards/chips; pool/reconcile on skip |
| `CharacterAnimationDriver` | existing mixers + interruptible gestures |

Event mapping (already partially present via snapshot + `action`/`emotion`): hand start, deal, turn, action committed, board, showdown, pot, reset — hand/sequence/seat IDs only; never leak hidden cards.

---

## 7. Risks

| Risk | Impact | Mitigation |
|---|---|---|
| Download already ≫ 150 MB | Store rejection / install friction | Owner must pick budget or cut packs before adding content |
| Character tris ≫ LOD budget | Heat / tier-2 cast reduction | Offline LOD + variant stripping in Blender |
| David Grette look still “gamey” vs RDR2 stills | Owner dissatisfaction | Lighting prototype first; purchase gate only after that fails |
| Hand close-up exposes low skin/finger fidelity | Breaks the shot the owner cares about most | Protect hand tris/textures in LOD; grit maps + grip pose before buying a hand pack |
| No Blender/Unity on agent | Cannot bake LODs here | Install Blender locally in env, or bake on Mac CI |
| No iPhone 13 on agent | FPS/thermal PENDING | Gate Phase 5 on physical device; do not claim pass from llvmpipe |
| Animation tells leaking strength | Fairness | Cosmetic RNG independent of hole cards (already policy) |
| Size cuts touching octagon/audio | Scope creep | Separate PR; saloon-first |

---

## 8. Estimated costs

| Item | Estimate |
|---|---|
| Phase 2 lighting/materials | $0 assets; engineering only |
| Phase 3 two-character proof on owned cast | $0 assets |
| Blender install in cloud env (if approved) | $0 software (open source) |
| Optional new Western pack (only if cast rejected) | **Ask first** — typically Asset Store humanoid packs; do not buy without approval |
| AI/cloud processing | Prefer local bake/capture (this Phase 1 used local publish + Playwright + gltf-transform) |

---

## 9. Acceptance criteria before Phase 2 starts

Phase 1 is accepted when owner agrees:

1. Shipping renderer is **three.js**, not Unity.  
2. **Jeremy is out**; RDR2 stills are art direction only, including **detailed hands** as a named priority for the player card close-up.  
3. Baseline size (~292 MB staged) and scene cost (~0.7–1.0M tris) are acknowledged.  
4. Download budget is either **raised** or a **size-cut list** is approved.  
5. Next work is **lighting/material prototype only**, feature-flagged, no gameplay/GUI/coach/AI/harness changes.  
6. Device FPS gates remain **PENDING** until iPhone 13 Release measurements exist.

Phase 2 exit (for later): fixed-camera before/after saloon shots; no >5% p95 frame regression on device when measured; card/UI contrast preserved; owner signs atmosphere direction.

---

## 10. File-level change map (proposed, not yet implemented)

| Path | Phase | Change |
|---|---|---|
| `docs/baselines/dmh-3d-phase1/*` | 1 | This proposal + pointers |
| `artifacts/baselines/dmh-3d-phase1/*` | 1 | Metrics & screenshots (non-shipping) |
| `Web/.../js/poker-scene.js` | 2 | Lighting/materials/shadow/fog/exposure |
| `Web/.../js/frame-governor.js` / `pixel-budget.js` | 2–5 | Only if telemetry hooks needed |
| `tools/bake_western_npc.py` et al. | 3–5 | LOD / strip variants (needs Blender) |
| `ASSET_LICENSES.md` | 3+ | Only when new licensed derivatives land |
| Engine / coaching / AI / harness | — | **No changes** |

---

## 11. Ask to the owner

Please approve or amend:

1. Proceed to **Phase 2 lighting/material prototype** on the existing saloon + Western cast?  
2. Download budget: keep striving for ≤150 MB (implies cuts) or set a new ceiling (recommend stating installed vs thinned download separately)?  
3. May we install **Blender** in the cloud environment for offline LODs (no asset purchase)?  
4. Confirm **Jeremy remains permanently out** of evaluation.
