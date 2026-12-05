using System.Numerics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Nusantara.Core.Data;
using Nusantara.Core.Localization;
using Nusantara.Core.Simulation;
using Nusantara.Rendering;

namespace Nusantara.Desktop.Views;

/// <summary>
/// Master Desktop Window orchestrating Title Screen, Campaign War Map, Skirmish Setup,
/// Nusantara Codex, Live Blitz.Net Gameplay HUD, and automated documentation screenshot capture.
/// </summary>
public sealed class MainWindow : Window
{
    private readonly Grid _root = new();
    private readonly TitleScreenView _titleView = new();
    private readonly CampaignView _campaignView = new();
    private readonly SkirmishSetupView _skirmishView = new();
    private readonly MapEditorView _mapEditorView = new();
    private readonly CodexView _codexView = new();
    private readonly GameHudView _gameHudView = new();
    private readonly AboutOverlay _aboutOverlay = new() { IsVisible = false };

    private readonly bool _captureScreenshots;

    public MainWindow(bool captureScreenshots = false)
    {
        _captureScreenshots = captureScreenshots;

        Title = "Nusantara: Tides of Jagat Raya — Syubadubin Studios (Ariana Mischa Fadhila)";
        Width = 1280;
        Height = 800;
        MinWidth = 1024;
        MinHeight = 680;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        WireNavigation();

        _root.Children.Add(_titleView);
        _root.Children.Add(_campaignView);
        _root.Children.Add(_skirmishView);
        _root.Children.Add(_mapEditorView);
        _root.Children.Add(_codexView);
        _root.Children.Add(_gameHudView);
        _root.Children.Add(_aboutOverlay);
        Content = _root;

        ShowOnly(_titleView);

        KeyDown += (_, e) =>
        {
            if (e.Key == Key.F11)
                WindowState = WindowState == WindowState.FullScreen ? WindowState.Normal : WindowState.FullScreen;
        };

        Closed += (_, _) => _gameHudView.Game?.Dispose();

        if (_captureScreenshots)
            Opened += (_, _) => _ = RunScreenshotDirectorAsync();
    }

    private void WireNavigation()
    {
        _titleView.CampaignRequested += () => ShowOnly(_campaignView);
        _titleView.SkirmishRequested += () => ShowOnly(_skirmishView);
        _titleView.MapEditorRequested += () => ShowOnly(_mapEditorView);
        _titleView.CodexRequested += () => { _codexView.ShowTab(0); ShowOnly(_codexView); };
        _titleView.LoadRequested += () =>
        {
            var loaded = SaveLoadSystem.LoadFromFile();
            if (loaded != null) LaunchWorld(loaded);
        };
        _titleView.CreditsRequested += () => _aboutOverlay.IsVisible = true;
        _titleView.QuitRequested += Close;

        _campaignView.BackRequested += () => { _titleView.RefreshSaveState(); ShowOnly(_titleView); };
        _campaignView.LaunchActRequested += (act, diff) => LaunchWorld(RtsWorld.FromCampaignAct(act, diff));

        _skirmishView.BackRequested += () => { _titleView.RefreshSaveState(); ShowOnly(_titleView); };
        _skirmishView.LaunchBattleRequested += cfg => LaunchWorld(new RtsWorld(cfg));

        _mapEditorView.BackRequested += () => { _titleView.RefreshSaveState(); ShowOnly(_titleView); };
        _mapEditorView.PlayMapRequested += customMap =>
        {
            var cfg = new MatchConfig
            {
                Mode = GameMode.Conquest,
                MapTheme = customMap.Theme,
                PlayerFaction = FactionId.SuryaNusantara,
                EnemyFaction = FactionId.LautSelatan,
                MapSize = customMap.Width,
                Seed = customMap.Seed,
                TargetShrinesToWin = Math.Max(1, customMap.ShrinePositions.Count / 2 + 1)
            };
            LaunchWorld(new RtsWorld(cfg, customMap));
        };

        _codexView.BackRequested += () => { _titleView.RefreshSaveState(); ShowOnly(_titleView); };
        _gameHudView.ReturnToTitleRequested += () => { _titleView.RefreshSaveState(); ShowOnly(_titleView); };
        _aboutOverlay.CloseRequested += () => _aboutOverlay.IsVisible = false;
    }

    private void LaunchWorld(RtsWorld world)
    {
        var game = new NusantaraGame(world, enableAudio: !_captureScreenshots, width: 1280, height: 720);
        _gameHudView.AttachGame(game);
        ShowOnly(_gameHudView);
    }

    private void ShowOnly(Control active)
    {
        _titleView.IsVisible = active == _titleView;
        _campaignView.IsVisible = active == _campaignView;
        _skirmishView.IsVisible = active == _skirmishView;
        _mapEditorView.IsVisible = active == _mapEditorView;
        _codexView.IsVisible = active == _codexView;
        _gameHudView.IsVisible = active == _gameHudView;
        if (active != _gameHudView) _gameHudView.GameView.IsRunning = false;
    }

    /// <summary>
    /// Captures real, crisp 1280x800 PNG screenshots of every major view and active gameplay moment
    /// into docs/images/ for README.md, README.id.md, and documentation.
    /// </summary>
    private async Task RunScreenshotDirectorAsync()
    {
        try
        {
            string docsImg = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "docs", "images"));
            if (!Directory.Exists(Path.GetDirectoryName(docsImg)!))
                docsImg = Path.Combine(Directory.GetCurrentDirectory(), "docs", "images");
            Directory.CreateDirectory(docsImg);

            Loc.Current = Language.Indonesian;

            // 1. Title Screen
            ShowOnly(_titleView);
            await WaitFramesAsync(350);
            SaveControlPng(Path.Combine(docsImg, "01-title-screen.png"));

            // 2. Campaign War Map (All 11 Acts — EXP-IV Danau Toba Legends selected!)
            _campaignView.SelectAct(11);
            ShowOnly(_campaignView);
            await WaitFramesAsync(300);
            SaveControlPng(Path.Combine(docsImg, "02-campaign-map.png"));

            // 3. Codex — All 14 Heroes & Dual World Bosses
            _codexView.ShowTab(1);
            ShowOnly(_codexView);
            await WaitFramesAsync(300);
            SaveControlPng(Path.Combine(docsImg, "03-codex-heroes.png"));

            // 4. Live Gameplay — Upgraded Warcraft II Painterly Terrain + Shoreline Surf + Naval Clash & VFX!
            var dayWorld = RtsWorld.FromCampaignAct(8, AiDifficulty.Ksatria); // EXP-01 Rise of Sriwijaya!
            dayWorld.Environment.TimeOfDay = 0.50f;
            dayWorld.HumanFog.RevealAll = true;
            dayWorld.UpdateFogOfWar();
            var spawn = dayWorld.Map.PlayerSpawns[0];
            var seaSpot = dayWorld.Map.FindNearestWalkable(spawn + new Vector2(180, -80), UnitDomain.Naval, 22);
            // Stage an explosive Warcraft II naval + coastal clash: Kapal Api Melayu, Kora-Kora, Jong & Heroes!
            dayWorld.SpawnBuilding(0, BuildingTypeId.IstanaSurya, dayWorld.Map.WorldToTile(spawn).X - 5, dayWorld.Map.WorldToTile(spawn).Y - 4, true);
            dayWorld.SpawnBuilding(0, BuildingTypeId.CandiPenjaga, dayWorld.Map.WorldToTile(spawn).X + 4, dayWorld.Map.WorldToTile(spawn).Y + 3, true);
            var fireShip1 = dayWorld.SpawnUnit(0, UnitTypeId.KapalApiMelayu, seaSpot);
            var fireShip2 = dayWorld.SpawnUnit(0, UnitTypeId.KapalBorobudur, seaSpot + new Vector2(-46, 24));
            var kora = dayWorld.SpawnUnit(0, UnitTypeId.KoraKoraPerang, seaSpot + new Vector2(40, 44));
            var cendera = dayWorld.SpawnUnit(0, UnitTypeId.RohCenderawasih, spawn + new Vector2(85, -35));
            var enemyShip = dayWorld.SpawnUnit(1, UnitTypeId.ArmadaLautSelatan, seaSpot + new Vector2(120, -25));
            var kraken = dayWorld.SpawnUnit(1, UnitTypeId.KrakenNusantara, seaSpot + new Vector2(145, 35));
            if (fireShip1 != null && enemyShip != null) dayWorld.IssueAttackUnit(fireShip1, enemyShip);
            if (fireShip2 != null && kraken != null) dayWorld.IssueAttackUnit(fireShip2, kraken);
            if (kora != null && enemyShip != null) dayWorld.IssueAttackUnit(kora, enemyShip);
            // Coastal melee clash with slash arcs & flaming arrows!
            for (int i = 0; i < 5; i++)
            {
                var foe = dayWorld.SpawnUnit(1, i % 2 == 0 ? UnitTypeId.SilumanBuaya : UnitTypeId.LeakTerbang, spawn + new Vector2(175 + i * 18, 25 + (i % 3) * 24));
                if (foe != null) dayWorld.IssueAttackMove(foe, spawn);
            }

            var game = new NusantaraGame(dayWorld, enableAudio: false, width: 1280, height: 720);
            game.Camera.Position = (spawn + seaSpot) * 0.5f + new Vector2(30, 8);
            game.Camera.ClampToLimits();
            var dayHero = dayWorld.Units.FirstOrDefault(u => u.Alive && u.PlayerId == 0 && u.IsHero);
            if (dayHero != null)
            {
                dayHero.Position = spawn + new Vector2(38, 14);
                dayHero.TryEquipArtifact(ArtifactId.KerisMpuGandring);
                dayHero.TryEquipArtifact(ArtifactId.KotangAntakusuma);
                dayHero.GainXp(160);
                game.SelectSingleUnit(dayHero);
            }
            game.RunHeadless(28, 1.0 / 30.0);
            // Cast Hero Warcry + one blazing naval flame plume cleanly over the enemy warship!
            if (dayHero != null)
            {
                dayWorld.CastHeroSkill(dayHero, 0, dayHero.Position + new Vector2(90, 0));
                if (enemyShip != null)
                    dayWorld.PendingVfx.Enqueue(new VfxBurst(VfxKind.FlameStream, enemyShip.Position, 42f, new Blitz.Net.Mathematics.Color(255, 118, 28), new Vector2(1, 0)));
            }
            game.RunHeadless(8, 1.0 / 30.0);

            _gameHudView.AttachGame(game);
            ShowOnly(_gameHudView);
            game.Minimap.Update(dayWorld, game.Camera, 1.5f, force: true);
            _gameHudView.SyncHud(true);
            await WaitFramesAsync(450);
            SaveControlPng(Path.Combine(docsImg, "04-gameplay-stronghold-hud.png"));

            // 5. Nighttime 2D HDR Lighting + Tropical Storm Rain + Roaring Spell Pillar — EXP-04 Legends Trio vs BATARA KALA & NAGA ERAU!
            var nightWorld = RtsWorld.FromCampaignAct(11, AiDifficulty.Senopati);
            nightWorld.Environment.TimeOfDay = 0.92f;
            nightWorld.Environment.Weather = WeatherType.BadaiLautSelatan;
            nightWorld.HumanFog.RevealAll = true;
            nightWorld.UpdateFogOfWar();
            var riftCenter = nightWorld.Map.RiftAnchorPoints[0];
            // Reuse existing Act 11 Legends Heroes so Top-Left Warcraft III Hero Bar shows the exact 3 unique Legends Heroes!
            var hWuruk = nightWorld.Units.FirstOrDefault(u => u.Alive && u.PlayerId == 0 && u.TypeId == UnitTypeId.HeroHayamWuruk)
                         ?? nightWorld.SpawnUnit(0, UnitTypeId.HeroHayamWuruk, riftCenter + new Vector2(-118, 22));
            if (hWuruk != null) hWuruk.Position = riftCenter + new Vector2(-118, 22);
            var hArok = nightWorld.Units.FirstOrDefault(u => u.Alive && u.PlayerId == 0 && u.TypeId == UnitTypeId.HeroKenArok)
                        ?? nightWorld.SpawnUnit(0, UnitTypeId.HeroKenArok, riftCenter + new Vector2(-88, -62));
            if (hArok != null) hArok.Position = riftCenter + new Vector2(-88, -62);
            var hSisinga = nightWorld.Units.FirstOrDefault(u => u.Alive && u.PlayerId == 0 && u.TypeId == UnitTypeId.HeroSisingamangaraja)
                           ?? nightWorld.SpawnUnit(0, UnitTypeId.HeroSisingamangaraja, riftCenter + new Vector2(-92, 86));
            if (hSisinga != null) hSisinga.Position = riftCenter + new Vector2(-92, 86);
            nightWorld.SpawnUnit(0, UnitTypeId.RohCenderawasih, riftCenter + new Vector2(-150, -34));
            for (int i = 0; i < 7; i++)
            {
                var u = nightWorld.SpawnUnit(0, i % 3 == 0 ? UnitTypeId.MeriamLantaka : UnitTypeId.Jawara, riftCenter + new Vector2(-158 - (i % 3) * 26, -56 + i * 20));
                if (u != null) nightWorld.IssueAttackMove(u, riftCenter + new Vector2(40, 0));
            }
            var fireFleet = nightWorld.SpawnUnit(0, UnitTypeId.KapalApiMelayu, nightWorld.Map.FindNearestWalkable(riftCenter + new Vector2(145, 118), UnitDomain.Naval, 22));
            var ghostFleet = nightWorld.SpawnUnit(1, UnitTypeId.ArmadaLautSelatan, nightWorld.Map.FindNearestWalkable(riftCenter + new Vector2(205, 92), UnitDomain.Naval, 22));
            if (fireFleet != null && ghostFleet != null) nightWorld.IssueAttackUnit(fireFleet, ghostFleet);

            // Position Batara Kala & Naga Erau cleanly on the eastern side of the mossy Borobudur plaza so every hero & boss shines!
            var batara = nightWorld.Units.FirstOrDefault(u => u.Alive && u.TypeId == UnitTypeId.BataraKala);
            var naga = nightWorld.Units.FirstOrDefault(u => u.Alive && u.TypeId == UnitTypeId.NagaErau);
            if (batara != null) batara.Position = riftCenter + new Vector2(105, -24);
            if (naga != null) naga.Position = riftCenter + new Vector2(128, 72);

            var nightGame = new NusantaraGame(nightWorld, enableAudio: false, width: 1280, height: 720);
            nightGame.Camera.Position = riftCenter;
            nightGame.Camera.ClampToLimits();
            if (hWuruk != null)
            {
                hWuruk.TryEquipArtifact(ArtifactId.GajahDompak);
                hWuruk.TryEquipArtifact(ArtifactId.YupaEmasKutai);
                hWuruk.TryEquipArtifact(ArtifactId.KerisMpuGandring);
                nightGame.SelectSingleUnit(hWuruk);
            }
            nightGame.RunHeadless(16, 1.0 / 30.0);
            // Trigger ONE dramatic Warcraft III fiery spell strike on the clash center (leaving Heroes & World Bosses crystal clear!)
            if (hWuruk != null) nightWorld.CastHeroSkill(hWuruk, 0, hWuruk.Position);
            nightWorld.PendingVfx.Enqueue(new VfxBurst(VfxKind.CurseNova, riftCenter + new Vector2(22, -4), 92f, new Blitz.Net.Mathematics.Color(255, 108, 28), new Vector2(1, 0)));
            nightGame.RunHeadless(6, 1.0 / 30.0);

            _gameHudView.AttachGame(nightGame);
            nightGame.Minimap.Update(nightWorld, nightGame.Camera, 2f, force: true);
            _gameHudView.SyncHud(true);
            await WaitFramesAsync(450);
            SaveControlPng(Path.Combine(docsImg, "05-gameplay-night-batara-kala.png"));

            // 6. Hero Skill Tree Modal open over live battle!
            if (hWuruk != null) hWuruk.GainXp(160);
            _gameHudView.SyncHud(true);
            _gameHudView.ShowSkillTreeModal(true);
            await WaitFramesAsync(300);
            SaveControlPng(Path.Combine(docsImg, "06-hero-skill-tree.png"));

            // 7. EXP-04 Interactive Archipelago Map Editor!
            ShowOnly(_mapEditorView);
            await WaitFramesAsync(300);
            SaveControlPng(Path.Combine(docsImg, "07-map-editor.png"));
        }
        finally
        {
            Close();
        }
    }

    private static async Task WaitFramesAsync(int ms)
    {
        await Task.Delay(ms);
        await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Render);
        await Task.Delay(120);
    }

    private void SaveControlPng(string path)
    {
        var pixelSize = new PixelSize(1280, 800);
        using var rtb = new RenderTargetBitmap(pixelSize, new Avalonia.Vector(96, 96));
        _root.Measure(new Size(1280, 800));
        _root.Arrange(new Rect(0, 0, 1280, 800));
        rtb.Render(_root);
        rtb.Save(path);
    }
}
