# Asset folders and naming

Keep imported third-party files grouped by asset kind. Do not copy unrelated sample assets into the project root.

```text
Assets/FireSafetyTraining/
├── Scenes/                         # Scene_LivingRoom_ClassA, etc.
├── Prefabs/
│   ├── Environment/                # PF_ENV_...
│   ├── Extinguishers/              # PF_EXT_...
│   ├── Fires/                      # PF_FIRE_ClassA, etc.
│   ├── Signs/                      # PF_SIGN_...
│   ├── VFX/                        # PF_VFX_...
│   └── Audio/                      # PF_AUDIO_... (only when audio is a prefab)
├── Models/
│   ├── Environment/                # source meshes for rooms/furniture
│   ├── Extinguishers/              # source meshes and parts
│   └── Props/                      # fire props and general props
├── Materials/                      # MAT_...
├── Textures/                       # TEX_...
├── Audio/
│   ├── Ambience/                   # SND_AMB_...
│   └── Effects/                    # SND_SFX_...
├── VFX/Textures/                   # TEX_VFX_...
├── Credits/                        # AssetCredits.csv and license evidence
└── (existing Scripts, Editor, Data folders remain as they are)
```

## Naming convention

- Scene: `Scene_<Room>_<FireClass>`; e.g. `Scene_LivingRoom_ClassA`.
- Prefab: `PF_<Category>_<Name>`; e.g. `PF_EXT_Water`, `PF_FIRE_ClassA`, `PF_SIGN_Exit`.
- Source model: `SM_<Category>_<Name>`; e.g. `SM_ENV_Sofa`, `SM_EXT_Cylinder`.
- Material: `MAT_<Name>`; texture: `TEX_<Name>`; sound: `SND_<AMB|SFX>_<Name>`.
- VFX texture: `TEX_VFX_<Name>`.
- Use the existing `FireType` and `ExtinguisherType` names in component fields and asset names. Do not create another enum or abbreviate enum values in code.
- Use readable English names, PascalCase for Unity asset names, no spaces, and avoid ambiguous suffixes like `New`, `Final2`, or `Copy`.
- Keep original downloaded filename and source package in the credit record so imported content can be traced.

## Credits workflow

Before importing any third-party asset, add one row to `Credits/AssetCredits.csv`. Record the exact asset/page URL and the license shown on that specific asset page, not just the marketplace's general license. Save a copy/screenshot of license text when practical. Track attribution wording and any restrictions. Re-check licenses before release because terms and asset pages can change.

Suggested asset naming in the CSV: match the Unity asset name where practical, and include pack name plus original filename in `Asset / Pack / Original file`.
