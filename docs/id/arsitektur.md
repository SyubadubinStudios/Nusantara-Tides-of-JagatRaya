# Arsitektur & Optimasi Performa — Nusantara: Tides of Jagat Raya

> **Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios** · [Read in English](../en/architecture.md)

---

## Struktur Solusi (.NET 10)

```
Nusantara.JagatRaya.slnx
├── src/
│   ├── Nusantara.Core        # Engine simulasi murni, katalog data, generator peta, AI, Save/Load JSON
│   ├── Nusantara.Audio       # Sintesis Gamelan Pelog & SFX perang via Blitz.Net.Audio + OpenAL Soft
│   ├── Nusantara.Rendering   # Renderer 2D Blitz.Net, LightingSystem, Partikel, Minimap, Kontrol RTS
│   └── Nusantara.Desktop     # Antarmuka desktop Avalonia UI 11.3 membungkus kontrol BlitzView
└── tests/
    └── Nusantara.Tests       # Suite xUnit & benchmark stres 1.000 unit real-time
```

### Aliran Dependensi

```mermaid
flowchart LR
    Desktop["Nusantara.Desktop (Avalonia UI + BlitzView)"] --> Rendering["Nusantara.Rendering (Blitz.Net Game)"]
    Desktop --> Core["Nusantara.Core (Simulasi + AI + Blitz.Net.AI)"]
    Rendering --> Core
    Rendering --> Audio["Nusantara.Audio (Blitz.Net.Audio + OpenAL)"]
    Audio --> Core
```

---

## Desain Engine Berperforma Tinggi (500–1.000 Unit)

1. **Spatial Hashing Bebas Alokasi (`SpatialGrid`)**
   - Setiap tick simulasi tetap (`30 Hz`), seluruh unit yang hidup dipetakan ke grid spasial (`96px`) berbasis array datar (`int[] _heads`, `int[] _next`).
   - Pencarian target tempur, pemisahan kerumunan (*boid separation*), kerusakan area (*splash*), dan jurus Pahlawan menulis hasil ke `stackalloc Span<int>` tanpa membebani Garbage Collector.
2. **Pathfinding Darat & Laut Terpisah (`PathfindingManager`)**
   - `ArchipelagoMap` membangun dua `Blitz.Net.Navigation.NavGrid` terpisah (`LandNav` untuk pasukan darat dan `SeaNav` untuk armada laut).
   - Rute garis lurus melewati A* melalui `PathSmoother.HasLineOfSight`, sementara rute kompleks melintasi selat dan pulau diselesaikan dengan `AStarPathfinder` menggunakan kuota per-tick (`MaxSolvesPerTick = 16`) agar FPS tetap mulus saat ratusan pasukan diperintahkan serentak.
3. **Rendering Multithread dengan Viewport Culling (`Blitz.Net.SpriteBatch`)**
   - `TerrainRenderer` dan `EntityRenderer` hanya menggambar ubin, bangunan, unit, dan partikel yang masuk dalam `Camera2D.VisibleBounds`.
   - `SpriteBatch.End()` merasterisasi frame secara paralel di banyak core CPU.
   - Pencahayaan 2D HDR (`LightingSystem`) aktif otomatis saat senja, malam, atau kabut Retakan Jagat Raya sehingga obor *Pendopo*, api *Candi Penjaga*, aura Pahlawan, dan pusaran *Retakan* berpendar dramatis.
4. **Sinkronisasi Efisien Avalonia UI + BlitzView**
   - `GameHudView` menyematkan `BlitzView` pada resolusi native (`ScaleMode.Resize`, `PixelScale = 1`).
   - Pembaruan HUD ditahan tiap 6 frame dan kartu perintah hanya dibangun ulang ketika komposisi seleksi berubah.

### Hasil Benchmark Terverifikasi (`Release`, `.NET 10`)

| Pengujian | Hasil | Anggaran Waktu Real-Time |
|---|---|---|
| Simulasi tempur & pathfinding 1.000 unit bersamaan | **15,97 ms / tick** | 33,3 ms (30 Hz fixed step) |
| Render markas siang hari + HUD penuh (1280×720) | **~100 FPS** | 16,6 ms (60 FPS) |
| Render malam dengan 2D HDR Lighting + Batara Kala | **~45–60 FPS** | Software rasterizer paralel |
