# CountingStar — Game Design Context (for AI assistants)

Last updated: 2026-12-12 (§1/§7/§8 aligned with §0 on 2026-12-11 Taiwan time). Source: design discussion between the developer (林睿瑜 / 遊戲亡) and Claude.
Language note: the developer speaks Traditional Chinese (Taiwan). Reply to them in 繁體中文 unless asked otherwise.

## How to read this file
- **[DECIDED]** = the developer explicitly chose this. Do not change without asking.
- **[SUGGESTED]** = proposed by an AI during discussion, not yet confirmed by the developer. Treat as a reasonable default, but flag it before building on it heavily.
- **[OPEN]** = unresolved question.

---

## 0. Latest decisions (2026-12-11/12) — these override older sections where they conflict

### 0.1 Time (replaces the real-time-sync decision in §4)
- [DECIDED] Default: **game clock**, one full day = **20 real minutes**.
- [DECIDED] **Sleep** = jump to any chosen target time; the skip plays back at **1 game day per real second** (time-lapse animation). So waiting for a hidden planet costs seconds, not hours.
- [DECIDED] **Start date = the real date on which the player first enters the game.**
- [DECIDED] **"Sync with reality"** is a setting the player toggles in their **room**, at any time. On: game time jumps to the real current time and the planet turns at the real rate. Off: back to the game clock, no restriction.
- [DECIDED] The game date advances one day per game day. Internally the game keeps the **real year** (start = the player's real date, so all ephemeris maths uses real dates and planets never jump). The **year is never shown** to the player: the UI shows month/day only; the player can only tell common vs leap years because the calendar can show **Feb 29**.
  - "Sync with reality" simply sets the internal date-time to the real current time.
- [DECIDED] The sleep UI picks a target as **day + hour** (e.g. "N days later, hour H"), never a year.
- [SUGGESTED] 20-min day ⇒ the sky turns 18°/min; at 15° FOV a star drifts out of view in ~50 s. An **equatorial mount** (auto-tracking) is a natural upgrade.
- Walking still changes local time (longitude = hour); latitude still reveals the southern sky.
- [DECIDED] Player spawn: mid latitude, **24° N, 121° E** (not the pole). The village clock is UTC+8.
- Built 2026-12-12: game clock, sync with reality, and start date. Not built: the sleep UI, and the player-facing date (month/day). The sync toggle exists only in the developer panel.
- F9 (cheat) also sets the game time to the real current time, as on first entering the game.

### 0.2 World & story
- [DECIDED] Worldview = **"the faded sky"**: observing a star = remembering it; unlit stars are grey, lit stars regain their real colour (already how the renderer works).
- [DECIDED] Setting: an unknown small planet on the **opposite side of the Sun from Earth** (historical idea: Counter-Earth / Antichthon, Philolaus). Same star positions as Earth sees. It has terrain, water, ecosystems and an Outer-Wilds-like village.
  - [DECIDED 2026-12-12] **The sky is exactly Earth's sky on the same calendar date**: Sun, stars and planets are computed as seen from Earth. Reason: this planet's calendar is also opposite to Earth's, so the half-orbit offset and the half-year offset cancel out. Do not compute from −Earth.
  - Earth is never drawn. The planet has **its own moon** in the story; for now it follows the real Moon's position. [OPEN] phases (it is drawn as a full disc).
- [DECIDED] Why the villagers don't understand the sky: **A + C**:
  - A — a **great fog** covered the planet for generations; the game opens on the first clear night, when everyone sees the stars.
  - C — because of the fog the village kept **lamps burning all night**; the habit stayed after the fog lifted, so the village is light-polluted.
  - [SUGGESTED] Story beat "熄燈夜" (lights-out night): later the village agrees to dim its lamps; light pollution in town decreases with story progress.
  - [SUGGESTED] B — ancestors once knew the sky (ruins, star-map fragments); myths are "reassembled from ruins". Not yet confirmed.
- [DECIDED] Cast: the player + 2 fellow enthusiasts: a **museum curator** (myth line) and a **science hall** keeper (science line).
- [DECIDED] Myths are not presented as Earth cultures. The curator tells them as in-world stories; each set has a real-culture prototype (e.g. Greek; Chinese star officials 星官) without naming it. [SUGGESTED] different ruins/peoples per hemisphere (north = Greek prototype, south = Chinese prototype), tied to latitude exploration.
- [DECIDED] Two collection lines that cross-cut: **myth** (grouped by sky position/constellation) and **science** (grouped by star type: red giant, white dwarf, variable, double…). Collecting a type unlocks knowledge about it.

### 0.3 Main progression & ending
- [DECIDED] Village legend at the start: "ancient people said there are 5 (wandering) stars". The opening points the player at the bright planets.
- [DECIDED] Main quest = find the **eight planets**. Finishing it completes the game (speedruns can be short). Appeal = real sky observation + the myths around the stars.
  - Venus, Mars, Jupiter, Saturn → unlocks the **Uranus** story → Uranus done → unlocks **Neptune**.
  - [DECIDED] The 8th planet is **Earth, which can never be seen** from the Counter-Earth: the finale is the science companion *inferring* a planet hidden behind the Sun (e.g. from the Sun's wobble).
  - [DECIDED] **Mercury** = separate optional challenge (Steam achievement). Hard: only visible low in twilight.
  - [DECIDED 2026-12-12] The four bright planets can be found **in any order**.
  - Built 2026-12-12: seven planets drawn as points under the same magnitude limits as stars; aim, light, name label, message 發現行星, saved. No quest logic or unlocking yet. Discs, rings and phases wait for the telescope.
  - [SUGGESTED] **Pluto** = not main quest; hidden achievement with a blink-comparator minigame (how it was found in 1930); needs the observatory telescope (~mag 14.5).
  - [SUGGESTED] Uranus (~5.7 mag) looks like an ordinary star; the player realises it moved after a few days. Neptune (~7.8) is found at a position predicted by the science companion (as in history), needs a telescope.
- [RESOLVED by sleep-to-any-time, 2026-12-12] **Planets hidden behind the Sun can block progress**, because the start date follows the player's real date. Rough numbers from the Counter-Earth (2026-12 → 2028-12, elongation thresholds 12–20°): Mars hidden up to ~84 days (from 2027-01-09), Venus up to ~91 days (2028-04), Jupiter/Saturn ~30 days/yr, Uranus/Neptune ~42 days/yr; requiring all of Venus/Mars/Jupiter/Saturn waits 13 game days on average, 85 at worst (any 3 of 4: avg 2, worst 31). No story skip needed: the player sleeps until the planet returns. **These numbers assumed the Counter-Earth position, which is no longer used**; recompute before relying on them. Estimate for Earth's sky, 2026-12 → 2029-12: Mercury 7–23 days at a time (~6 times a year), Venus 4–21 days (3 times), Mars ~78 days from 2028-02-12, Jupiter ~12 days/yr, Saturn ~19 days/yr, Uranus ~44 days/yr. [SUGGESTED] a companion tells the player roughly when it comes back, so they know how far to sleep.
- Planet brightness while visible (rough, computed from the Counter-Earth; nearly the same from Earth): Venus −4.5…−3.9, Jupiter −2.5…−1.7, Mars −2.8…+1.8, Saturn +0.6…+1.2, Mercury −0.6…+2.0, Uranus ~5.7, Neptune ~7.8. ⇒ The starting naked-eye limit (mag 2) already shows all four bright planets; Uranus needs limit ≥ 6; Neptune needs a telescope (≥ 8).

### 0.4 Economy & upgrades
- [DECIDED] After the fog lifts, the **village chief pays money for each target star** observed.
- [DECIDED] **No snowballing, essentially no consumables.** Total money from targets ≈ exactly enough to buy all tech.
  - [SUGGESTED] Give 10–20 % slack so not every target is required; let the player choose upgrade order; money only matters if there is choice.
- [DECIDED] Upgrades: **player** — flashlight (some areas are fully dark at night), eyesight (starts at naked-eye mag 2), telescope; **observatory telescope**.
  - [SUGGESTED] Eyesight upgrades framed as real techniques: dark adaptation, red flashlight (keeps dark adaptation), averted vision (~+1 mag).
- [DECIDED] The **automation** devices (find storyless stars for money) stay, but as a **late-game** feature for players who want to collect **decorations**.
  - [DECIDED] Automation is **post-game**: unlocked after the main quest is finished, so it never affects the main economy.
- [DECIDED] Click feedback must be stronger (developer's playtest: currently feels like a plain clicking game). [SUGGESTED] options discussed, none chosen yet: hold-to-focus, colour flash + diffraction spikes, pitch from B−V, a light mote flying to a collection counter, constellation progress toast ("Orion 3/7"), rarity/type reveal, silhouette slots in a collection book.

---

## 1. One-line pitch
A relaxing 3D stargazing + collection game using the **real night sky** (real star catalog, real Sun/Moon/planet positions). Time runs on a **game clock** (one day = 20 real minutes, sleep to any time), with an optional "sync with reality" toggle in the player's room (§0.1). The player walks around a tiny planet, observes stars by eye and through telescopes, connects constellations, and unlocks mythology in a museum; the village chief pays for target stars, which buys equipment (§0.4). Main quest: find the planets (§0.3). Original inspiration: the "search a haystack for needles" structure of *Find The Needle* (Steam app 5160800); its automated "hay" income survives only as **post-game** automation for decorations (§7a).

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
- [DECIDED] Sun and Moon: `CelestialBody` component, placed at camera + direction × 800 m before each camera renders (far clip = 1000 m, so the planet hides them below the horizon). `SkyDriver` sets their directions from the game time. Real angular size 0.53° (adjustable). The Sun also aims the directional light.
- [DECIDED] Star rendering (built 2026-12-10): `Sky/Stars/StarField` + `StarField.shader`. Brightness shown by **size and intensity together, compressed** (tunable on `Art/Material/StarField.mat`). Stars fade out over the 0.3 mag **before** the visible limit and are not drawn past it, so every star on screen can be targeted (changed 2026-12-12: the fade used to extend past the limit, which made faint stars visible but not targetable). Current limiting magnitude **2.5** (94 stars; includes all of Orion's belt).
  - Sky orientation: `SkyOrientation.Rotation`, set by `SkyDriver` from sidereal time and precession. Verified not mirrored (north up → east on the left).
  - Visibility uses the stricter of two limits: the **equipment limit** (2.5 now; star size/brightness are scaled against it) and the **sky limit** from sky brightness (`StarField.SkyLimitingMagnitude`, set by `DayNightCycle`; equipment better than mag 6 raises it by the same amount, otherwise Neptune could never be seen; light pollution and moonlight will also lower it later). Stars hidden by the sky cannot be targeted, so daytime observation is impossible by construction.
- [DECIDED] Manual observation (built 2026-12-10): hold **right mouse** = zoom (FOV 60° → 15°), move speed ×0.4, mouse sensitivity scales with FOV, crosshair shown; the visible star nearest the centre within 4 % of the FOV is ringed. **Left click** lights it.
  - Unlit stars: grey, brightness ×0.2 (tuned by the developer from 0.6). Lit stars: true colour (from B−V) and full brightness, with a short flash on lighting.
  - No star card/info UI yet (planned later); only the name label below.
- [DECIDED] Star names and messages (built 2026-12-11): languages are Traditional Chinese and English; star names show both together (織女一／Vega). UI messages are Chinese only until a settings menu adds language switching.
  - Label beside an aimed star that is already lit. Title = Chinese and/or English name, else Bayer or Flamsteed designation, else HIP number. Small text = the designation when the title is a name. Bayer is preferred over Flamsteed; a traditional Chinese name counts as a name.
  - Lighting a new star shows 發現新星星 at the bottom right. Unlit stars show no name.
  - Cheat: F9 resets all lit stars including the save, in the Editor and development builds only.
- [DECIDED] Save system: one JSON file `save.json` in `Application.persistentDataPath` (`Scripts/Save/`). Currently stores lit stars by **Hipparcos number** (HYG row ids change between versions). Saved on each observation. Stars with no HIP number cannot be targeted (only companions sharing a brighter star's position, e.g. Gl 194B on Capella).
- [DECIDED] Day / twilight / night (built 2026-12-10): no clock of its own. `Sky/DayNightCycle` reads the **Sun's altitude at the player's place on the planet** and drives everything continuously; a future time system only has to move the Sun.
  - Altitude is measured from the **apparent horizon** (true altitude + horizon dip, ~7.5° at eye height), so sunset = the moment the Sun disappears behind the planet's edge.
  - The dip uses the player's position **projected onto the surface plus a fixed eye height of 1.7 m** (`Eye Height`), not the camera's real height (changed 2026-12-11). Otherwise a jump raises the Sun's altitude by ~2.3° and the sky visibly changes colour. The Sun may still peek over the edge at the top of a jump just after sunset; accepted.
  - Real astronomical phase widths (`SkyPhase`): Day > 0°, civil 0 to −6°, nautical −6 to −12°, astronomical −12 to −18°, Night < −18°. 1° ≈ 3.5 m of walking, so sunset → full dark ≈ 63 m ≈ 15 s of walking.
  - Sky: skybox `Sky.shader` (`Art/Material/Sky.mat`) with zenith/horizon colours, a glow band along the horizon towards the Sun and a halo around it; uses the observer's local up, not world Y. Realistic style for now.
  - Drives: sky colours, flat ambient, sunlight colour, Sun disc tint, sky limiting magnitude (−5 by day, so even Venus is hidden → 1.5 at −6° → 4.3 at −12° → 6 at −18°). All are Inspector gradients/curves (gradient time 0 = −18°, 0.6 = 0°, 1 = +12°).
  - **Night is fully dark**: ambient is black below −18°, environment reflections are off. Light at night will come only from the Moon, town lights and the player's own light sources (e.g. a flashlight item).
  - To tell dawn from dusk, use the sign of the altitude's change.
- [DECIDED 2026-12-12] Atmosphere (`ClaudeDocs/SkyRealism.md`): **extinction** 0.25 mag per extra air mass, measured from the **apparent** horizon (Kasten–Young air mass), applied to both drawing and targeting; reddening near the horizon; **twinkle** slightly exaggerated, stronger low in the sky, **planets do not twinkle** (an identification clue); very bright points output HDR and glow through Bloom.
- [OPEN] Not done yet: star card UI, naked-eye vs. telescope magnitude limits.
- Note: on a 200 m planet with eye height 1.7 m, the horizon dips ~7.5° below the true horizon. Accepted; day/night phases are measured from this apparent horizon.

## 4. World & time
- [SUPERSEDED by §0.1] ~~Time is synced to real-world time~~ — real-time sync is now an optional toggle; default is a 20-min game day.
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
- [DECIDED, updated 2026-12-11] Find target star → the village chief pays → buy equipment → find more stars (§0.4). No automation income during the main game.
- [DECIDED] Stars with stories → museum shows their data and story.
- [SUGGESTED] Story stars' reward is unlocks (museum exhibits, story text, the clue for the next target) plus the chief's payment.
- [SUGGESTED] Museum clue loop: read myth → get a clue (e.g. "three stars in a row at the hunter's waist", or real star-hopping tips like "extend the Big Dipper's pointer stars ×5 to reach Polaris") → search the sky → found → unlock the full story + next clue.
- [SUGGESTED] Value by rarity, not by magnitude (star count roughly ×3 per magnitude, so per-star flat pricing explodes). Tiers: ordinary stars (cheap) < special stars (variable, double, unusual spectral types) < deep-sky objects (nebulae, clusters, galaxies).
- [SUGGESTED] When the current sky has nothing to find: sleep to another time, travel to the other hemisphere, browse the museum, check a sky-event forecast (meteor showers, new moon = best for faint stars).
- [SUGGESTED] Loop layers:
  - Minutes: follow a clue → find → identify → record.
  - Session: collect the chief's payment → check forecast → choose a site and time → observe → museum unlocks.
  - Long term: upgrade instruments → build N/S observatories → unlock the southern sky and Chinese star lore (三垣二十八宿) → completion.

## 7a. Post-game automation
- [DECIDED] **Automatic devices** find stars that have no story; unlocked only after the main quest, never part of the main economy (§0.4). Purpose: collect **decorations**.
- [DECIDED] Auto-scanned stars are shown in a UI and recorded in the museum.
- [SUGGESTED] **Automation must never discover story stars**, so the best moments always belong to the player.
- [SUGGESTED] Aggregate the scan UI instead of listing every star, e.g. "Auto-survey done: 342 stars (Orion region), incl. 2 variables, 1 red giant". Museum tracks per-region counts and lists only special stars individually. Only a few hundred stars have proper names; the rest are catalog IDs (HIP xxxxx).

## 8. Equipment upgrade axes [SUGGESTED]
- Aperture → fainter magnitude limit. Reference: city naked eye ~mag 3–4; dark-sky naked eye ~6 (~9,000 stars total); binoculars ~9–10; small telescope ~12–13.
- Filters/tech → resist light pollution and moonlight.
- Mobility → portable telescope, camping spots, faster travel.
- Automation (post-game only, §7a) → number, speed and range of auto-survey devices.

## 9. Sun & Moon
- [DECIDED] Include Sun and Moon.
- [SUGGESTED] Moon brightness (phase) raises sky brightness and lowers the visible magnitude limit. Sun position along the ecliptic defines the season (the zodiac constellation behind the Sun is invisible that month). Real sky events (meteor showers, conjunctions) can be timed events.

## 10. Data sources [SUGGESTED — verify licenses before shipping]
- Stars: [DECIDED for now] **HYG Database v4.1** — license verified **CC BY-SA 4.0** (attribution required; the derived `Assets/Data/Stars/hyg_v41.bytes` is under the same license). [OPEN] Credit it in-game and settle share-alike implications before shipping. Re-import: menu *CountingStar > Import HYG Catalog* (needs `RawData/HYG/hygdata_v41.csv` from github.com/astronexus/HYG-Database). Original note: (merged Hipparcos/Yale/Gliese, ~120k stars; has magnitude, B−V color index, distance, proper names).
- Chinese star names: **Stellarium Chinese sky culture** (CC BY-SA). All sources and licences in use: `References.md`.
- Constellation lines: **Stellarium sky cultures** (western, Chinese, etc.); lines are lists of HIP numbers.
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
