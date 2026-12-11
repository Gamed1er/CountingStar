# CountingStar — Project Conventions (for AI assistants)

Last updated: 2026-12-10. Agreed with the developer. Follow these when adding or moving files.
Reply to the developer in 繁體中文 (Taiwan).

## Folder layout
- `Assets/Scripts/` — all C# and shader code, **grouped by feature**. One folder = one major feature, e.g. `UI/`, `Planet/`, `Player/`, `Sky/`.
  - Code that ties the whole game together (a framework that is not one feature) may sit directly in `Assets/Scripts/`.
  - When a feature splits into sub-features and a sub-feature has **more than 3 scripts**, give it its own subfolder, e.g. `UI/SettingMenu/`.
  - Editor-only code goes in an `Editor/` folder **inside its feature**, e.g. `Scripts/Sky/Editor/HygImporter.cs`. (Unity excludes `Editor` folders from builds; editor code anywhere else breaks the build.)
  - Shaders live with the feature that uses them, e.g. the star-field shader in `Scripts/Sky/`.
- `Assets/Art/` — art assets (`Image/`, `Model/`, `Material/`, `Font/`, …).
- `Assets/TextMesh Pro/` — TextMeshPro essentials, imported by Unity; leave it where it is. Its EmojiOne sprites were removed on purpose (extra licence terms).
- `Assets/ThirdParty/` — external source code, one folder per library with its licence file. Do not edit it.
- `Assets/Audio/` — music and sound.
- `Assets/Data/` — generated game data, e.g. `Data/Stars/` for the binary star catalog built from HYG.
- `Assets/Scenes/` — scenes. `Planet.unity` is the in-game world.
- `RawData/` (project root, outside Assets, git-ignored) — large raw source files such as the HYG CSV and the Stellarium name files.
- `ClaudeDocs/` — every document written for or by Claude (design notes, conventions). The root `CLAUDE.md` is only a short pointer here and is git-ignored.
  - `References.md` lists every external source and its licence. Update it whenever data, fonts or packages are added or removed.

## Code
- Namespaces mirror folders under `Assets/Scripts/`, prefixed with `CountingStar`:
  `Scripts/Player/` → `CountingStar.Player`, `Scripts/UI/SettingMenu/` → `CountingStar.UI.SettingMenu`.
- 1 Unity unit = 1 metre.
- Input uses the Input System via `Assets/InputSystem_Actions.inputactions`. Keyboard + mouse only for now; gamepad can be added later as extra bindings, with no code change.

## Moving files
- Always move a file **together with its `.meta`** (or move it inside the Unity Editor). A file moved without its `.meta` gets a new GUID and every scene/prefab reference to it breaks.

## Git
- Remote `origin` = `github.com/Gamed1er/CountingStar`. Solo project: commit and push directly to `main`.
- Never commit `CLAUDE.md`, `RawData/`, or Unity-generated folders (`Library/`, `Temp/`, `Logs/`, `UserSettings/`, …); see `.gitignore`.
- Git does not track empty folders: keep a `.gitkeep` in an empty asset folder that should exist.
