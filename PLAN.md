# Bird.exe confirmed development plan

Confirmed by the user on 2026-11-26. Work remains local; no public deployment is included.

## Approved product decisions

- Improve readable typography: 16px body/bubbles, 14–16px controls, useful secondary text >=12px; standard/large UI independent of bird scale.
- Use the user's crow/night-heron dialogue libraries; contextual events, three-line recent history, priority, cancelable heron response delays, matching food/time, all three languages.
- Clearly animated alternating feet, crouch/stand, anticipation, spread wings, flight, landing; preserve 96x96 logical sprites, limited palettes, binary alpha, thick heron neck and fixed neck-animation base.
- Both species act autonomously and expose Walk / Crouch / Fly commands. Airborne ground commands land first; sleeping birds wake first; drag cancels tasks and releases reservations.
- Four lightweight intentions (food, closeness, exploration, rest), species preferences, independent horizontal indicators, mild idle-weight effects. No chores, refusal, health/death, offline decay or punishment. Save each bird's state with stable identity; preserve species-shared nicknames.
- Three visual habitats: current simple scene, wetland, woodland. No terrain navigation, perch physics, species restrictions or automatic habitat switching. Separate habitat from UI palette. Desktop stays transparent.
- Replace sprite/card export with a frozen game-scene rectangle screenshot: drag/reverse drag, adjust/reselect, optional bubbles, preview, PNG, Escape cancellation. Include birds/items/effects/background, exclude controls. Desktop captures only app content with transparent empty space, never other apps.
- Crow display gift: after showoff, 15% chance, 180 active-second cooldown, one scene gift, expires after 60 active seconds. Click acknowledges; never subtract/add collection or reward. Clean on owner removal/switch.

## Architecture and files

Retain React/TypeScript/Vite + Canvas + sandboxed Electron. Engine owns transitions; manifest owns animation playback metadata. Extract only modules needed by these features.

Modify core/types.ts, core/engine.ts, characters/config.ts; add core/motion.ts and core/motivation.ts. Expand dialogue/index.ts, language files; add dialogue/controller.ts. Modify animation/renderer.ts; add scene/config.ts, renderer.ts and bubbleLayout.ts; add capture/snapshot.ts. Modify ui/App.tsx, style.css, Icon.tsx; add components for status, context menu, habitat picker and capture overlay. Modify storage/store.ts; add migrations.ts. Adjust desktop bridge only if required for interaction. Add editable animation-source and habitat assets; modify generation/copy/offline scripts and validation. Add focused tests and update README/TEST-RESULTS.

## Compatibility and risks

Preserve collection counts/first dates, six-bird limit, preferences, food species, input behavior, night-heron neck chains, audio controls, mouse passthrough, offline packaging. Migrate v1 without overwriting its backup. Temporary gifts never enter collectible-item logic. Use shared scene/bubble layout for screenshot consistency; account for DPR and clipping. Restore input/pause on every capture exit. Dynamic sprite bounds prevent wing/head clipping. Frame preview is a visual quality gate; valid state tests alone do not prove good animation. New source frames must not be overwritten by export scripts.

## Stages and acceptance

1. Foundation: typed data/events, stable bird profiles, v1 migration, independent pause reasons. Existing 12 tests and new migration/pause tests pass.
2. UI/dialogue: larger accessible controls, three-language event libraries, contextual/history/priority/delay rules. Typecheck and dialogue tests pass; responsive review.
3. Motion: editable pixel keyframes and previews; crouch/takeoff/fly/landing/feet; commands, safe paths and interruptions. Motion/asset tests and visual review pass.
4. Intentions/gifts: status card, per-bird snapshots, mild behavior weights, temporary gift interaction. Persistence, no-offline-decay and no-duplicate-collection tests pass.
5. Habitats/capture: shared scene render, wetland/woodland, rectangle selection/adjustment/bubbles/preview/PNG. Geometry and pause/input restoration tests; real browser verification.
6. Regression/delivery: full tests, typecheck, Web/offline builds, Windows rebuild and practical checks, source/build version correspondence and documentation.

After EVERY stage: run relevant checks, fix issues, update progress below, create an independent Git commit. Pause for major technical decisions, unsolved blockers or scope changes. Ordinary implementation details are delegated to the assistant.

## Test matrix

Retain original tests; cover motion completion/interruption, food/dialogue conditions and canceled delays, legal intention ranges and offline invariance, temporary gift lifecycle, migration corruption/write failure, six birds, neck-base pixel identity, palette/alpha/edge checks, screenshot reverse drag/DPR/bubbles/control exclusion/cleanup, language and large text at 390x844, desktop transparency/passthrough. Run six birds for 30 simulated minutes with deterministic varied input; explicitly distinguish simulation from real desktop/manual tests. Physical multi-monitor/DPI and subjective art quality need practical review.

## Progress

- Baseline: 12/12 tests and TypeScript check passed during analysis. Clean tracked working tree; baseline commit 1975b70.
- [x] Stage 1 — foundation: v2 migration preserves v1 backup, stable per-bird profiles and independent pause reasons. Typecheck passed; 15/15 tests passed (original 12 plus migration/pause coverage).
- [x] Stage 2 — UI/dialogue: standard/large typography independent of sprites; contextual CN/TW/EN banks, recent history, priority and cancelable heron delays. Typecheck passed; 18/18 tests passed. Browser layout review is scheduled with final integration.
- [x] Stage 3 — motion: editable species wing outlines, distinct feet/crouch/flight/landing; safe curved flight and manual/autonomous commands. Reviewed motion contact sheets; 50 sheets / 258 frames, <=16 colors, binary alpha, neck base locked. Typecheck and 21 tests passed.
- [x] Stage 4 — intentions/gifts: per-bird status card, mild intention weights, active-time snapshots, click-once temporary gifts with cooldown/expiry and owner cleanup. Typecheck passed; 24/24 tests passed, including offline invariance and unchanged collection.
- [x] Stage 5 — habitats/capture: shared pixel scenes/bubble layout, visual wetland/woodland, frozen reverse-drag/move/corner-adjust/preview/PNG capture with optional bubbles and cleanup. 27/27 tests; Web/offline build and offline structure passed. Isolated Electron Chromium integration passed: habitat, large UI, real sprite menu, status card, reverse selection, PNG download, blur cleanup, 390px layout and English capture. Evidence in output/qa. Existing private Chrome was not accessed after review rejection.
- [x] Stage 6 — regression/delivery: TypeScript and all 30 tests passed; six birds ran 30 simulated minutes. Actual PNG pixel validation, Web/offline builds, offline structure, final isolated Chromium and real main/preload integration passed. Fixed resize redraw/path cleanup, focus trapping and duplicate collection sound. Windows 0.2.0 portable built with compression level 1; packaged-file verification and commit-based source archive are recorded in output/delivery.json. Native OS passthrough recheck was stopped because the capture tool returned an unreliable target image; physical multi-monitor/DPI and file-protocol browser matrix remain explicitly unverified.

## Commit milestones

- Plan: 482751e
- Stage 1: aa8747a
- Stage 2: 0fb0642
- Stage 3: 10a7c6f
- Stage 4: 74e57d6
- Stage 5: fa75f1a
- Stage 6: final regression/delivery commit (git log; archive uses this HEAD).

Final artifact verification: 94 packaged files/metadata matched the final build; Windows ASAR lookup uses native path separators. Verification script correction is committed separately after Stage 6. Final source ZIP is generated directly from the final Git HEAD.
