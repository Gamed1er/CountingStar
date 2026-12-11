# CountingStar — Progress Log (for AI assistants)

Last updated: 2026-12-11. What is built, how to test it, known pitfalls, and what comes next.
Design decisions and their reasons are in `GameDesign.md` (§3a); folder, code and git rules are in `Conventions.md`.
Update this file whenever a feature is finished.

## Status

| Feature | Commit | Tested in Play mode |
|---|---|---|
| Planet, spherical gravity, first-person movement, static Sun/Moon | `414309a` | Yes, developer approved |
| HYG star field, manual observation, save system | `41b409a` | Yes, developer approved |
| Day / twilight / night | `7eb4af5` | **Not yet.** Only checked with edit-mode renders of the sky and ground |

## Code map (`Assets/Scripts/`)

| File | Role |
|---|---|
| `Planet/PlanetGravity` | Static: planet centre, radius, `UpAt`, `GravityAt`, `LatLonAt` |
| `Planet/PlanetSurface` | Generates the icosphere mesh and sizes the collider |
| `Player/PlayerInputHandler` | Reads input, locks the cursor, forwards to Motor and Look |
| `Player/PlayerMotor` | Rigidbody walk, run, jump; keeps the body upright; `SpeedMultiplier` |
| `Player/PlayerLook` | Head yaw, camera pitch; `SensitivityMultiplier` |
| `Sky/CelestialBody` | Places the Sun or Moon around each camera; aims the Sun's light |
| `Sky/SkyOrientation` | Equatorial → world rotation. Identity for now; the time system will drive it |
| `Sky/DayNightCycle` | Sun altitude → `SkyPhase`, sky colours, lighting, sky limiting magnitude |
| `Sky/Sky.shader` | Skybox based on the observer's local up |
| `Sky/Stars/StarCatalog` | Loads the binary catalog (sorted brightest first), names, B−V colour |
| `Sky/Stars/StarField` + `.shader` | Draws all stars in one call; lit state; visibility limits |
| `Sky/Stars/Editor/HygImporter` | Menu **CountingStar > Import HYG Catalog**: CSV → `Data/Stars/hyg_v41.bytes` |
| `Observation/StarObserver` | Aim/zoom, target search, lighting a star, restoring lit stars from the save |
| `Save/SaveData`, `Save/SaveSystem` | JSON save file |
| `UI/Crosshair` | Shows the crosshair while aiming |

`NewMonoBehaviourScript.cs` is an empty Unity default script and is unused.

## Scene: `Assets/Scenes/Planet.unity`
- **Planet**: surface mesh and collider.
- **Sky**: Sun Light, Sun, Moon, Star Field, Day Night Cycle.
- **Player** (spawns at the north pole, Ignore Raycast layer) → Head → Main Camera.
- **HUD** → Crosshair.

## Controls
WASD move, Shift run, Space jump, mouse look, hold right mouse to aim/zoom, left click to light the ringed star. Esc frees the cursor; left click locks it again.

## Testing day and night
- The Sun is fixed at direction (1, 0.3, 0). The spawn point has it about 24° above the apparent horizon, so the game starts in daytime.
- Walk away from the Sun (world −X): sunset after about 85 m, full night about 63 m further.
- Still to check in Play mode: stars appear brightest first as the sky darkens, none can be targeted by day, and how playable the fully dark ground feels.
- To test faster, change the Sun's `Direction` in the Inspector.

## Tuning
- Star size, brightness, unlit look: `Art/Material/StarField.mat`. The developer set unlit brightness to 0.2.
- Star magnitude limit: `StarField` component (2.5).
- Sky, ambient and sunlight colours, sky magnitude limit: gradients and curve on `DayNightCycle`.
- Sky gradient shape and Sun halo: `Art/Material/Sky.mat`.
- Apparent size of the Sun and Moon: `Angular Diameter` on each `CelestialBody`. The real 0.53° is only a few pixels wide.

## Pitfalls
- **Changed defaults don't reach the scene.** Editing a field's default in code does not update components already in the scene, nor does a shader default update an existing material.
- **Global shader colours need manual conversion.** `Shader.SetGlobalColor` gave washed-out colours in this linear-space project; `DayNightCycle` passes `color.linear` through `SetGlobalVector`.
- **`StarField` runs only in Play mode**, so stars are missing from edit-mode views and renders.
- **The skybox cannot use world Y as up**: up differs at every point on the planet.
- **Stars without a HIP number cannot be saved**, so targeting skips them.
- **Unity MCP `RunCommand`**: scripts that delete assets or use `System.Reflection` were rejected. Delete files on disk together with their `.meta`, then refresh.

## Next
No next feature has been chosen; discuss with the developer first. Open work:
- Time system: real UTC → `SkyOrientation.Rotation` and real Sun/Moon positions (Astronomy Engine was the suggestion). Also allows telling dawn from dusk.
- Star card / info UI.
- Naked-eye and telescope magnitude limits.
- Connecting constellations.
- Moonlight, light pollution, flashlight.
- Before shipping: HYG v4.1 is CC BY-SA 4.0. Add the credit and settle the share-alike question (`GameDesign.md` §10).
