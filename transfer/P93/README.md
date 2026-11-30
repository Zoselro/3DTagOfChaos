# P93 — Heaven Of Bakery §93 (2026-11-22)

- `sky_cannon_door/door.py` — Blender script: rejoins the old (broken-looking) back hatch into the barrel, builds a new door
  (cap, rim, inner ring, knob, hinges, rivets) and a separate dark hole + gold rim, exports the 6 sky cannon FBX
  (`SkyCannon_*To*.fbx`, now in Unity `Assets/09. Environment/HeavenOfBakery/SkyCannons/`). Originals: `transfer/P91`.
- `shots/` — check images: cannon door (`hatch_*`), impact effects (`fx_sheet`: balloon pop / gum shrapnel),
  jam factory doorway before (`jam_door`, floating handle pieces) and after (`door_after`), ramp entry after clearing
  (`landtop_after`), mill stair-side gaps (`mill_gaps`).
- `bgm/harp6.py` (+ `harp2.py` synth) → `HarpFull6_TwinCascade.ogg` = new HeavenOfBakery BGM (`BakeryPaint.ogg`):
  TwinHands opening 7.3 s (moved to G major) → Cascade low intro cut to 5.7 s → Cascade cascades → ritardando + fermata
  (rolled E minor add9 chord, bisbigliando hold). Previous game file: `bgm_backup/BakeryPaint_before93.ogg`.
  Preview mp3: `sfx_preview/HOB_HarpFull5/HarpFull6_TwinCascade.mp3`.
- `shots/rim_zfight_before|after.jpg` — red = pixels that flip when the camera moves 1 mm (z-fighting) at the plateau edge.
