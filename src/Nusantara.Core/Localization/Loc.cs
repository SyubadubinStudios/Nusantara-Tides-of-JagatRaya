namespace Nusantara.Core.Localization;

/// <summary>
/// Centralized bilingual localization registry (Bahasa Indonesia & English).
/// </summary>
public static class Loc
{
    private static Language _current = Language.Indonesian;

    public static Language Current
    {
        get => _current;
        set
        {
            if (_current == value) return;
            _current = value;
            LanguageChanged?.Invoke(value);
        }
    }

    public static event Action<Language>? LanguageChanged;

    public static void Toggle() => Current = Current == Language.Indonesian ? Language.English : Language.Indonesian;

    public static string T(string id, string en) => _current == Language.Indonesian ? id : en;

    public static readonly BiText GameTitle = new("NUSANTARA", "NUSANTARA");
    public static readonly BiText GameSubtitle = new("Tides of Jagat Raya", "Tides of Jagat Raya");
    public static readonly BiText Tagline = new(
        "Ketika kerajaan, legenda, dan dunia gaib Nusantara bertabrakan, hanya satu panji yang akan menyatukan kepulauan.",
        "When kingdoms, legends, and the mystic realm of Nusantara collide, only one banner shall unite the archipelago.");
    public static readonly BiText CreditsLine = new(
        "Dibuat oleh Ariana Mischa Fadhila dari Syubadubin Studios",
        "Created by Ariana Mischa Fadhila of Syubadubin Studios");

    public static readonly BiText Campaign = new("Kampanye Jagat Raya", "Jagat Raya Campaign");
    public static readonly BiText Skirmish = new("Pertempuran Bebas", "Skirmish & Conquest");
    public static readonly BiText Codex = new("Ensiklopedia Nusantara", "Nusantara Codex");
    public static readonly BiText LoadGame = new("Muat Permainan", "Load Chronicle");
    public static readonly BiText Credits = new("Tentang & Kredit", "About & Credits");
    public static readonly BiText Quit = new("Keluar", "Exit");
    public static readonly BiText Back = new("Kembali", "Back");
    public static readonly BiText LaunchBattle = new("Kibarkan Panji Perang", "Raise the War Banner");
    public static readonly BiText PlayAct = new("Mulai Babak", "Launch Act");

    // Resources
    public static readonly BiText ResFood = new("Pangan", "Food");
    public static readonly BiText ResWood = new("Kayu", "Timber");
    public static readonly BiText ResStone = new("Batu", "Stone");
    public static readonly BiText ResGold = new("Emas", "Gold");
    public static readonly BiText ResDupa = new("Dupa Sakti", "Sacred Incense");
    public static readonly BiText Population = new("Pasukan", "Army");

    // Orders & UI
    public static readonly BiText OrderMove = new("Gerak (M)", "Move (M)");
    public static readonly BiText OrderAttack = new("Serang (A)", "Attack-Move (A)");
    public static readonly BiText OrderStop = new("Henti (S)", "Stop (S)");
    public static readonly BiText OrderHold = new("Bertahan (H)", "Hold (H)");
    public static readonly BiText OrderPatrol = new("Patroli (P)", "Patrol (P)");
    public static readonly BiText OrderHarvest = new("Kumpulkan (G)", "Harvest (G)");
    public static readonly BiText BuildMenu = new("Bangun Struktur", "Construct");
    public static readonly BiText TrainUnits = new("Latih Pasukan", "Train Forces");
    public static readonly BiText HeroSkills = new("Pohon Kemampuan", "Hero Skill Tree");
    public static readonly BiText Objectives = new("Misi & Sasaran", "Mission Objectives");
    public static readonly BiText Victory = new("KEMENANGAN NUSANTARA", "NUSANTARA VICTORIOUS");
    public static readonly BiText Defeat = new("KERAJAAN RUNTUH", "KINGDOM FALLEN");
}
