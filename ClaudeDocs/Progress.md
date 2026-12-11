# CountingStar — Progress Log (for AI assistants)

Last updated: 2026-12-12. What is built, how to test it, known pitfalls, and what comes next.
Design decisions and their reasons are in `GameDesign.md` (§3a); folder, code and git rules are in `Conventions.md`.
Update this file whenever a feature is finished.

## Status

| Feature | Commit | Tested in Play mode |
|---|---|---|
| Planet, spherical gravity, first-person movement, static Sun/Moon | `414309a` | Yes, developer approved |
| HYG star field, manual observation, save system | `41b409a` | Yes, developer approved |
| Day / twilight / night | `7eb4af5` | **Not yet.** Only checked with edit-mode renders of the sky and ground |
| Star names (zh-TW + English), star label, discovery and reset messages, F9 reset cheat | uncommitted | Yes, by Claude with simulated input; developer has not tried it yet |
| Time system, real Sun/Moon/planet positions, seven planets, spawn at 24° N 121° E, developer overlay | uncommitted | Yes, by Claude with simulated input; developer has not tried it yet |
| Sky realism: visible = targetable fix, atmospheric extinction and reddening, twinkle (planets steady), HDR glare + Bloom (`SkyRealism.md`) | uncommitted | Numbers and still captures checked by Claude; twinkle not seen (it moves); developer has not tried it yet |

## Code map (`Assets/Scripts/`)

| File | Role |
|---|---|
| `Planet/PlanetGravity` | Static: planet centre, radius, `UpAt`, `GravityAt`, `LatLonAt` |
| `Planet/PlanetSurface` | Generates the icosphere mesh and sizes the collider |
| `Player/PlayerInputHandler` | Reads input, locks the cursor, forwards to Motor and Look |
| `Player/PlayerMotor` | Rigidbody walk, run, jump; keeps the body upright; `SpeedMultiplier` |
| `Player/PlayerLook` | Head yaw, camera pitch; `SensitivityMultiplier` |
| `Planet/LocalFrame` | Static: position from latitude/longitude, north, azimuth, altitude |
| `Sky/GameClock` | Game date and time: 20 min per day, sync with reality, stored in the save |
| `Sky/SkyDriver` | Game time → sky rotation, Sun, Moon, planets (Play mode only) |
| `Sky/SkyPointRenderer` | Draws stars or planets in one call with `StarField.shader`; lit state; twinkle scale |
| `Sky/SkyVisibility` | Magnitude limits + atmosphere (air mass, extinction): the one test for "drawn" and "can be targeted" |
| `Sky/SolarSystem/SkyEphemeris` | Wraps Astronomy Engine: directions, magnitudes, sky rotation |
| `Sky/SolarSystem/PlanetField` | The seven planets as points in the sky |
| `Sky/SolarSystem/PlanetId` | Planet enum and Chinese names |
| `Sky/CelestialBody` | Places the Sun or Moon around each camera; aims the Sun's light |
| `Sky/SkyOrientation` | Equatorial → world rotation, set by `SkyDriver` |
| `Sky/DayNightCycle` | Sun altitude → `SkyPhase`, sky colours, lighting, sky limiting magnitude |
| `Sky/Sky.shader` | Skybox based on the observer's local up |
| `Sky/Stars/StarCatalog` | Loads the binary catalog (sorted brightest first), B−V colour |
| `Sky/Stars/StarNames` | Names by HIP number; decides the title and subtitle shown for a star |
| `Sky/Stars/StarField` + `.shader` | All stars; the visibility limits, which planets share |
| `Sky/Stars/Editor/HygImporter` | Menu **CountingStar > Import HYG Catalog**: CSV → `Data/Stars/hyg_v41.bytes` |
| `Sky/Stars/Editor/StarNameImporter` | Menu **CountingStar > Import Star Names**: HYG + Stellarium → `Data/Stars/star_names.txt` |
| `Observation/StarObserver` | Aim/zoom, target search, lighting a star or planet, restoring them from the save, reset cheat; raises `StarObserved`, `PlanetObserved` and `StarsReset` |
| `Observation/SkyTarget` | What is aimed at: nothing, a star or a planet |
| `DevTools/DevOverlay`, `DevTools/DevUi` | Developer overlay and the code-built widgets it uses |
| `Observation/ObservationHud` | Connects `StarObserver` to the label and messages (on the HUD object) |
| `Save/SaveData`, `Save/SaveSystem` | JSON save file |
| `UI/Crosshair` | Shows the crosshair while aiming |
| `UI/StarLabel` | Text box that follows a direction in the sky |
| `UI/ToastStack` | Short messages that slide in, stack and fade; used for discoveries (bottom right) and system messages (bottom centre) |

`NewMonoBehaviourScript.cs` is an empty Unity default script and is unused.

## Scene: `Assets/Scenes/Planet.unity`
- **Planet**: surface mesh and collider.
- **Sky**: Sun Light, Sun, Moon, Star Field, Day Night Cycle, Game Clock (with `SkyDriver`), Planet Field.
- **Dev Overlay**, **EventSystem** (needed for any clickable UI).
- **Post Processing**: global Volume with `Settings/PlanetVolumeProfile.asset` (Bloom only). The Main Camera has Post Processing on.
- **Player** (spawns at 24° N 121° E facing north, Ignore Raycast layer) → Head → Main Camera.
- **HUD** (`ObservationHud`) → Crosshair, Star Label, Discovery Toasts, System Toasts.

## Controls
WASD move, Shift run, Space jump, mouse look, hold right mouse to aim/zoom, left click to light the ringed star. Esc frees the cursor; left click locks it again.
F9 (Editor and development builds only) un-lights every star and planet, **clears them from the save file**, and sets the game time to now.
F1 (same builds) opens the time panel and frees the cursor; a click outside the panel locks the cursor again and leaves the panel open.

## Testing day and night
- Set the time in the F1 panel (type a number or use −/+), or speed it up. Walking east or west also changes the local time.
- Still to check in Play mode: stars appear brightest first as the sky darkens, none can be targeted by day, and how playable the fully dark ground feels.
- Jump around sunset: sky colours and star visibility must not change.

## Testing planets
- The F1 panel lists every planet's magnitude, distance from the Sun, azimuth, altitude and whether it can be seen; the top-left box shows which way you are looking.
- Example: 2026-12-13 05:00 village time, paused. Venus is at azimuth 115°, altitude 24°; Mars and Jupiter are almost overhead.
- Uranus and Neptune: set the equipment limit to 8.0 in the panel. This is not saved.
- Positions were checked against separately coded JPL orbital elements (2026-12-12): all seven agree within about 0.2 h of right ascension and 0.1 mag.

## Testing the atmosphere (extinction, twinkle, glare)
- Example: 2026-12-13 05:00 village time, paused. Venus (alt ~32° above the apparent horizon) dims only 0.2 mag and glows; Canopus at 4° drops from −0.6 to 2.2 and turns orange; Uranus at 10° goes from 5.6 to 6.7.
- Every star on screen must show the blue target ring when aimed at. Stars fade out **before** the visible limit and are not drawn past it.
- Twinkle: stronger near the horizon; planets must shine steadily. Bright low stars flicker in colour.
- The F1 panel shows 「太低，被大氣遮暗」 for a planet hidden only by the atmosphere.

## Testing star names and messages
Set a night time first (see above), then:
- Aim at a lit star: label beside it, e.g. 「織女一／Vega」 with 「α Lyrae」 below.
- Light an unlit star: 「發現新星星：…」 slides in at the bottom right; several in a row stack upwards.
- F9: every star is un-lit and 「已重製所有星星」 shows at the bottom centre. This wipes the lit stars in the save.
- Still to check on screen: stars with only a designation or only a HIP number. Almost every star within the 2.5 magnitude limit has a name, so only the text logic was checked. Raise the limit on `StarField` to find some.
- Label and message size, colours and durations are set on the components under `HUD`; the developer has not tuned them yet.

## Tuning
- Star size, brightness, unlit look: `Art/Material/StarField.mat`. The developer set unlit brightness to 0.2.
- Star magnitude limit: `StarField` component (2.5). Extinction (0.25 mag per extra air mass) and fade range are there too.
- Glare, reddening and twinkle: `Art/Material/StarField.mat` (Glare and Atmosphere headers). Planet twinkle: `PlanetField` (0 = steady).
- Bloom: `Settings/PlanetVolumeProfile.asset` (threshold 1, intensity 1.5).
- Sky, ambient and sunlight colours, sky magnitude limit: gradients and curve on `DayNightCycle`.
- Sky gradient shape and Sun halo: `Art/Material/Sky.mat`.
- Apparent size of the Sun and Moon: `Angular Diameter` on each `CelestialBody`. The real 0.53° is only a few pixels wide.

## Pitfalls
- **Changed defaults don't reach the scene.** Editing a field's default in code does not update components already in the scene, nor does a shader default update an existing material.
- **Global shader colours need manual conversion.** `Shader.SetGlobalColor` gave washed-out colours in this linear-space project; `DayNightCycle` passes `color.linear` through `SetGlobalVector`.
- **`StarField`, `PlanetField` and `SkyDriver` run only in Play mode**, so stars and planets are missing and the Sun is not where the clock says from edit-mode views and renders.
- **The skybox cannot use world Y as up**: up differs at every point on the planet.
- **Anything driven by the Sun's altitude must use `DayNightCycle.SunAltitude`**, not the camera's height: on this small planet a jump shifts the horizon by over 2°. If the camera's standing height changes, update `Eye Height` on `DayNightCycle` too.
- **Do not create a `CountingStar.Sky.Time` namespace**: it would hide `UnityEngine.Time` in every Sky script.
- **uGUI needs the EventSystem in the scene.** IMGUI (`OnGUI`) gets no input in this project, which uses only the Input System.
- **Stars without a HIP number cannot be saved**, so targeting skips them.
- **The extinction formula exists twice**: `SkyVisibility.cs` (targeting) and `StarField.shader` (drawing). Change both, or stars will again be visible but not targetable.
- **Bright points need room**: HDR points get a bigger quad and an edge window in `StarField.shader`; without them the halo shows a square edge.
- **Unity MCP with the Editor unfocused**: Play mode stays on frame 1. Pause and call `EditorApplication.Step()` to advance. `ExecutionResult.Log` ignores format specifiers such as `{0:F1}`; use string interpolation. `Camera_Capture` does include post-processing.
- **The font asset is dynamic.** `Art/Font/NotoSansTC SDF.asset` gains glyphs whenever new characters are shown in the Editor, so it appears as changed in git. Reset it (Inspector menu > Reset) or discard the change before committing.
- **TextMeshPro's EmojiOne sprites were removed** (separate licence, unused) and the default sprite asset is empty. Re-importing TMP Essentials brings them back; delete them again.
- **Noto Sans TC has no superscripts ⁵–⁹**, so designations use TextMeshPro's `<sup>` tag.
- **Simulating input from MCP while the Editor is unfocused**: queued events are dropped. `InputState.Change(...)` inside `InputSystem.onAfterUpdate` (Dynamic update only) works. Turn the view with `PlayerLook.AddLook`; it overwrites rotations set directly. Back up `save.json` before testing F9.
- **Unity MCP `RunCommand`**: scripts that delete assets or use `System.Reflection` were rejected. Delete files on disk together with their `.meta`, then refresh.

## Next
No next feature has been chosen; discuss with the developer first. Open work:
- Sleep (pick N days later + hour, time-lapse at 1 day per second) and the month/day shown to the player.
- Moon phases; the Moon is always a full disc.
- Main quest: Venus, Mars, Jupiter, Saturn → Uranus → Neptune → Earth inferred. Telescope view with planet discs and rings.
- Star card / info UI (only a name label exists so far).
- Language switching: UI messages are Traditional Chinese only; star names always show Chinese and English together.
- Naked-eye and telescope magnitude limits.
- Connecting constellations.
- Moonlight, light pollution, flashlight.
- Before shipping: HYG v4.1 is CC BY-SA 4.0. Add the credit and settle the share-alike question. Full list of sources, licences and to-dos: `References.md`.
