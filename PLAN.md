# PLAN.md — Nusantara: Tides of Jagat Raya

> **Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios**
> *Created by Ariana Mischa Fadhila of Syubadubin Studios*

---

## Vision & Architectural Pillars

**Nusantara: Tides of Jagat Raya** is a modern 2D real-time strategy game inspired by *Warcraft II: Tides of Darkness*, built on **.NET 10**, **Avalonia UI**, and **Blitz.Net**. Every kingdom, hero, mythical beast, naval vessel, architectural landmark, and supernatural phenomenon draws directly from Indonesian archipelago history and folklore.

---

## Development Roadmap & Completion Status

### Phase 1 — Solution Foundation & Visual Asset Pipeline ✅
- [x] Analyze `Nusantara-JagatRaya.txt` and `solution-design.md`
- [x] Verify `.NET 10` SDK, `Blitz.Net` 1.0.0, `Blitz.Net.Avalonia` 1.0.0, `Blitz.Net.AI` 1.0.0, `Blitz.Net.Audio` 1.0.0, `Blitz.Net.Audio.OpenAL` 1.0.0
- [x] Create multi-project `.NET 10` solution (`Nusantara.JagatRaya.slnx`) with `Directory.Build.props` & `global.json`
- [x] Generate 29 bespoke 2D art assets with **Rodin MCP (`GenerateImageWithGptImageFlare`)**:
  - Widescreen archipelago dusk key art (`assets/art/keyart-nusantara.png`)
  - 8 Hero & World Boss painted portraits (`assets/art/portraits/*.png`)
  - 4 Transparent Faction Emblems (`assets/art/emblems/*.png`)
  - 16 Transparent 2D oblique RTS Building, Unit, Warship & Mythic Beast sprites (`assets/art/sprites/*.png`)

### Phase 2 — Core RTS Simulation & AI Engine (`Nusantara.Core`) ✅
- [x] Bilingual localization framework (`EN` / `ID`) with live runtime switching
- [x] Complete catalog: 4 Playable Factions + Neutral Mythic, 5 Resources, 12 Buildings, 40 Units/Warships/Heroes/Monsters, 6 Sacred Artifact Pusaka, 7 Campaign Acts, 6 Game Modes, and 4 Expansion dossiers
- [x] Procedural Indonesian Archipelago Map Generator across 7 regional themes with dual Land & Sea `Blitz.Net.Navigation.NavGrid`
- [x] Dynamic **Retakan Jagat Raya** rifts, **Day-Night Cycle**, and **Monsoon Wind** sailing mechanics
- [x] Zero-allocation `SpatialGrid` + time-sliced `Blitz.Net.AI` A* pathfinding supporting 500–1,000 simultaneous units
- [x] Three-state Fog of War, Hero leveling (Lv 1–10), 3-branch Skill Trees, Active Skills (`Q/R/E`), Territory Shrine Conquest, Survival Wave Director, and Batara Kala World Boss fight
- [x] Multi-difficulty RTS AI Commander (`Muda`, `Ksatria`, `Senopati`, `Mahapatih`) + Co-op Allied AI
- [x] JSON Save/Load Chronicle persistence (`SaveLoadSystem`)

### Phase 3 — Blitz.Net 2D Renderer & Procedural Audio (`Nusantara.Rendering`, `Nusantara.Audio`) ✅
- [x] `NusantaraGame` (`Blitz.Net.Game`) with Warcraft II controls, drag-box selection, control groups `Ctrl+1..5`, rally points, and build placement previews
- [x] Viewport-culled archipelago terrain renderer, Y-sorted hybrid sprite/procedural entity renderer, water wakes, construction scaffolding, selection rings, and HP/Mana bars
- [x] Deferred 2D HDR Lighting (`Blitz.Net.Graphics.Lighting.LightingSystem`) for dusk/night torches, Candi braziers, heroes, and Retakan Rifts + zero-alloc particle effects
- [x] Live `160×160` offscreen `MinimapRenderer` with Terrain, Fog of War, Shrines, Pings, and Camera Box
- [x] Procedural Nusantara Audio Engine (`Blitz.Net.Audio` + `OpenAL`) synthesizing Pelog gamelan chimes, Kendang drums, Lantaka cannons, Keris clashes, and ambient gamelan score

### Phase 4 — Avalonia UI/UX War-Room Shell (`Nusantara.Desktop`) ✅
- [x] Custom *Keraton Lontar & Majapahit Brass* Avalonia theme (`App.axaml`)
- [x] Full-bleed Title Screen with Rodin key art, faction crests, EN/ID toggle, and Syubadubin Studios credit plaque
- [x] Interactive 7-Act Campaign Archipelago War Map, Skirmish/Mode Configurator, and 5-Tab Nusantara Codex
- [x] Live Warcraft II-inspired Tactical HUD wrapping `BlitzView`: Top 5-Resource & Weather Ribbon, Interactive Minimap, Selection/Hero Inspector, 3×4 Context Command Card, Skill Tree Modal, Pause/Save Modal, Victory/Defeat Chronicle, and Credits Overlay

### Phase 5 — Verification, Stress Benchmarking, Screenshots & Bilingual Docs ✅
- [x] 9/9 xUnit automated tests passing (0 warnings, 0 errors in Release build)
- [x] Verified 1,000-unit real-time stress benchmark (**15.97 ms/tick** at 30 Hz fixed step)
- [x] Captured 6 crisp 1280×800 live application screenshots in `docs/images/`
- [x] Published complete bilingual documentation (`README.md`, `README.id.md`, `docs/en/*`, `docs/id/*`)

---

### Phase 6 — Complete 4 Expansions & Warcraft II Visual/VFX Overhaul (v2.0) ✅
- [x] **EXP-01 — Rise of Sriwijaya**: Playable `Sriwijaya` faction, Hero *Dapunta Hyang*, *Kapal Api Melayu* (naphtha Fire-Ship), *Kapal Borobudur*, *Laksamana Sriwijaya*, *Kraton Sriwijaya*, Musi River map, and playable **Act VIII**
- [x] **EXP-02 — Kingdom of Borneo**: Playable `KutaiBorneo` faction, Hero *Maharaja Mulawarman*, *Ksatria Yupa Kutai*, *Perahu Mahakam*, *Pawang Sungai*, *Lamin Agung Kutai*, *Yupa Emas* relic, **World Boss Naga Erau**, Mahakam River map, and playable **Act IX**
- [x] **EXP-03 — Eastern Archipelago**: Playable `MalukuTimur` faction, Hero *Sultan Baabullah*, *Kora-Kora Perang*, *Prajurit Asmat*, aerial *Roh Cenderawasih*, *Benteng Rempah Ternate*, Maluku Spice Islands map, and playable **Act X**
- [x] **EXP-04 — Legends of Nusantara**: Cross-era Heroes (**Ken Arok**, **Prabu Hayam Wuruk**, **Sisingamangaraja XII**), *Gajah Dompak* relic, **Lake Toba / Samosir** dual-boss **Act XI**, `LegendsRaid` mode, and full **Interactive Archipelago Map Editor** (`MapEditorView` + `CustomMapStorage` JSON save & 1-click Play-Test)
- [x] **Warcraft II Painterly Graphics, Animation & VFX Overhaul**:
  - `TerrainTileAtlas`: Pre-baked `32×32` pixel-art biomes, 4-frame animated oceans, Edges16 organic shoreline beach/surf auto-tiling, swaying rainforest canopies
  - `EntityRenderer`: Multi-phase breathing/march/wing-flap/ocean-pitch animations, attack lunge & cannon recoil, burning flames on injured buildings, falling/sinking corpse wreckage, oriented flaming arrows, parabolic arcing cannonballs, fire-ship naphtha streams & jagged lightning bolts
  - `EffectsRenderer`: Shockwave rings, curved Keris/Mandau melee slash arcs, 2,048-particle pool, soft-feathered Fog of War, dynamic projectile/explosion 2D HDR lights, camera screen shake, and ambient fireflies
- [x] Generated 16 additional Rodin MCP 2D art assets (45 total assets in `assets/art/`), verified **10/10 xUnit tests**, **8.14 ms/tick** at 1,000 units, and captured 7 updated 1280×800 screenshots!
