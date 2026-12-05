# Architecture & Performance Engineering — Nusantara: Tides of Jagat Raya

> **Created by Ariana Mischa Fadhila of Syubadubin Studios** · [Baca dalam Bahasa Indonesia](../id/arsitektur.md)

---

## Solution Topology

```
Nusantara.JagatRaya.slnx
├── src/
│   ├── Nusantara.Core        # Pure .NET 10 simulation engine, catalog, map generator, AI, JSON Save/Load
│   ├── Nusantara.Audio       # Procedural Gamelan & combat audio via Blitz.Net.Audio + OpenAL Soft
│   ├── Nusantara.Rendering   # Blitz.Net 2D Game renderer, LightingSystem, Particles, Minimap, RTS Input
│   └── Nusantara.Desktop     # Avalonia UI 11.3 royal desktop shell embedding BlitzView
└── tests/
    └── Nusantara.Tests       # xUnit verification suite & 1,000-unit real-time stress benchmark
```

### Dependency Flow

```mermaid
flowchart LR
    Desktop["Nusantara.Desktop (Avalonia UI + BlitzView)"] --> Rendering["Nusantara.Rendering (Blitz.Net Game)"]
    Desktop --> Core["Nusantara.Core (Simulation + AI + Blitz.Net.AI)"]
    Rendering --> Core
    Rendering --> Audio["Nusantara.Audio (Blitz.Net.Audio + OpenAL)"]
    Audio --> Core
```

---

## High-Throughput 500–1,000 Unit Engine Design

1. **Zero-Allocation Spatial Hashing (`SpatialGrid`)**
   - Every simulation tick (`30 Hz` fixed step), all living units are indexed into a flat linked-list spatial grid (`cellSize = 96px`) backed by pre-allocated `int[]` head/next arrays.
   - Radius queries for combat targeting, boid separation, splash damage, and hero AoE abilities write into `stackalloc Span<int>` buffers with **zero heap allocation**.
2. **Dual-Domain Time-Sliced Pathfinding (`PathfindingManager`)**
   - `ArchipelagoMap` maintains independent `LandNav` and `SeaNav` (`Blitz.Net.Navigation.NavGrid`) grids so infantry walk across islands and shallow fords while *Kapal Jong Majapahit* and *Kraken Nusantara* navigate deep sea straits.
   - Straight-line paths bypass A* completely via `PathSmoother.HasLineOfSight`; complex island/strait routes use `Blitz.Net.AI.Navigation.AStarPathfinder` with a bounded per-tick solve budget (`MaxSolvesPerTick = 16`), preventing frame spikes even when hundreds of units receive simultaneous orders.
3. **Viewport-Culled Multithreaded Rendering (`Blitz.Net.SpriteBatch`)**
   - `TerrainRenderer` and `EntityRenderer` strictly cull tiles, resource nodes, buildings, units, and particles against `Camera2D.VisibleBounds`.
   - `SpriteBatch.End()` splits rasterization into parallel horizontal bands across CPU cores.
   - During bright daylight, `EffectsRenderer` skips the HDR lightmap pass automatically; during dusk, mystic night, or Rift mist, `Blitz.Net.Graphics.Lighting.LightingSystem` illuminates torches, Candi braziers, heroes, and Jagat Raya Rifts at `Downscale = 3`.
4. **Decoupled Avalonia + BlitzView Synchronization**
   - `GameHudView` hosts `BlitzView` at native `PixelScale = 1` (`ScaleMode.Resize`).
   - HUD counters and command cards throttle updates to every 6th frame and rebuild command card controls only when the selection signature changes, keeping UI thread overhead negligible.

### Verified Benchmark (`Release`, `.NET 10`)

| Benchmark | Result | Real-Time Budget |
|---|---|---|
| 1,000 simultaneous active units fighting & pathing | **15.97 ms / sim tick** | 33.3 ms (30 Hz fixed step) |
| Daylight Stronghold + HUD live rendering (1280×720) | **~100 FPS** | 16.6 ms (60 FPS) |
| Nighttime HDR 2D Lighting + Batara Kala + particles | **~45–60 FPS** | Software multithreaded rasterizer |
