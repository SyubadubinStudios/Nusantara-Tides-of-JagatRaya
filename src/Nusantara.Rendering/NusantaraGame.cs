using System.Numerics;
using Blitz.Net;
using Blitz.Net.Graphics;
using Blitz.Net.Input;
using Blitz.Net.Mathematics;
using Nusantara.Audio;
using Nusantara.Core.Data;
using Nusantara.Core.Simulation;
using Nusantara.Core.World;

namespace Nusantara.Rendering;

public enum CommandCursorMode : byte
{
    Normal = 0,
    AttackMove = 1,
    Patrol = 2,
    BuildPlacement = 3
}

/// <summary>
/// Live Blitz.Net 2D Game host for Nusantara: Tides of Jagat Raya.
/// Embeds inside Avalonia's BlitzView control at native resolution, managing RTS camera,
/// Warcraft II-style selection/orders, control groups, 2D lighting, particles, audio, and minimap.
/// </summary>
public sealed class NusantaraGame : Game
{
    public RtsWorld World { get; private set; }
    public SpriteAtlasLoader Sprites { get; }
    public TerrainRenderer Terrain { get; } = new();
    public EntityRenderer Entities { get; } = new();
    public EffectsRenderer Effects { get; } = new();
    public MinimapRenderer Minimap { get; } = new();
    public NusantaraAudioEngine Audio { get; }

    public CommandCursorMode CursorMode { get; private set; } = CommandCursorMode.Normal;
    public BuildingTypeId PendingBuildType { get; private set; }
    public bool ShowDebugStats { get; set; }

    // Selection & Drag-Box
    private bool _isDragging;
    private Vector2 _dragStartScreen;
    private Vector2 _dragCurrentScreen;
    private float _lastClickTime;
    private UnitTypeId? _lastClickedUnitType;

    // Warcraft II Control Groups (Ctrl+1..5, recall 1..5)
    private readonly List<int>[] _controlGroups = new List<int>[6];

    // Right-click ground marker pulse
    private Vector2 _orderMarkerPos;
    private Color _orderMarkerColor;
    private float _orderMarkerTimer;

    // Middle-mouse drag pan
    private bool _isPanning;
    private Vector2 _panLastScreen;

    public List<Unit> SelectedUnits { get; } = new(64);
    public Building? SelectedBuilding { get; private set; }
    public Unit? PrimarySelectedHero => SelectedUnits.FirstOrDefault(u => u.Alive && u.IsHero);

    public NusantaraGame(RtsWorld world, bool enableAudio = true, int width = 1280, int height = 720, string? assetsRoot = null)
        : base(new GameSettings
        {
            Title = "Nusantara: Tides of Jagat Raya — Syubadubin Studios",
            Width = width,
            Height = height,
            FixedUpdateHz = 30,
            MaxFixedStepsPerFrame = 4,
            ClearColor = new Color(10, 12, 16)
        })
    {
        World = world;
        Sprites = new SpriteAtlasLoader(assetsRoot);
        Audio = new NusantaraAudioEngine(enableAudio);
        for (int i = 0; i < _controlGroups.Length; i++) _controlGroups[i] = [];

        ConfigureCameraForWorld();
        RefreshSelectionCache();
        Minimap.Update(World, Camera, 0f, force: true);
    }

    public void LoadWorld(RtsWorld newWorld)
    {
        World = newWorld;
        CursorMode = CommandCursorMode.Normal;
        SelectedUnits.Clear();
        SelectedBuilding = null;
        for (int i = 0; i < _controlGroups.Length; i++) _controlGroups[i].Clear();
        ConfigureCameraForWorld();
        RefreshSelectionCache();
        Minimap.Update(World, Camera, 0f, force: true);
    }

    private void ConfigureCameraForWorld()
    {
        Camera.Zoom = 1.0f;
        Camera.PixelSnap = true;
        Camera.Limits = new Rect(0, 0, World.Map.WorldWidth, World.Map.WorldHeight);
        Camera.Position = World.Map.PlayerSpawns.Count > 0
            ? World.Map.PlayerSpawns[0]
            : new Vector2(World.Map.WorldWidth * 0.5f, World.Map.WorldHeight * 0.5f);
        Camera.ClampToLimits();
    }

    protected override void FixedUpdate(in GameTime time)
    {
        World.Step(time.Delta);
        Effects.ConsumeVfx(World);

        if (World.PendingCameraShake > 0.1f)
        {
            Camera.Shake(World.PendingCameraShake, 0.35f);
            World.PendingCameraShake = 0f;
        }

        while (World.PendingAudio.Count > 0)
            Audio.PlayCue(World.PendingAudio.Dequeue(), Camera.Position);
    }

    protected override void Update(in GameTime time)
    {
        float dt = time.Delta;
        Audio.Update(dt);
        Effects.Update(dt);

        if (_orderMarkerTimer > 0f)
            _orderMarkerTimer = MathF.Max(0f, _orderMarkerTimer - dt);

        HandleCameraInput(dt);
        HandleHotkeys();
        HandleMouseInput();
        RefreshSelectionCache();
        Minimap.Update(World, Camera, (float)TotalTime);
    }

    protected override void Draw(in GameTime time)
    {
        Framebuffer.Clear(Settings.ClearColor);

        var view = Camera.GetViewMatrix();
        var visible = Camera.VisibleBounds;
        float t = (float)TotalTime;

        // Pass 1: Seamless Splatted Archipelago Terrain, Rodin Doodads & Ground Scorch/Rain Decals
        Batch.Begin(Framebuffer, view, BlendMode.Alpha, SpriteSortMode.Deferred);
        Terrain.Draw(Batch, World, visible, t, Sprites);
        Effects.DrawGroundDecals(Batch, World, visible, t);
        Batch.End();

        // Pass 2: Y-Sorted Buildings, Units, Warships, Heroes, Projectiles, Spell Pillars & Particles
        Batch.Begin(Framebuffer, view, BlendMode.Alpha, SpriteSortMode.BackToFront);
        Entities.Draw(Batch, World, visible, t, Sprites);
        Effects.DrawParticles(Batch, visible, t, Sprites);
        DrawWorldOverlays(t);
        Batch.End();

        // Pass 3: Fog of War Shroud
        Batch.Begin(Framebuffer, view, BlendMode.Alpha, SpriteSortMode.Deferred);
        Effects.DrawFogOfWar(Batch, World, visible);
        Batch.End();

        // Pass 4: Blitz.Net Deferred 2D HDR Lighting (Candi Obelisks, Torches, Spell Pillars & Rifts)
        Effects.ApplyDynamicLighting(Framebuffer, Camera, World, t, Terrain.TorchPositions);

        // Pass 5: Screen-Space Weather, Drag Selection Box & Optional Perf Overlay
        Batch.Begin(Framebuffer);
        Effects.DrawWeatherOverlay(Batch, World, Width, Height, t);
        if (_isDragging && Vector2.Distance(_dragStartScreen, _dragCurrentScreen) > 6f)
        {
            var r = Rect.FromMinMax(Vector2.Min(_dragStartScreen, _dragCurrentScreen), Vector2.Max(_dragStartScreen, _dragCurrentScreen));
            Batch.FillRect(r, new Color(92, 232, 152, 42));
            Batch.DrawRect(r, new Color(242, 206, 98, 225), 1.5f);
        }
        Batch.End();

        if (ShowDebugStats) DrawDebugOverlay();
    }

    private void DrawWorldOverlays(float time)
    {
        // Right-click order confirmation ripple
        if (_orderMarkerTimer > 0f)
        {
            float k = _orderMarkerTimer / 0.55f;
            float r = 6f + (1f - k) * 20f;
            Batch.DrawCircle(_orderMarkerPos, r, _orderMarkerColor.WithAlpha((byte)(k * 235)), 2f, 0.99f);
        }

        // Building placement ghost preview
        if (CursorMode == CommandCursorMode.BuildPlacement)
        {
            var def = GameCatalog.Buildings[PendingBuildType];
            Vector2 worldMouse = Camera.ScreenToWorld(Input.MousePosition);
            var tile = World.Map.WorldToTile(worldMouse);
            int tx = tile.X - def.FootprintTiles / 2;
            int ty = tile.Y - def.FootprintTiles / 2;
            bool valid = World.Map.CanPlaceBuilding(tx, ty, def.FootprintTiles, def.RequiresCoast)
                         && World.HumanPlayer.Resources.CanAfford(def.Cost);

            int ts = ArchipelagoMap.TileSize;
            var rect = new Rect(tx * ts, ty * ts, def.FootprintTiles * ts, def.FootprintTiles * ts);
            Color tint = valid ? new Color(76, 238, 138, 120) : new Color(242, 68, 62, 135);
            Batch.FillRect(rect, tint, 0.99f);
            Batch.DrawRect(rect, valid ? new Color(138, 255, 178) : new Color(255, 110, 102), 2f, 0.992f);

            if (Sprites.TryGet(def.SpriteKey, out var tex))
                Batch.Draw(new TextureRegion(tex), rect, valid ? new Color(210, 255, 220, 185) : new Color(255, 150, 150, 165), 0.991f);
        }
    }

    // ------------------------------------------------------------------ Camera & Controls

    private void HandleCameraInput(float dt)
    {
        float panSpeed = 540f / Camera.Zoom;
        Vector2 move = Vector2.Zero;
        if (Input.IsDown(Keys.W) || Input.IsDown(Keys.Up)) move.Y -= 1f;
        if (Input.IsDown(Keys.S) || Input.IsDown(Keys.Down)) move.Y += 1f;
        if (Input.IsDown(Keys.A) || Input.IsDown(Keys.Left)) move.X -= 1f;
        if (Input.IsDown(Keys.D) || Input.IsDown(Keys.Right)) move.X += 1f;

        if (move.LengthSquared() > 0.01f)
            Camera.Position += Vector2.Normalize(move) * panSpeed * dt;

        // Middle-mouse drag pan
        if (Input.IsPressed(MouseButton.Middle))
        {
            _isPanning = true;
            _panLastScreen = Input.MousePosition;
        }
        else if (Input.IsReleased(MouseButton.Middle))
        {
            _isPanning = false;
        }
        if (_isPanning && Input.IsDown(MouseButton.Middle))
        {
            Vector2 delta = Input.MousePosition - _panLastScreen;
            _panLastScreen = Input.MousePosition;
            Camera.Position -= delta / Camera.Zoom;
        }

        // Scroll Wheel Zoom
        if (MathF.Abs(Input.WheelDelta) > 0.01f)
        {
            float factor = Input.WheelDelta > 0 ? 1.12f : 1f / 1.12f;
            Camera.Zoom = Math.Clamp(Camera.Zoom * factor, 0.58f, 1.75f);
        }

        Camera.ClampToLimits();
    }

    private void HandleHotkeys()
    {
        if (Input.IsPressed(Keys.Escape))
            CursorMode = CommandCursorMode.Normal;

        if (Input.IsPressed(Keys.F3))
            ShowDebugStats = !ShowDebugStats;

        if (Input.IsPressed(Keys.Space))
            CenterOnHomeBase();

        if (Input.IsPressed(Keys.F1))
            CenterOnHero();

        // Tactical Order Hotkeys
        if (SelectedUnits.Count > 0)
        {
            if (Input.IsPressed(Keys.A) && !Input.IsDown(Keys.LeftControl))
                CursorMode = CommandCursorMode.AttackMove;
            if (Input.IsPressed(Keys.P))
                CursorMode = CommandCursorMode.Patrol;
            if (Input.IsPressed(Keys.H))
                IssueHoldToSelected();
            if (Input.IsPressed(Keys.X))
                IssueStopToSelected();

            // Hero Active Skills Q / W / E
            if (PrimarySelectedHero is { } hero)
            {
                Vector2 aim = Camera.ScreenToWorld(Input.MousePosition);
                if (Input.IsPressed(Keys.Q)) World.CastHeroSkill(hero, 0, aim);
                if (Input.IsPressed(Keys.E)) World.CastHeroSkill(hero, 2, aim);
                if (Input.IsPressed(Keys.R)) World.CastHeroSkill(hero, 1, aim);
            }
        }

        // Control Groups 1..5
        Keys[] numKeys = [Keys.D1, Keys.D2, Keys.D3, Keys.D4, Keys.D5];
        bool ctrl = Input.IsDown(Keys.LeftControl) || Input.IsDown(Keys.RightControl);
        for (int i = 0; i < numKeys.Length; i++)
        {
            if (!Input.IsPressed(numKeys[i])) continue;
            if (ctrl)
            {
                _controlGroups[i].Clear();
                foreach (var u in SelectedUnits) _controlGroups[i].Add(u.Id);
            }
            else if (_controlGroups[i].Count > 0)
            {
                ClearSelection();
                Vector2 centroid = Vector2.Zero;
                int count = 0;
                foreach (int id in _controlGroups[i])
                {
                    if (World.FindUnit(id) is { Alive: true } u && u.PlayerId == World.HumanPlayerId)
                    {
                        u.Selected = true;
                        centroid += u.Position;
                        count++;
                    }
                }
                if (count > 0)
                {
                    Camera.Position = centroid / count;
                    Camera.ClampToLimits();
                }
            }
        }
    }

    private void HandleMouseInput()
    {
        Vector2 screen = Input.MousePosition;
        Vector2 worldPos = Camera.ScreenToWorld(screen);

        // Left Mouse Button
        if (Input.IsPressed(MouseButton.Left))
        {
            if (CursorMode == CommandCursorMode.BuildPlacement)
            {
                var def = GameCatalog.Buildings[PendingBuildType];
                var tile = World.Map.WorldToTile(worldPos);
                int tx = tile.X - def.FootprintTiles / 2;
                int ty = tile.Y - def.FootprintTiles / 2;
                var worker = SelectedUnits.FirstOrDefault(u => u.Def.Role == UnitRole.Worker);
                if (World.TryPlaceBuilding(World.HumanPlayerId, PendingBuildType, tx, ty, worker) != null)
                {
                    Audio.PlayCue(new AudioCue(AudioCueKind.MoveOrder, worldPos), Camera.Position);
                    CursorMode = CommandCursorMode.Normal;
                }
                return;
            }

            if (CursorMode == CommandCursorMode.AttackMove)
            {
                IssueAttackMoveToSelected(worldPos);
                CursorMode = CommandCursorMode.Normal;
                return;
            }

            if (CursorMode == CommandCursorMode.Patrol)
            {
                IssuePatrolToSelected(worldPos);
                CursorMode = CommandCursorMode.Normal;
                return;
            }

            _isDragging = true;
            _dragStartScreen = screen;
            _dragCurrentScreen = screen;
        }

        if (_isDragging)
        {
            _dragCurrentScreen = screen;
            if (Input.IsReleased(MouseButton.Left))
            {
                _isDragging = false;
                bool shift = Input.IsDown(Keys.LeftShift) || Input.IsDown(Keys.RightShift);
                if (Vector2.Distance(_dragStartScreen, _dragCurrentScreen) > 8f)
                    SelectBox(_dragStartScreen, _dragCurrentScreen, shift);
                else
                    SelectAtPoint(worldPos, shift);
            }
        }

        // Right Mouse Button (Smart Context RTS Command!)
        if (Input.IsPressed(MouseButton.Right))
        {
            if (CursorMode != CommandCursorMode.Normal)
            {
                CursorMode = CommandCursorMode.Normal;
                return;
            }
            IssueContextRightClick(worldPos);
        }
    }

    private void SelectBox(Vector2 sA, Vector2 sB, bool additive)
    {
        Vector2 wA = Camera.ScreenToWorld(Vector2.Min(sA, sB));
        Vector2 wB = Camera.ScreenToWorld(Vector2.Max(sA, sB));
        var box = Rect.FromMinMax(wA, wB);

        if (!additive) ClearSelection();

        int picked = 0;
        for (int i = 0; i < World.Units.Count; i++)
        {
            var u = World.Units[i];
            if (!u.Alive || u.PlayerId != World.HumanPlayerId) continue;
            if (box.Contains(u.Position))
            {
                u.Selected = true;
                picked++;
            }
        }
        if (picked > 0)
            Audio.PlayCue(new AudioCue(AudioCueKind.Select, Camera.Position), Camera.Position);
    }

    private void SelectAtPoint(Vector2 worldPos, bool additive)
    {
        if (!additive) ClearSelection();

        // Check friendly units first
        Unit? hitUnit = null;
        float bestD = 32f * 32f;
        for (int i = 0; i < World.Units.Count; i++)
        {
            var u = World.Units[i];
            if (!u.Alive || u.PlayerId != World.HumanPlayerId) continue;
            float d = Vector2.DistanceSquared(worldPos, u.Position);
            float r = MathF.Max(22f, u.Def.Radius + 10f);
            if (d <= r * r && d < bestD) { bestD = d; hitUnit = u; }
        }

        if (hitUnit != null)
        {
            float now = (float)TotalTime;
            bool doubleClick = (now - _lastClickTime < 0.35f) && _lastClickedUnitType == hitUnit.TypeId;
            _lastClickTime = now;
            _lastClickedUnitType = hitUnit.TypeId;

            if (doubleClick)
            {
                var vis = Camera.VisibleBounds;
                for (int i = 0; i < World.Units.Count; i++)
                {
                    var u = World.Units[i];
                    if (u.Alive && u.PlayerId == World.HumanPlayerId && u.TypeId == hitUnit.TypeId && vis.Contains(u.Position))
                        u.Selected = true;
                }
            }
            else
            {
                hitUnit.Selected = true;
            }
            Audio.PlayCue(new AudioCue(AudioCueKind.Select, hitUnit.Position), Camera.Position);
            return;
        }

        // Check friendly buildings
        for (int i = 0; i < World.Buildings.Count; i++)
        {
            var b = World.Buildings[i];
            if (!b.Alive || b.PlayerId != World.HumanPlayerId) continue;
            float half = b.Def.FootprintTiles * ArchipelagoMap.TileSize * 0.58f;
            if (MathF.Abs(worldPos.X - b.Position.X) <= half && MathF.Abs(worldPos.Y - b.Position.Y) <= half)
            {
                b.Selected = true;
                Audio.PlayCue(new AudioCue(AudioCueKind.Select, b.Position), Camera.Position);
                return;
            }
        }
    }

    private void IssueContextRightClick(Vector2 worldPos)
    {
        if (SelectedBuilding != null && SelectedUnits.Count == 0)
        {
            SelectedBuilding.RallyPoint = World.Map.ClampWorld(worldPos);
            ShowOrderMarker(worldPos, new Color(252, 214, 86));
            Audio.PlayCue(new AudioCue(AudioCueKind.MoveOrder, worldPos), Camera.Position);
            return;
        }

        if (SelectedUnits.Count == 0) return;

        // 1. Right-click Enemy Unit -> Attack
        for (int i = 0; i < World.Units.Count; i++)
        {
            var foe = World.Units[i];
            if (!foe.Alive || !World.AreEnemies(World.HumanPlayerId, foe.PlayerId)) continue;
            float r = MathF.Max(26f, foe.Def.Radius + 12f);
            if (Vector2.DistanceSquared(worldPos, foe.Position) <= r * r)
            {
                foreach (var u in SelectedUnits) World.IssueAttackUnit(u, foe);
                ShowOrderMarker(foe.Position, new Color(248, 76, 62));
                Audio.PlayCue(new AudioCue(AudioCueKind.AttackOrder, foe.Position), Camera.Position);
                return;
            }
        }

        // 2. Right-click Enemy Building -> Attack
        for (int i = 0; i < World.Buildings.Count; i++)
        {
            var fb = World.Buildings[i];
            if (!fb.Alive || !World.AreEnemies(World.HumanPlayerId, fb.PlayerId)) continue;
            float half = fb.Def.FootprintTiles * ArchipelagoMap.TileSize * 0.6f;
            if (MathF.Abs(worldPos.X - fb.Position.X) <= half && MathF.Abs(worldPos.Y - fb.Position.Y) <= half)
            {
                foreach (var u in SelectedUnits) World.IssueAttackBuilding(u, fb);
                ShowOrderMarker(fb.Position, new Color(248, 76, 62));
                Audio.PlayCue(new AudioCue(AudioCueKind.AttackOrder, fb.Position), Camera.Position);
                return;
            }
        }

        // 3. Right-click Unfinished Friendly Building with Workers -> Resume Building
        for (int i = 0; i < World.Buildings.Count; i++)
        {
            var b = World.Buildings[i];
            if (!b.Alive || b.IsComplete || b.PlayerId != World.HumanPlayerId) continue;
            float half = b.Def.FootprintTiles * ArchipelagoMap.TileSize * 0.6f;
            if (MathF.Abs(worldPos.X - b.Position.X) <= half && MathF.Abs(worldPos.Y - b.Position.Y) <= half)
            {
                bool assigned = false;
                foreach (var u in SelectedUnits)
                {
                    if (u.Def.Role == UnitRole.Worker)
                    {
                        u.Order = OrderType.Build;
                        u.BuildTargetId = b.Id;
                        u.TargetPos = b.Position;
                        assigned = true;
                    }
                }
                if (assigned)
                {
                    ShowOrderMarker(b.Position, new Color(245, 206, 86));
                    Audio.PlayCue(new AudioCue(AudioCueKind.MoveOrder, b.Position), Camera.Position);
                    return;
                }
            }
        }

        // 4. Right-click Resource Node with Workers -> Harvest
        for (int i = 0; i < World.ResourceNodes.Count; i++)
        {
            var node = World.ResourceNodes[i];
            if (node.Depleted) continue;
            if (Vector2.DistanceSquared(worldPos, node.Position) <= 34f * 34f)
            {
                bool anyWorker = false;
                foreach (var u in SelectedUnits)
                {
                    if (u.Def.Role == UnitRole.Worker)
                    {
                        World.IssueHarvest(u, node);
                        anyWorker = true;
                    }
                }
                if (anyWorker)
                {
                    ShowOrderMarker(node.Position, RtsWorld.ResourceColor(node.Type));
                    Audio.PlayCue(new AudioCue(AudioCueKind.MoveOrder, node.Position), Camera.Position);
                    return;
                }
            }
        }

        // 5. Formation Move!
        IssueFormationMove(worldPos, attackMove: false);
        ShowOrderMarker(worldPos, new Color(84, 245, 162));
        Audio.PlayCue(new AudioCue(AudioCueKind.MoveOrder, worldPos), Camera.Position);
    }

    private void IssueFormationMove(Vector2 center, bool attackMove)
    {
        int count = SelectedUnits.Count;
        int cols = Math.Max(1, (int)MathF.Ceiling(MathF.Sqrt(count)));
        for (int i = 0; i < count; i++)
        {
            int col = i % cols;
            int row = i / cols;
            var offset = new Vector2((col - (cols - 1) * 0.5f) * 32f, (row - (count / cols) * 0.5f) * 32f);
            var dest = center + offset;
            if (attackMove) World.IssueAttackMove(SelectedUnits[i], dest);
            else World.IssueMove(SelectedUnits[i], dest);
        }
    }

    // ------------------------------------------------------------------ HUD Bridge API

    public void SetBuildMode(BuildingTypeId type)
    {
        PendingBuildType = type;
        CursorMode = CommandCursorMode.BuildPlacement;
    }

    public void SetCursorMode(CommandCursorMode mode) => CursorMode = mode;

    public void IssueAttackMoveToSelected(Vector2 worldPos)
    {
        if (SelectedUnits.Count == 0) return;
        IssueFormationMove(worldPos, attackMove: true);
        ShowOrderMarker(worldPos, new Color(252, 92, 68));
        Audio.PlayCue(new AudioCue(AudioCueKind.AttackOrder, worldPos), Camera.Position);
    }

    public void IssuePatrolToSelected(Vector2 worldPos)
    {
        foreach (var u in SelectedUnits) World.IssuePatrol(u, worldPos);
        ShowOrderMarker(worldPos, new Color(118, 206, 255));
        Audio.PlayCue(new AudioCue(AudioCueKind.MoveOrder, worldPos), Camera.Position);
    }

    public void IssueHoldToSelected()
    {
        foreach (var u in SelectedUnits) World.IssueHold(u);
    }

    public void IssueStopToSelected()
    {
        foreach (var u in SelectedUnits) World.IssueStop(u);
    }

    public bool TryQueueUnitFromSelected(UnitTypeId typeId)
    {
        if (SelectedBuilding == null) return false;
        bool ok = World.TryQueueUnitTraining(SelectedBuilding, typeId);
        if (ok) Audio.PlayCue(new AudioCue(AudioCueKind.Select, SelectedBuilding.Position), Camera.Position);
        return ok;
    }

    public bool TryCastHeroSkill(int index)
    {
        var hero = PrimarySelectedHero;
        if (hero == null) return false;
        return World.CastHeroSkill(hero, index, hero.Position);
    }

    public bool TryUpgradeHeroBranch(SkillBranch branch)
    {
        var hero = PrimarySelectedHero;
        return hero != null && World.UpgradeHeroSkillBranch(hero, branch);
    }

    public void CenterOnHomeBase()
    {
        var pendopo = World.Buildings.FirstOrDefault(b => b.Alive && b.PlayerId == World.HumanPlayerId && b.TypeId == BuildingTypeId.PendopoAgung);
        Camera.Position = pendopo != null ? pendopo.Position : World.Map.PlayerSpawns[0];
        Camera.ClampToLimits();
    }

    public void CenterOnHero()
    {
        var hero = World.Units.FirstOrDefault(u => u.Alive && u.PlayerId == World.HumanPlayerId && u.IsHero);
        if (hero == null) return;
        ClearSelection();
        hero.Selected = true;
        Camera.Position = hero.Position;
        Camera.ClampToLimits();
        RefreshSelectionCache();
    }

    public void JumpCameraNormalized(float nx, float ny)
    {
        Camera.Position = new Vector2(Math.Clamp(nx, 0f, 1f) * World.Map.WorldWidth, Math.Clamp(ny, 0f, 1f) * World.Map.WorldHeight);
        Camera.ClampToLimits();
    }

    public void IssueMinimapOrderNormalized(float nx, float ny)
    {
        var dest = new Vector2(Math.Clamp(nx, 0f, 1f) * World.Map.WorldWidth, Math.Clamp(ny, 0f, 1f) * World.Map.WorldHeight);
        if (SelectedUnits.Count > 0)
            IssueAttackMoveToSelected(dest);
    }

    public void SelectSingleUnit(Unit unit)
    {
        ClearSelection();
        unit.Selected = true;
        RefreshSelectionCache();
    }

    public void SelectAndFocusUnit(Unit unit)
    {
        SelectSingleUnit(unit);
        Camera.Position = unit.Position;
        Camera.ClampToLimits();
    }

    public void ClearSelection()
    {
        for (int i = 0; i < World.Units.Count; i++) World.Units[i].Selected = false;
        for (int i = 0; i < World.Buildings.Count; i++) World.Buildings[i].Selected = false;
        SelectedUnits.Clear();
        SelectedBuilding = null;
    }

    private void RefreshSelectionCache()
    {
        SelectedUnits.Clear();
        for (int i = 0; i < World.Units.Count; i++)
        {
            var u = World.Units[i];
            if (u.Alive && u.Selected) SelectedUnits.Add(u);
        }

        SelectedBuilding = null;
        if (SelectedUnits.Count == 0)
        {
            for (int i = 0; i < World.Buildings.Count; i++)
            {
                var b = World.Buildings[i];
                if (b.Alive && b.Selected) { SelectedBuilding = b; break; }
            }
        }
    }

    private void ShowOrderMarker(Vector2 pos, Color col)
    {
        _orderMarkerPos = pos;
        _orderMarkerColor = col;
        _orderMarkerTimer = 0.55f;
    }

    public override void Dispose()
    {
        Audio.Dispose();
        base.Dispose();
    }
}
