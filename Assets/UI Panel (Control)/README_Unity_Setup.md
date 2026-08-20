# THE HIDDEN ROOT — Modular HUD Components v8

These UI graphics are intentionally separated so each component can be moved,
resized, animated, replaced, or scripted independently in Unity.

## Included assets

| File | Purpose |
| --- | --- |
| `THR_UI_WASD.png` | Standalone movement guide |
| `THR_UI_HealthFrame.png` | Static HP frame with an empty transparent cavity |
| `THR_UI_HealthFill.png` | Full red health fill controlled by `fillAmount` |
| `THR_UI_MouseAttack.png` | Standalone mouse/left-click attack guide |
| `THR_UI_SwapIcon.png` | Single scroll/swap indicator |
| `THR_UI_WeaponSlot_1.png` | Empty weapon slot numbered 1 |
| `THR_UI_WeaponSlot_2.png` | Empty weapon slot numbered 2 |

## Unity import settings

Apply these settings to every PNG:

- Texture Type: Sprite (2D and UI)
- Sprite Mode: Single
- Pixels Per Unit: 16
- Mesh Type: Full Rect
- Filter Mode: Point (no filter)
- Compression: None
- Generate Mip Maps: Off
- Wrap Mode: Clamp
- Alpha Is Transparency: On

## Suggested Canvas hierarchy

```text
HUD_Root
├── Movement_WASD
├── Health
│   ├── HealthFill
│   └── HealthFrame
├── WeaponSlots
│   ├── WeaponSlot_1
│   │   └── WeaponIcon_1
│   └── WeaponSlot_2
│       └── WeaponIcon_2
└── MouseGuide
    ├── MouseAttack
    └── SwapIcon
```

## Health bar setup

1. Place `THR_UI_HealthFill.png` behind `THR_UI_HealthFrame.png`.
2. On the fill Image component, set Image Type to `Filled`.
3. Set Fill Method to `Horizontal` and Fill Origin to `Left`.
4. Drive `fillAmount` using `currentHealth / maxHealth`.

The frame stays static while only the red fill changes.

## Weapon slots

Keep each collected weapon sprite as a child of its matching slot. The weapon
art can then be changed without replacing or editing the slot frame.

Set the weapon icon child to preserve its aspect ratio and keep padding around
the slot edges. Hide the child Image until a weapon has been collected.

## Important

- Do not merge these PNGs into one sprite.
- Do not enable bilinear filtering or texture compression.
- Keep the original alpha channel.
- Use integer scale values where practical to retain crisp pixel edges.
