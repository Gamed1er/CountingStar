# CountingStar — Game Design Context (for AI assistants)

Last updated: 2026-12-09. Source: design discussion between the developer (林睿瑜 / 遊戲亡) and Claude.
Language note: the developer speaks Traditional Chinese (Taiwan). Reply to them in 繁體中文 unless asked otherwise.

## How to read this file
- **[DECIDED]** = the developer explicitly chose this. Do not change without asking.
- **[SUGGESTED]** = proposed by an AI during discussion, not yet confirmed by the developer. Treat as a reasonable default, but flag it before building on it heavily.
- **[OPEN]** = unresolved question.

---

## 1. One-line pitch
A relaxing 3D stargazing + collection game using the **real night sky** (real star catalog, real Sun/Moon positions, synced to real time). The player walks around a tiny planet, observes stars through telescopes, connects constellations, and unlocks mythology in a museum. Inspired by the "search a haystack for needles" structure of *Find The Needle* (Steam app 5160800): bulk "hay" is processed automatically for income, while rare "needles" are found by hand.

## 2. Pillars
- [DECIDED] Genre feel: relaxing (紓壓) + collection (蒐集). No fail states [SUGGESTED].
- [DECIDED] Real data: real stars from a catalog, include Sun and Moon.
- [DECIDED] Instrument quality gates by magnitude: better instruments reveal fainter stars.
- [DECIDED] Constellations link into stories (mythology) → collection.
- [DECIDED] 3D. The developer will model the observatory.

## 3. Engine / project state
- Unity **6000.3.27f2** (Unity 6.3), **URP 17.3.0**, **Input System 1.20.1**, uGUI.
- Project root: `CountingStar/`. Folder layout, namespaces and git rules: see `ClaudeDocs/Conventions.md`.
- This doc lives in `CountingStar/ClaudeDocs/`.

## 3a. Architecture decisions (2026-12-10)
- [DECIDED] In-game scene: `Assets/Scenes/Planet.unity` (the only scene in Build Settings).
- [DECIDED] Development order: build the framework first (planet, movement, sky, Sun/Moon), then the gameplay (identify stars, click to observe, connect constellations). This replaces the order in §11.
- [DECIDED] Planet radius **200 m** (1 unit = 1 m; circumference ≈ 1257 m), static at the origin, north pole = +Y. Visual mesh = generated icosphere (subdivision 6, `PlanetSurface`); collision = SphereCollider r = 200. No other objects on the planet yet.
- [DECIDED] Gravity: one hard-coded spherical gravity toward the planet centre, 9.81 m/s² (`PlanetGravity` static class). No other planets or systems will exist.
- [DECIDED] Player: first person, Rigidbody (CharacterController can't rotate, so it can't work on a sphere). Walk 4.2 m/s (≈ 5 min per lap), run 7 m/s (Shift), jump (≈ 1.2 m). Keyboard + mouse only; gamepad may be added later as bindings.
  - Body stays upright with a minimal `FromToRotation` each physics step (no flip at the poles). Yaw lives on a child `Head`, pitch on the camera.
- [DECIDED] Celestial sphere is **centred on the rendering camera**: it follows the camera position, and only time rotates it. No parallax anywhere on the planet. Planned implementation: stars drawn in a shader at the far plane, like a skybox.
- [DECIDED] Stars are points generated from a catalog, not a texture. Textures only for non-interactive background (e.g. Milky Way).
  - Catalog: **HYG** (~120k stars) for now; the loader must allow swapping in a bigger catalog later (e.g. Tycho-2).
  - Planned pipeline: HYG CSV (in git-ignored `RawData/`) → editor importer → binary in `Assets/Data/Stars/` → one GraphicsBuffer, one draw call; magnitude limit as a shader parameter; "observed" flags in a separate buffer; picking via a sky grid index, not raycasts.
- [DECIDED] Sun and Moon: `CelestialBody` component, placed at camera + direction × 800 m before each camera renders (far clip = 1000 m, so the planet hides them below the horizon). Currently **static template**: fixed directions, real angular size 0.53° (adjustable). The Sun also aims the directional light.
- [DECIDED] Star rendering (built 2026-12-10): `Sky/Stars/StarField` + `StarField.shader`. Brightness shown by **size and intensity together, compressed** (tunable on `Art/Material/StarField.mat`). Stars fade out over 0.3 mag past the limiting magnitude instead of popping. Current limiting magnitude **2.5** (94 stars; includes all of Orion's belt).
  - Sky orientation is fixed for now (`SkyOrientation.Rotation = identity`: celestial north pole over the planet's north pole, Polaris at the zenith of the spawn point). Verified not mirrored (north up → east on the left).
  - Visibility uses the stricter of two limits: the **equipment limit** (2.5 now; star size/brightness are scaled against it) and the **sky limit** from sky brightness (`StarField.SkyLimitingMagnitude`, set by `DayNightCycle`; light pollution and moonlight will also lower it later). Stars hidden by the sky cannot be targeted, so daytime observation is impossible by construction.
- [DECIDED] Manual observation (built 2026-12-10): hold **right mouse** = zoom (FOV 60° → 15°), move speed ×0.4, mouse sensitivity scales with FOV, crosshair shown; the visible star nearest the centre within 4 % of the FOV is ringed. **Left click** lights it.
  - Unlit stars: grey, brightness ×0.2 (tuned by the developer from 0.6). Lit stars: true colour (from B−V) and full brightness, with a short flash on lighting.
  - No star card/info UI yet (planned later).
- [DECIDED] Save system: one JSON file `save.json` in `Application.persistentDataPath` (`Scripts/Save/`). Currently stores lit stars by **Hipparcos number** (HYG row ids change between versions). Saved on each observation. Stars with no HIP number cannot be targeted (only companions sharing a brighter star's position, e.g. Gl 194B on Capella).
- [DECIDED] Day / twilight / night (built 2026-12-10): no clock of its own. `Sky/DayNightCycle` reads the **Sun's altitude at the camera** and drives everything continuously; a future time system only has to move the Sun.
  - Altitude is measured from the **apparent horizon** (true altitude + horizon dip, ~7.5° at eye height), so sunset = the moment the Sun disappears behind the planet's edge.
  - Real astronomical phase widths (`SkyPhase`): Day > 0°, civil 0 to −6°, nautical −6 to −12°, astronomical −12 to −18°, Night < −18°. 1° ≈ 3.5 m of walking, so sunset → full dark ≈ 63 m ≈ 15 s of walking.
  - Sky: skybox `Sky.shader` (`Art/Material/Sky.mat`) with zenith/horizon colours, a glow band along the horizon towards the Sun and a halo around it; uses the observer's local up, not world Y. Realistic style for now.
  - Drives: sky colours, flat ambient, sunlight colour, Sun disc tint, sky limiting magnitude (−4 by day → 1.5 at −6° → 4.3 at −12° → 6 at −18°). All are Inspector gradients/curves (gradient time 0 = −18°, 0.6 = 0°, 1 = +12°).
  - **Night is fully dark**: ambient is black below −18°, environment reflections are off. Light at night will come only from the Moon, town lights and the player's own light sources (e.g. a flashlight item).
  - Dawn vs. dusk can't be told apart while the Sun is static; with the time system, use the sign of the altitude's change.
- [OPEN] Not done yet: time system (real UTC → sidereal rotation), real Sun/Moon positions (Astronomy Engine), star card UI, naked-eye vs. telescope magnitude limits.
- Note: on a 200 m planet with eye height 1.7 m, the horizon dips ~7.5° below the true horizon. Accepted; day/night phases are measured from this apparent horizon.

## 4. World & time
- [DECIDED] **Time is synced to real-world time** (current UTC date/time drives the sky).
- [DECIDED] **Map = small spherical planet** (Outer Wilds style), circumference ≈ 5 minutes of walking.
- Mapping player position → observer on Earth [SUGGESTED, but follows from the decision]:
  - Planet latitude = Earth latitude → walking south reveals southern constellations (Crux, Centaurus, Magellanic Clouds). This is a natural exploration/progression gate.
  - Planet longitude = longitude offset → Local Sidereal Time = GMST(real UTC) + player_longitude. Walking to the night side lets daytime players stargaze.
  - Important property: on a given date, the night side always faces the anti-Sun region of the sky, so **seasons still gate which constellations are visible**; walking only changes the hour, not the season. Moon phase is global.
- Implementation hint [SUGGESTED]: keep the planet static; rotate the celestial sphere + Sun/Moon around the planet's axis. Requires custom spherical gravity / character controller (Unity NavMesh does not work on spheres).
- [OPEN] With a 5-minute circumference, 1 minute of walking ≈ 72° longitude ≈ 4.8 h of local time; the sky visibly rotates while walking. Verify it doesn't feel disorienting.

## 5. Map elements
- [DECIDED] **Town**: Museum + Shop clustered together. Town lights cause **light pollution** that hides faint stars → tradeoff between supply access and observing quality.
  - **Museum**: records observed stars and their stories.
  - **Shop**: buy equipment.
- [DECIDED] **Observatories**: fixed precision-observing sites, at **high latitudes in the north and in the south** (one each). Building the second one is a mid-game goal. Observatories are for very faint stars; still affected by time of day, but upgrades can make them immune to light pollution.
- [DECIDED] **North & South poles**: landmarks (Polaris overhead at the north pole, sky rotates around it; south celestial pole at the south). Can be collection points.
- [DECIDED] **Portable telescope / camping spots**: observe outside fixed observatories.

## 6. Core interaction
- [DECIDED] **Observe a star**: look through the telescope, put the star at the center of the view, click once → star is observed ("lit").
  - [SUGGESTED] Snap/tolerance: the nearest star within an angular radius of the crosshair gets highlighted before the click; the radius scales with zoom.
  - [SUGGESTED] Unobserved stars show no labels. Difficulty comes from *identifying* the right star (using museum clues and star patterns), not from clicking accurately.
  - [SUGGESTED] Satisfying reveal on observe: zoom-in, star color/glow, a star card (name or catalog ID, magnitude, distance, spectral type) and auto-generated flavor text (e.g. "the light you see left this star 640 years ago").
  - [SUGGESTED, optional] Exposure time: fainter stars require holding longer; upgrades shorten it.
- [DECIDED] **Unlock a constellation by connecting lines** between stars (myths are mostly told per constellation).
  - [SUGGESTED] Member stars must be observed first.
  - [SUGGESTED] Validate as an **unordered edge set** compared with reference constellation lines (e.g. Stellarium sky culture data). Show partial progress (e.g. Orion 5/9).
  - [SUGGESTED] Connect in **naked-eye mode** (telescope FOV ~1° is too small; Orion spans ~20°). Ties into light pollution: in town you can't see all member stars.
  - [SUGGESTED] Also have stories for individual stars / asterisms (Sirius, Polaris, Pleiades, Vega/Altair in Chinese lore) unlocked by telescope observation.
- [DECIDED] **Observed stars render slightly brighter** in the sky permanently, so late game the sky is visibly "full of stars" (滿天星) the player has lit.
  - [SUGGESTED] Make this render-only (a magnitude boost or glow/tint in the shader). Keep gameplay logic (visibility limits, value) on the real catalog magnitude.
  - [OPEN] Can a lit star stay visible even when below the current magnitude limit / under light pollution?

## 7. Game loop
- [DECIDED] Find new star → earn money → buy equipment → find more stars.
- [DECIDED] Stars with stories → museum shows their data and story.
- [DECIDED] **Automatic devices** find stars that have no story.
- [DECIDED] Auto-scanned stars are shown in a UI and recorded in the museum.
- [SUGGESTED] Hay/needle mapping: storyless stars = hay (automated income); story stars = needles (manual only). **Automation must never discover story stars**, so the best moments always belong to the player.
- [SUGGESTED] Story stars' main reward is unlocks (museum exhibits, story text, the clue for the next target), not mainly money. Money comes mostly from automation.
- [SUGGESTED] Museum clue loop: read myth → get a clue (e.g. "three stars in a row at the hunter's waist", or real star-hopping tips like "extend the Big Dipper's pointer stars ×5 to reach Polaris") → search the sky → found → unlock the full story + next clue.
- [SUGGESTED] Value by rarity, not by magnitude (star count roughly ×3 per magnitude, so per-star flat pricing explodes). Tiers: ordinary stars (cheap) < special stars (variable, double, unusual spectral types) < deep-sky objects (nebulae, clusters, galaxies).
- [SUGGESTED] Aggregate the scan UI instead of listing every star, e.g. "Auto-survey done: 342 stars (Orion region), incl. 2 variables, 1 red giant, +1,280". Museum tracks per-region counts and lists only special stars individually. Only a few hundred stars have proper names; the rest are catalog IDs (HIP xxxxx).
- [SUGGESTED] Things to do when the current sky has nothing to find (a real-time-sync problem): collect offline automation income, travel to the night side or the other hemisphere, browse the museum, check a sky-event forecast (meteor showers, new moon = best for faint stars).
- [SUGGESTED] Loop layers:
  - Minutes: follow a clue → find → identify → record.
  - Session: collect income → check forecast → choose a site → observe → museum unlocks.
  - Long term: upgrade instruments → build N/S observatories → unlock the southern sky and Chinese star lore (三垣二十八宿) → completion.

## 8. Equipment upgrade axes [SUGGESTED]
- Aperture → fainter magnitude limit. Reference: city naked eye ~mag 3–4; dark-sky naked eye ~6 (~9,000 stars total); binoculars ~9–10; small telescope ~12–13.
- Filters/tech → resist light pollution and moonlight.
- Mobility → portable telescope, camping spots, faster travel.
- Automation → number, speed and range of auto-survey devices.

## 9. Sun & Moon
- [DECIDED] Include Sun and Moon.
- [SUGGESTED] Moon brightness (phase) raises sky brightness and lowers the visible magnitude limit. Sun position along the ecliptic defines the season (the zodiac constellation behind the Sun is invisible that month). Real sky events (meteor showers, conjunctions) can be timed events.

## 10. Data sources [SUGGESTED — verify licenses before shipping]
- Stars: [DECIDED for now] **HYG Database v4.1** — license verified **CC BY-SA 4.0** (attribution required; the derived `Assets/Data/Stars/hyg_v41.bytes` is under the same license). [OPEN] Credit it in-game and settle share-alike implications before shipping. Re-import: menu *CountingStar > Import HYG Catalog* (needs `RawData/HYG/hygdata_v41.csv` from github.com/astronexus/HYG-Database). Original note: (merged Hipparcos/Yale/Gliese, ~120k stars; has magnitude, B−V color index, distance, proper names).
- Constellation lines: **Stellarium sky cultures** (western, Chinese, etc.).
- Sun/Moon/planets: **Astronomy Engine** (has a C# version, usable in Unity).
- Math: RA/Dec → unit vector on the celestial sphere; Alt/Az from observer latitude + Local Sidereal Time. Star color from B−V. Render ~120k stars as one mesh / instanced points / particles, not GameObjects.

## 11. Prototype plan [SUGGESTED]
Goal: answer "is identifying stars, clicking to observe, and connecting constellations fun?" before building the planet.
1. Load HYG; render the celestial sphere with real brightness and color.
2. Fixed observer (e.g. Taiwan, tonight's real time); no spherical planet yet.
3. Telescope: zoom, magnitude limit, crosshair snap, click to observe, star card; lit stars render brighter.
4. Naked-eye mode: connect lines; only Orion.
5. One museum clue (text only).
Later: time system (sky rotation, Sun/Moon, moonlight) → spherical planet with walking, where the observer lat/lon comes from the player's position.
