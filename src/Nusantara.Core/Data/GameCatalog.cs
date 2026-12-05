using Blitz.Net.Mathematics;
using Nusantara.Core.Localization;

namespace Nusantara.Core.Data;

public sealed record FactionDef(
    FactionId Id,
    BiText Name,
    BiText Alliance,
    BiText Motto,
    BiText Description,
    BiText Trait,
    Color PrimaryColor,
    Color SecondaryColor,
    string EmblemKey,
    UnitTypeId StartingHero,
    UnitTypeId[] TrainableUnits,
    BuildingTypeId[] BuildableBuildings);

public sealed record HeroSkillDef(
    string Id,
    char Hotkey,
    BiText Name,
    BiText Description,
    float Cooldown,
    int DupaCost,
    float Radius,
    float Power,
    SkillEffectKind EffectKind);

public enum SkillEffectKind : byte
{
    WarCryAura = 0,       // Sumpah Palapa / Royal Inspiration
    ShockwaveStrike = 1,  // Amuk Keris / Brajamusti / Golok Slash
    TidalWave = 2,        // Tsunami Laut Selatan
    DarkCurse = 3,        // Kutukan Calonarang
    SummonGuardians = 4,  // Rakyat Bersatu / Panggilan Samudra / Roh Rimba
    IronShield = 5        // Otot Kawat Tulang Besi / Healing Blessing
}

public sealed record UnitDef(
    UnitTypeId Id,
    FactionId Faction,
    BiText Name,
    BiText Lore,
    UnitDomain Domain,
    UnitRole Role,
    ResourceBank Cost,
    int SupplyCost,
    float TrainTime,
    int MaxHp,
    int MaxMana,
    float MoveSpeed,
    int AttackDamage,
    float AttackRange,
    float AttackCooldown,
    int Armor,
    float SightRange,
    float Radius,
    float SplashRadius,
    int ProjectileKind, // 0=melee, 1=arrow, 2=cannon, 3=wave, 4=curse, 5=lightning, 6=blowpipe, 7=fireball
    string SpriteKey,
    string? PortraitKey,
    HeroSkillDef[]? HeroSkills = null);

public sealed record BuildingDef(
    BuildingTypeId Id,
    FactionId Faction,
    BiText Name,
    BiText Description,
    ResourceBank Cost,
    float BuildTime,
    int MaxHp,
    int Armor,
    int FootprintTiles,
    float SightRange,
    int SupplyProvided,
    bool RequiresCoast,
    bool IsDropOff,
    bool HasTurret,
    int TurretDamage,
    float TurretRange,
    string SpriteKey,
    UnitTypeId[] Trains);

public sealed record ArtifactDef(
    ArtifactId Id,
    BiText Name,
    BiText Origin,
    BiText EffectSummary,
    int BonusAttack,
    int BonusArmor,
    int BonusMaxHp,
    float BonusMoveSpeed,
    float BonusAuraRadius);

public sealed record CampaignActDef(
    int ActNumber,
    BiText Title,
    BiText Subtitle,
    BiText Briefing,
    BiText ObjectiveSummary,
    MapTheme Theme,
    FactionId PlayerFaction,
    FactionId EnemyFaction,
    FactionId? SecondEnemyFaction,
    UnitTypeId PlayerHero,
    UnitTypeId EnemyHero,
    bool HasWorldBoss,
    int MapSeed,
    int MapSize,
    float MapXPercent,
    float MapYPercent,
    int TargetShrinesToWin,
    bool DestroyEnemyStronghold);

public sealed record ExpansionDef(
    string Code,
    BiText Title,
    BiText EraTag,
    BiText Summary,
    BiText Highlights);

public static class GameCatalog
{
    public static readonly Dictionary<FactionId, FactionDef> Factions = new();
    public static readonly Dictionary<UnitTypeId, UnitDef> Units = new();
    public static readonly Dictionary<BuildingTypeId, BuildingDef> Buildings = new();
    public static readonly Dictionary<ArtifactId, ArtifactDef> Artifacts = new();
    public static readonly List<CampaignActDef> CampaignActs = [];
    public static readonly List<ExpansionDef> Expansions = [];

    static GameCatalog()
    {
        InitFactions();
        InitBuildings();
        InitUnits();
        InitArtifacts();
        InitCampaigns();
        InitExpansions();
    }

    private static void InitFactions()
    {
        Factions[FactionId.SuryaNusantara] = new FactionDef(
            FactionId.SuryaNusantara,
            new("Kerajaan Surya Nusantara", "Kingdom of Surya Nusantara"),
            new("Persekutuan Cahaya Nusantara", "Alliance of Nusantara Light"),
            new("Bhinneka Tunggal Ika, Tan Hana Dharma Mangrwa", "Unity in Diversity, Eternal Truth Prevails"),
            new("Konfederasi agung Majapahit Baru, Sriwijaya, Pajajaran, Kutai, dan Demak. Unggul dalam formasi seimbang, armada Kapal Jong, dan meriam Lantaka.",
                "Grand confederation of Neo-Majapahit, Sriwijaya, Pajajaran, Kutai, and Demak. Masters of disciplined steel, Jong warships, and bronze Lantaka artillery."),
            new("Sumpah Palapa: Bangunan +15% ketahanan & Kapal Sriwijaya menghasilkan Emas dagang pasif.",
                "Palapa Oath: Structures gain +15% durability & Sriwijaya Galleys generate passive maritime Gold."),
            new Color(224, 168, 46),
            new Color(176, 44, 34),
            "surya_nusantara",
            UnitTypeId.HeroGajahMada,
            [UnitTypeId.Pekerja, UnitTypeId.Jawara, UnitTypeId.PrajuritTombak, UnitTypeId.PemanahKeraton,
             UnitTypeId.PenunggangKudaSumba, UnitTypeId.MeriamLantaka, UnitTypeId.KapalJongMajapahit,
             UnitTypeId.KapalSriwijaya, UnitTypeId.LantakaLaut, UnitTypeId.HeroGajahMada, UnitTypeId.HeroGatotkaca, UnitTypeId.HeroSiPitung],
            [BuildingTypeId.PendopoAgung, BuildingTypeId.LumbungPadi, BuildingTypeId.BalaiPrajurit,
             BuildingTypeId.PandaiBesiKeraton, BuildingTypeId.CandiPenjaga, BuildingTypeId.DermagaNusantara,
             BuildingTypeId.Padepokan, BuildingTypeId.IstanaSurya]);

        Factions[FactionId.LautSelatan] = new FactionDef(
            FactionId.LautSelatan,
            new("Kerajaan Laut Selatan", "Kingdom of the Southern Sea"),
            new("Legiun Kegelapan Gaib", "Legion of Mystic Darkness"),
            new("Samudra adalah tahta, ombak adalah pedang kami", "The ocean is our throne, the tidal surge our blade"),
            new("Pasukan mistis di bawah panji Nyai Roro Kidul. Menguasai perang amfibi, badai pasang, siluman laut, dan Kraken Nusantara.",
                "Mystic host commanded by Queen Nyai Roro Kidul. Unrivaled in amphibious assaults, emerald sea monsters, ghost armadas, and Kraken Nusantara."),
            new("Pasang Surut: Pasukan amfibi bergerak +25% lebih cepat di air dan meregenerasi HP di pantai.",
                "Tidal Sovereignty: Amphibious forces move +25% faster in water and regenerate HP along coasts."),
            new Color(28, 178, 148),
            new Color(14, 96, 98),
            "laut_selatan",
            UnitTypeId.HeroNyaiRoroKidul,
            [UnitTypeId.Pekerja, UnitTypeId.PrajuritOmbak, UnitTypeId.SilumanBuaya, UnitTypeId.UlarNagaLaut,
             UnitTypeId.PenunggangPariRaksasa, UnitTypeId.DuyungTempur, UnitTypeId.ArmadaLautSelatan,
             UnitTypeId.KrakenNusantara, UnitTypeId.HeroNyaiRoroKidul, UnitTypeId.HeroNyiBlorong, UnitTypeId.HeroJakaTarubGelap],
            [BuildingTypeId.PendopoAgung, BuildingTypeId.LumbungPadi, BuildingTypeId.AltarLautSelatan,
             BuildingTypeId.CandiPenjaga, BuildingTypeId.DermagaNusantara, BuildingTypeId.Padepokan]);

        Factions[FactionId.LeakRangda] = new FactionDef(
            FactionId.LeakRangda,
            new("Pasukan Leak & Rangda", "Legion of Leak & Rangda"),
            new("Legiun Kegelapan Gaib", "Legion of Mystic Darkness"),
            new("Dari abu kutukan, kegelapan bangkit kembali", "From ashes of ancient curses, darkness rises anew"),
            new("Kultus ilmu hitam Bali kuno yang berfokus pada pemanggilan roh, kutukan area, serangan udara Leak Terbang, dan nekromansi.",
                "Ancient Balinese dark sorcery faction specializing in aerial Leak raiders, debilitating area curses, soul-harvesting, and dark summoning."),
            new("Tumbal Jagat: Musuh yang gugur di dekat pahlawan menghasilkan +6 Dupa Sakti.",
                "Soul Tithe: Enemies slain near your Heroes yield +6 Sacred Incense."),
            new Color(172, 54, 198),
            new Color(196, 46, 56),
            "leak_rangda",
            UnitTypeId.HeroRangda,
            [UnitTypeId.Pekerja, UnitTypeId.LeakTerbang, UnitTypeId.RangdaPriest, UnitTypeId.BarongTerkutuk,
             UnitTypeId.Calonarang, UnitTypeId.ArmadaLautSelatan, UnitTypeId.HeroRangda],
            [BuildingTypeId.PendopoAgung, BuildingTypeId.LumbungPadi, BuildingTypeId.KuilRangda,
             BuildingTypeId.CandiPenjaga, BuildingTypeId.DermagaNusantara, BuildingTypeId.CandiRetakan]);

        Factions[FactionId.AliansiHutan] = new FactionDef(
            FactionId.AliansiHutan,
            new("Aliansi Hutan Nusantara", "Archipelago Forest Alliance"),
            new("Persekutuan Cahaya Nusantara", "Alliance of Nusantara Light"),
            new("Rimba menjaga mereka yang menghormati leluhur", "The primeval jungle shields those who honor the ancestors"),
            new("Persatuan pejuang Dayak, Baduy, Asmat, dan Toraja. Pakar penyergapan hutan, pengintai Penunggang Enggang, dan sihir roh Dukun Rimba.",
                "Coalition of Dayak, Baduy, Asmat, and Toraja guardians. Masters of jungle ambushes, Hornbill aerial riders, spirit totems, and Orang Bunian stealth."),
            new("Restu Rimba: Pemburu & Penjaga Hutan mendapat +20% serangan saat bertempur di dekat hutan.",
                "Jungle Blessing: Forest warriors gain +20% attack damage near jungle terrain."),
            new Color(98, 178, 62),
            new Color(198, 128, 42),
            "aliansi_hutan",
            UnitTypeId.HeroPanglimaDayak,
            [UnitTypeId.Pekerja, UnitTypeId.PemburuDayak, UnitTypeId.PenunggangEnggang, UnitTypeId.PenjagaHutan,
             UnitTypeId.DukunRimba, UnitTypeId.OrangBunian, UnitTypeId.KapalSriwijaya, UnitTypeId.HeroPanglimaDayak],
            [BuildingTypeId.PendopoAgung, BuildingTypeId.LumbungPadi, BuildingTypeId.BalaiRimba,
             BuildingTypeId.CandiPenjaga, BuildingTypeId.DermagaNusantara, BuildingTypeId.Padepokan]);

        Factions[FactionId.NeutralMythic] = new FactionDef(
            FactionId.NeutralMythic,
            new("Penjaga Retakan & Legenda", "Rift Guardians & Legends"),
            new("Alam Gaib Jagat Raya", "Cosmic Rift Realm"),
            new("Hanya sang terpilih yang layak menggenggam Pusaka", "Only the worthy may claim the ancient Pusaka"),
            new("Makhluk mitologi Nusantara purba yang menjaga Retakan Jagat Raya serta sang Bos Dunia: Batara Kala & Naga Erau.",
                "Ancient mythical creatures guarding the Dimensional Rifts and the supreme World Bosses: Batara Kala & Naga Erau."),
            new("Penjaga Pusaka: Mengalahkan bos netral menjatuhkan Artefak Pusaka legendaris.",
                "Relic Keepers: Defeating mythic guardians drops legendary Pusaka Artifacts."),
            new Color(235, 110, 42),
            new Color(128, 56, 212),
            "legends_nusantara",
            UnitTypeId.BataraKala,
            [UnitTypeId.GarudaPurba, UnitTypeId.NagaBesukih, UnitTypeId.ButoIjo,
             UnitTypeId.GenderuwoAgung, UnitTypeId.HarimauJadiJadian, UnitTypeId.Banaspati, UnitTypeId.BataraKala, UnitTypeId.NagaErau],
            [BuildingTypeId.CandiRetakan]);

        // === EXP-01: RISE OF SRIWIJAYA ===
        Factions[FactionId.Sriwijaya] = new FactionDef(
            FactionId.Sriwijaya,
            new("Kemaharajaan Sriwijaya", "Empire of Sriwijaya"),
            new("Ekspansi I: Rise of Sriwijaya", "Expansion I: Rise of Sriwijaya"),
            new("Dari Sungai Musi, armada kami menguasai tujuh lautan", "From the Musi River, our armada commands seven seas"),
            new("Kemaharajaan maritim agung Palembang penguasa Selat Malaka. Mengandalkan Kapal Api Melayu penyembur api, Kapal Borobudur berlapis baja, dan Laksamana Sriwijaya.",
                "Grand Palembang maritime thalassocracy ruling the Malacca Strait. Commands blazing Malay Fire-Ships, armored Borobudur Warships, and Sriwijaya Admirals."),
            new("Penguasa Selat: Kapal dagang +35% Emas & seluruh kapal laut +15% kecepatan layar.",
                "Strait Sovereignty: Trade ships earn +35% Gold & all naval vessels sail +15% faster."),
            new Color(48, 128, 224),
            new Color(238, 178, 52),
            "sriwijaya",
            UnitTypeId.HeroDapuntaHyang,
            [UnitTypeId.Pekerja, UnitTypeId.LaksamanaSriwijaya, UnitTypeId.PemanahKeraton, UnitTypeId.KapalSriwijaya,
             UnitTypeId.KapalApiMelayu, UnitTypeId.KapalBorobudur, UnitTypeId.HeroDapuntaHyang, UnitTypeId.HeroHayamWuruk],
            [BuildingTypeId.PendopoAgung, BuildingTypeId.LumbungPadi, BuildingTypeId.KratonSriwijaya,
             BuildingTypeId.CandiPenjaga, BuildingTypeId.DermagaNusantara, BuildingTypeId.Padepokan, BuildingTypeId.IstanaSurya]);

        // === EXP-02: KINGDOM OF BORNEO ===
        Factions[FactionId.KutaiBorneo] = new FactionDef(
            FactionId.KutaiBorneo,
            new("Kerajaan Kutai & Borneo", "Kingdom of Kutai Borneo"),
            new("Ekspansi II: Kingdom of Borneo", "Expansion II: Kingdom of Borneo"),
            new("Di bawah Yupa Emas Martadipura, Mahakam tak pernah tunduk", "Beneath the Golden Yupa of Martadipura, Mahakam stands unbroken"),
            new("Kerajaan tertua Nusantara di Kalimantan Timur bersatu dengan klan sungai Mahakam. Unggul dalam panen Emas & Kayu, Ksatria Yupa, dan Perahu Perang Mahakam.",
                "Nusantara's oldest East Borneo kingdom united with Mahakam river clans. Excels in Gold & Timber wealth, Yupa Halberdiers, River Shamans, and Mahakam Warboats."),
            new("Yupa Emas Martadipura: Pekerja mengumpulkan +20% sumber daya & kapal sungai memulihkan HP di air.",
                "Golden Yupa Wealth: Workers gather +20% faster & amphibious/river units regenerate HP in water."),
            new Color(214, 152, 46),
            new Color(38, 146, 86),
            "kutai_borneo",
            UnitTypeId.HeroMulawarman,
            [UnitTypeId.Pekerja, UnitTypeId.KsatriaYupaKutai, UnitTypeId.PemburuDayak, UnitTypeId.PawangSungai,
             UnitTypeId.PerahuMahakam, UnitTypeId.PenunggangEnggang, UnitTypeId.HeroMulawarman, UnitTypeId.HeroPanglimaDayak],
            [BuildingTypeId.PendopoAgung, BuildingTypeId.LumbungPadi, BuildingTypeId.LaminKutai,
             BuildingTypeId.CandiPenjaga, BuildingTypeId.DermagaNusantara, BuildingTypeId.Padepokan]);

        // === EXP-03: EASTERN ARCHIPELAGO ===
        Factions[FactionId.MalukuTimur] = new FactionDef(
            FactionId.MalukuTimur,
            new("Kesultanan Maluku & Timur", "Eastern Archipelago Sultanate"),
            new("Ekspansi III: Eastern Archipelago", "Expansion III: Eastern Archipelago"),
            new("Cengkih, pala, dan Kora-Kora membakar cakrawala timur", "Cloves, nutmeg, and Kora-Kora canoes ignite the eastern horizon"),
            new("Aliansi Kesultanan Ternate-Tidore dan pejuang Papua Asmat. Menguasai serbuan kilat Kora-Kora Perang, meriam benteng rempah, dan Roh Cenderawasih surgawi.",
                "Coalition of Ternate-Tidore Spice Sultanates and Asmat warriors. Masters of rapid Kora-Kora raids, coastal swivel-cannon forts, and radiant Bird-of-Paradise spirits."),
            new("Jalur Rempah Emas: Setiap Candi & Benteng Rempah menghasilkan Emas dan Pangan berkala.",
                "Golden Spice Routes: Every Shrine and Spice Fortress yields steady bonus Gold & Food."),
            new Color(218, 72, 58),
            new Color(42, 186, 158),
            "maluku_timur",
            UnitTypeId.HeroSultanBaabullah,
            [UnitTypeId.Pekerja, UnitTypeId.PrajuritAsmat, UnitTypeId.PemanahKeraton, UnitTypeId.RohCenderawasih,
             UnitTypeId.KoraKoraPerang, UnitTypeId.MeriamLantaka, UnitTypeId.HeroSultanBaabullah, UnitTypeId.HeroSisingamangaraja],
            [BuildingTypeId.PendopoAgung, BuildingTypeId.LumbungPadi, BuildingTypeId.BentengRempahMaluku,
             BuildingTypeId.CandiPenjaga, BuildingTypeId.DermagaNusantara, BuildingTypeId.Padepokan, BuildingTypeId.IstanaSurya]);
    }

    private static void InitBuildings()
    {
        void Add(BuildingDef b) => Buildings[b.Id] = b;

        Add(new BuildingDef(BuildingTypeId.PendopoAgung, FactionId.SuryaNusantara,
            new("Pendopo Agung", "Grand Pendopo Hall"),
            new("Pusat pemerintahan kerajaan, melatih Pekerja, dan titik pengumpulan semua sumber daya.",
                "Royal command center, trains Workers, and serves as drop-off point for all resources."),
            new ResourceBank(0, 260, 140, 220, 0), 18f, 1600, 6, 3, 380f, 12, false, true, true, 16, 210f,
            "pendopo_agung", [UnitTypeId.Pekerja]));

        Add(new BuildingDef(BuildingTypeId.LumbungPadi, FactionId.SuryaNusantara,
            new("Lumbung Padi", "Royal Rice Granary"),
            new("Menambah kapasitas pasukan (+10) dan menghasilkan pasokan Pangan berkala.",
                "Expands army population limit (+10) and generates steady Food income."),
            new ResourceBank(0, 80, 20, 40, 0), 7f, 550, 3, 2, 240f, 10, false, true, false, 0, 0f,
            "lumbung_padi", []));

        Add(new BuildingDef(BuildingTypeId.BalaiPrajurit, FactionId.SuryaNusantara,
            new("Balai Prajurit", "Warrior Barracks"),
            new("Melatih Jawara, Prajurit Tombak, Pemanah Keraton, dan Penunggang Kuda Sumba.",
                "Trains Jawara, Spearmen, Royal Archers, and Sumba Cavalry."),
            new ResourceBank(0, 140, 40, 100, 0), 10f, 950, 4, 3, 280f, 0, false, false, false, 0, 0f,
            "balai_prajurit", [UnitTypeId.Jawara, UnitTypeId.PrajuritTombak, UnitTypeId.PemanahKeraton, UnitTypeId.PenunggangKudaSumba]));

        Add(new BuildingDef(BuildingTypeId.PandaiBesiKeraton, FactionId.SuryaNusantara,
            new("Pandai Besi Keraton", "Royal Forge & Foundry"),
            new("Menempa Meriam Lantaka serta meningkatkan senjata keris dan zirah pasukan.",
                "Forges bronze Lantaka Cannons and empowers weapon & armor upgrades."),
            new ResourceBank(0, 120, 80, 140, 20), 12f, 820, 5, 2, 260f, 0, false, false, false, 0, 0f,
            "balai_prajurit", [UnitTypeId.MeriamLantaka]));

        Add(new BuildingDef(BuildingTypeId.CandiPenjaga, FactionId.SuryaNusantara,
            new("Candi Penjaga", "Guardian Stone Temple"),
            new("Menara pertahanan batu andesit yang menembakkan api suci ke musuh darat, laut, dan udara.",
                "Volcanic stone defense spire firing sacred flames at ground, naval, and aerial intruders."),
            new ResourceBank(0, 60, 110, 75, 10), 8f, 780, 7, 2, 340f, 0, false, false, true, 26, 270f,
            "candi_penjaga", []));

        Add(new BuildingDef(BuildingTypeId.DermagaNusantara, FactionId.SuryaNusantara,
            new("Dermaga Nusantara", "Nusantara Shipyard"),
            new("Membangun armada laut: Kapal Jong Majapahit, Kapal Sriwijaya, Lantaka Laut, dan Armada Laut Selatan.",
                "Constructs naval vessels: Jong Majapahit, Sriwijaya Trade Galley, Lantaka Gunboat, and sea beasts."),
            new ResourceBank(0, 180, 50, 120, 0), 11f, 1000, 4, 3, 340f, 4, true, true, true, 14, 200f,
            "dermaga_nusantara", [UnitTypeId.KapalSriwijaya, UnitTypeId.KapalJongMajapahit, UnitTypeId.LantakaLaut, UnitTypeId.ArmadaLautSelatan, UnitTypeId.KrakenNusantara]));

        Add(new BuildingDef(BuildingTypeId.Padepokan, FactionId.SuryaNusantara,
            new("Padepokan", "Mystic Sanctuary"),
            new("Tempat menempa kesaktian, memanggil kembali Pahlawan, dan menghasilkan Dupa Sakti.",
                "Mystic training ground that revives fallen Heroes and channels Sacred Incense."),
            new ResourceBank(40, 130, 80, 160, 40), 13f, 880, 4, 2, 310f, 4, false, false, false, 0, 0f,
            "pendopo_agung", [UnitTypeId.HeroGajahMada, UnitTypeId.HeroGatotkaca, UnitTypeId.HeroSiPitung]));

        Add(new BuildingDef(BuildingTypeId.IstanaSurya, FactionId.SuryaNusantara,
            new("Istana Surya", "Imperial Sun Palace"),
            new("Keajaiban arsitektur Majapahit. Memberi aura keberanian ke seluruh pasukan dan melatih unit elit.",
                "Majestic Majapahit imperial citadel granting global valor aura and elite hero summoning."),
            new ResourceBank(100, 260, 240, 320, 100), 22f, 2400, 8, 3, 450f, 16, false, true, true, 34, 300f,
            "istana_surya", [UnitTypeId.HeroGatotkaca, UnitTypeId.MeriamLantaka, UnitTypeId.Jawara]));

        Add(new BuildingDef(BuildingTypeId.AltarLautSelatan, FactionId.LautSelatan,
            new("Altar Laut Selatan", "Altar of the Southern Sea"),
            new("Memanggil Prajurit Ombak, Siluman Buaya, Ular Naga Laut, Penunggang Pari, dan Duyung Tempur.",
                "Summons Wave Warriors, Crocodile Shifters, Sea Serpents, Giant Manta Riders, and Battle Merfolk."),
            new ResourceBank(0, 130, 60, 120, 25), 11f, 1050, 5, 3, 300f, 4, false, false, true, 18, 220f,
            "candi_penjaga", [UnitTypeId.PrajuritOmbak, UnitTypeId.SilumanBuaya, UnitTypeId.UlarNagaLaut, UnitTypeId.PenunggangPariRaksasa, UnitTypeId.DuyungTempur]));

        Add(new BuildingDef(BuildingTypeId.KuilRangda, FactionId.LeakRangda,
            new("Kuil Rangda", "Temple of Rangda"),
            new("Pusat pemanggilan Leak Terbang, Pendeta Rangda, Barong Terkutuk, dan Calonarang.",
                "Dark Balinese sanctum summoning Flying Leaks, Rangda Priests, Cursed Barongs, and Calonarang."),
            new ResourceBank(0, 120, 70, 130, 45), 12f, 1020, 4, 3, 310f, 4, false, false, true, 22, 230f,
            "candi_penjaga", [UnitTypeId.LeakTerbang, UnitTypeId.RangdaPriest, UnitTypeId.BarongTerkutuk, UnitTypeId.Calonarang]));

        Add(new BuildingDef(BuildingTypeId.BalaiRimba, FactionId.AliansiHutan,
            new("Balai Rimba", "Great Jungle Longhouse"),
            new("Melatih Pemburu Dayak, Penunggang Enggang, Penjaga Hutan, Dukun Rimba, dan Orang Bunian.",
                "Trains Dayak Hunters, Hornbill Riders, Forest Wardens, Jungle Shamans, and Stealth Bunian."),
            new ResourceBank(20, 150, 30, 100, 15), 10f, 920, 4, 3, 320f, 4, false, false, false, 0, 0f,
            "lumbung_padi", [UnitTypeId.PemburuDayak, UnitTypeId.PenunggangEnggang, UnitTypeId.PenjagaHutan, UnitTypeId.DukunRimba, UnitTypeId.OrangBunian]));

        Add(new BuildingDef(BuildingTypeId.CandiRetakan, FactionId.NeutralMythic,
            new("Candi Retakan Jagat", "Jagat Raya Rift Monolith"),
            new("Monolit purba penghubung alam gaib yang memancarkan Dupa Sakti.",
                "Ancient monolith channeling raw dimensional energy and Sacred Incense."),
            new ResourceBank(0, 0, 200, 200, 150), 15f, 1800, 7, 3, 380f, 0, false, false, true, 30, 260f,
            "candi_penjaga", [UnitTypeId.Banaspati, UnitTypeId.ButoIjo, UnitTypeId.GarudaPurba]));

        // === EXPANSION BUILDINGS ===
        Add(new BuildingDef(BuildingTypeId.KratonSriwijaya, FactionId.Sriwijaya,
            new("Kraton Armada Sriwijaya", "Sriwijaya Admiralty Hall"),
            new("Melatih Laksamana Sriwijaya, Pemanah Keraton, dan mendukung teknologi Kapal Api Melayu.",
                "Trains Sriwijaya Admirals, Royal Archers, and unlocks Malay Fire-Ship ordnance."),
            new ResourceBank(0, 150, 50, 120, 15), 11f, 1080, 5, 3, 310f, 4, false, false, true, 18, 220f,
            "balai_prajurit", [UnitTypeId.LaksamanaSriwijaya, UnitTypeId.PemanahKeraton, UnitTypeId.MeriamLantaka]));

        Add(new BuildingDef(BuildingTypeId.LaminKutai, FactionId.KutaiBorneo,
            new("Lamin Agung Kutai", "Great Kutai Longhouse"),
            new("Melatih Ksatria Yupa Kutai, Pemburu Dayak, dan Pawang Sungai Mahakam.",
                "Trains Kutai Yupa Halberdiers, Dayak Hunters, and Mahakam River Shamans."),
            new ResourceBank(20, 145, 35, 110, 15), 10f, 980, 5, 3, 320f, 4, false, true, false, 0, 0f,
            "lumbung_padi", [UnitTypeId.KsatriaYupaKutai, UnitTypeId.PemburuDayak, UnitTypeId.PawangSungai, UnitTypeId.PenunggangEnggang]));

        Add(new BuildingDef(BuildingTypeId.BentengRempahMaluku, FactionId.MalukuTimur,
            new("Benteng Rempah Ternate", "Ternate Spice Citadel"),
            new("Benteng meriam penghasil Emas Cengkih yang melatih Prajurit Asmat & Roh Cenderawasih.",
                "Fortified cannon stronghold generating Spice Gold and training Asmat Warriors & Bird-of-Paradise Spirits."),
            new ResourceBank(0, 140, 90, 130, 20), 11f, 1150, 6, 3, 340f, 4, false, true, true, 24, 250f,
            "balai_prajurit", [UnitTypeId.PrajuritAsmat, UnitTypeId.PemanahKeraton, UnitTypeId.RohCenderawasih, UnitTypeId.MeriamLantaka]));
    }

    private static void InitUnits()
    {
        void Add(UnitDef u) => Units[u.Id] = u;

        // Shared Worker
        Add(new UnitDef(UnitTypeId.Pekerja, FactionId.SuryaNusantara,
            new("Pekerja Nusantara", "Nusantara Worker"),
            new("Mengumpulkan Pangan, Kayu, Batu, Emas, dan Dupa Sakti serta mendirikan bangunan kerajaan.",
                "Gathers Food, Timber, Stone, Gold, and Sacred Incense, and constructs kingdom structures."),
            UnitDomain.Land, UnitRole.Worker, new(40, 0, 0, 40, 0), 1, 5f,
            85, 0, 78f, 6, 22f, 1.3f, 0, 210f, 12f, 0f, 0, "jawara", null));

        // === KERAJAAN SURYA NUSANTARA ===
        Add(new UnitDef(UnitTypeId.Jawara, FactionId.SuryaNusantara,
            new("Jawara", "Jawara Champion"),
            new("Pendekar tangguh bersenjata keris dan perisai surya, tulang punggung infanteri Nusantara.",
                "Resilient frontline swordsman wielding curved keris and golden Surya shield."),
            UnitDomain.Land, UnitRole.Melee, new(55, 10, 0, 65, 0), 1, 6f,
            155, 0, 86f, 18, 24f, 1.05f, 3, 220f, 13f, 0f, 0, "jawara", null));

        Add(new UnitDef(UnitTypeId.PrajuritTombak, FactionId.SuryaNusantara,
            new("Prajurit Tombak", "Nusantara Spearman"),
            new("Pasukan tombak panjang efektif menahan kavaleri dan monster raksasa.",
                "Disciplined polearm infantry excelling against cavalry charges and giant beasts."),
            UnitDomain.Land, UnitRole.Melee, new(45, 25, 0, 50, 0), 1, 5.5f,
            130, 0, 88f, 16, 36f, 1.15f, 2, 225f, 13f, 0f, 0, "jawara", null));

        Add(new UnitDef(UnitTypeId.PemanahKeraton, FactionId.SuryaNusantara,
            new("Pemanah Keraton", "Royal Keraton Archer"),
            new("Pemanah elit istana dengan panah api yang mampu menjatuhkan unit udara.",
                "Elite palace archer firing blazing arrows capable of striking ground and flying enemies."),
            UnitDomain.Land, UnitRole.Ranged, new(45, 45, 0, 60, 0), 1, 6.5f,
            105, 0, 84f, 17, 175f, 1.25f, 1, 270f, 12f, 0f, 1, "pemanah_keraton", null));

        Add(new UnitDef(UnitTypeId.PenunggangKudaSumba, FactionId.SuryaNusantara,
            new("Penunggang Kuda Sumba", "Sumba Sandalwood Cavalry"),
            new("Kavaleri cepat berkuda Sumba untuk serbuan kilat dan menggempur barisan pemanah.",
                "Swift Sumba warhorse cavalry ideal for flanking strikes and breaking archer lines."),
            UnitDomain.Land, UnitRole.Cavalry, new(85, 20, 0, 110, 0), 2, 9f,
            235, 0, 124f, 26, 28f, 1.0f, 4, 260f, 16f, 0f, 0, "jawara", null));

        Add(new UnitDef(UnitTypeId.MeriamLantaka, FactionId.SuryaNusantara,
            new("Meriam Lantaka", "Bronze Lantaka Cannon"),
            new("Artileri perunggu khas Nusantara dengan daya ledak area menghancurkan benteng dan kerumunan.",
                "Authentic Nusantara bronze swivel artillery dealing heavy splash siege damage."),
            UnitDomain.Land, UnitRole.Siege, new(40, 110, 60, 150, 10), 3, 13f,
            240, 0, 56f, 52, 250f, 2.5f, 3, 290f, 18f, 58f, 2, "meriam_lantaka", null));

        Add(new UnitDef(UnitTypeId.KapalJongMajapahit, FactionId.SuryaNusantara,
            new("Kapal Jong Majapahit", "Majapahit Jong Warship"),
            new("Kapal perang raksasa berlapis jati dengan meriam lambung ganda, penguasa lautan Nusantara.",
                "Colossal multi-masted Javanese teak warship delivering devastating broadside cannon fire."),
            UnitDomain.Naval, UnitRole.Warship, new(60, 190, 20, 180, 0), 3, 14f,
            560, 0, 84f, 44, 235f, 1.9f, 6, 340f, 24f, 46f, 2, "jong_majapahit", null));

        Add(new UnitDef(UnitTypeId.KapalSriwijaya, FactionId.SuryaNusantara,
            new("Kapal Sriwijaya", "Sriwijaya Trade Galley"),
            new("Kapal cepat maritim yang memanen Emas dari jalur perdagangan antar pulau sekaligus mengintai laut.",
                "Agile maritime galley that harvests Gold along island trade routes and scouts enemy shores."),
            UnitDomain.Naval, UnitRole.TradeShip, new(30, 110, 0, 90, 0), 2, 9f,
            280, 0, 108f, 16, 160f, 1.4f, 3, 330f, 19f, 0f, 1, "jong_majapahit", null));

        Add(new UnitDef(UnitTypeId.LantakaLaut, FactionId.SuryaNusantara,
            new("Lantaka Laut", "Coastal Lantaka Gunboat"),
            new("Kapal artileri pesisir jarak jauh untuk membombardir pertahanan pantai musuh.",
                "Long-range bombardment vessel engineered to shell coastal Candi forts."),
            UnitDomain.Naval, UnitRole.Warship, new(40, 140, 40, 145, 10), 2, 11f,
            340, 0, 76f, 38, 275f, 2.2f, 4, 330f, 20f, 54f, 2, "jong_majapahit", null));

        // === KERAJAAN LAUT SELATAN ===
        Add(new UnitDef(UnitTypeId.PrajuritOmbak, FactionId.LautSelatan,
            new("Prajurit Ombak", "Tidal Wave Warrior"),
            new("Infanteri amfibi bersenjata tombak karang yang dapat menyeberangi lautan dan daratan.",
                "Amphibious coral-spear vanguard seamlessly assaulting from ocean depths onto beaches."),
            UnitDomain.Amphibious, UnitRole.Melee, new(50, 15, 0, 60, 5), 1, 6f,
            150, 0, 92f, 18, 28f, 1.05f, 3, 230f, 13f, 0f, 0, "siluman_buaya", null));

        Add(new UnitDef(UnitTypeId.SilumanBuaya, FactionId.LautSelatan,
            new("Siluman Buaya", "Emerald Crocodile Shifter"),
            new("Pejuang buaya raksasa berlapis sisik zamrud dengan rahang mematikan dan ketahanan tinggi.",
                "Heavily armored emerald crocodile brute tearing through frontline shields."),
            UnitDomain.Amphibious, UnitRole.Melee, new(75, 20, 15, 95, 15), 2, 8.5f,
            265, 0, 86f, 28, 28f, 1.2f, 5, 235f, 16f, 0f, 0, "siluman_buaya", null));

        Add(new UnitDef(UnitTypeId.UlarNagaLaut, FactionId.LautSelatan,
            new("Ular Naga Laut", "Oceanic Naga Serpent"),
            new("Naga laut mistis yang menyemburkan pusaran air bertekanan tinggi ke darat maupun laut.",
                "Mystical sea serpent spitting high-pressure emerald water surges at coastal foes."),
            UnitDomain.Naval, UnitRole.Warship, new(60, 90, 0, 130, 30), 2, 10f,
            340, 0, 98f, 30, 210f, 1.5f, 4, 310f, 20f, 32f, 3, "armada_laut_selatan", null));

        Add(new UnitDef(UnitTypeId.PenunggangPariRaksasa, FactionId.LautSelatan,
            new("Penunggang Pari Raksasa", "Giant Manta Rider"),
            new("Pengintai dan penyerbu cepat yang meluncur di atas ombak dengan lembing zamrud.",
                "Lightning-fast coastal raider gliding across waves with emerald javelins."),
            UnitDomain.Amphibious, UnitRole.Cavalry, new(70, 30, 0, 105, 15), 2, 8f,
            195, 0, 126f, 22, 135f, 1.15f, 2, 300f, 15f, 0f, 3, "siluman_buaya", null));

        Add(new UnitDef(UnitTypeId.DuyungTempur, FactionId.LautSelatan,
            new("Duyung Tempur", "Battle Siren"),
            new("Penyihir laut yang meluncurkan gelombang suara merusak sekaligus menyembuhkan sekutu terdekat.",
                "Mystic sea siren hurling sonic tide bolts while soothing nearby allied wounds."),
            UnitDomain.Amphibious, UnitRole.Caster, new(55, 15, 0, 85, 25), 2, 8f,
            145, 120, 92f, 21, 185f, 1.3f, 2, 275f, 13f, 28f, 3, "siluman_buaya", null));

        Add(new UnitDef(UnitTypeId.ArmadaLautSelatan, FactionId.LautSelatan,
            new("Armada Laut Selatan", "Southern Sea Ghost Warship"),
            new("Kapal hantu bercahaya zamrud yang menembakkan meriam kabut samudra.",
                "Bioluminescent emerald phantom warship unleashing cursed tidal barrages."),
            UnitDomain.Naval, UnitRole.Warship, new(50, 160, 20, 170, 30), 3, 13f,
            520, 0, 92f, 42, 240f, 1.8f, 5, 340f, 24f, 48f, 3, "armada_laut_selatan", null));

        Add(new UnitDef(UnitTypeId.KrakenNusantara, FactionId.LautSelatan,
            new("Kraken Nusantara", "Nusantara Leviathan Kraken"),
            new("Monster samudra raksasa yang sanggup meremukkan kapal Jong dan mengguncang pelabuhan.",
                "Titanic abyssal sea monster crushing Jong warships and shattering enemy docks."),
            UnitDomain.Naval, UnitRole.Siege, new(120, 100, 0, 260, 90), 4, 18f,
            920, 0, 74f, 64, 150f, 2.0f, 7, 330f, 26f, 65f, 3, "kraken_nusantara", null));

        // === PASUKAN LEAK & RANGDA ===
        Add(new UnitDef(UnitTypeId.LeakTerbang, FactionId.LeakRangda,
            new("Leak Terbang", "Flying Leak Spirit"),
            new("Roh gelap melayang di udara yang menyerang dengan kobaran api ungu melintasi pulau dan laut.",
                "Airborne dark Balinese spirit soaring over oceans and cliffs to incinerate enemies."),
            UnitDomain.Air, UnitRole.Ranged, new(45, 0, 0, 85, 25), 2, 7.5f,
            135, 0, 118f, 22, 145f, 1.2f, 1, 310f, 14f, 24f, 4, "leak_terbang", null));

        Add(new UnitDef(UnitTypeId.RangdaPriest, FactionId.LeakRangda,
            new("Pendeta Rangda", "Rangda Cult Priest"),
            new("Penyihir kegelapan yang melemparkan kutukan mematikan dan melemahkan zirah lawan.",
                "Dark cultist casting area curses that sear flesh and weaken enemy resolve."),
            UnitDomain.Land, UnitRole.Caster, new(50, 20, 0, 90, 30), 2, 8f,
            140, 140, 82f, 24, 190f, 1.45f, 1, 275f, 13f, 36f, 4, "leak_terbang", null));

        Add(new UnitDef(UnitTypeId.BarongTerkutuk, FactionId.LeakRangda,
            new("Barong Terkutuk", "Cursed Barong Beast"),
            new("Makhluk mitologi yang terkorupsi Retakan, menjadi pendobrak jarak dekat yang mengerikan.",
                "Mythic guardian twisted by Rift corruption into a ferocious frontline juggernaut."),
            UnitDomain.Land, UnitRole.Melee, new(90, 25, 30, 130, 35), 3, 10f,
            340, 0, 94f, 34, 30f, 1.15f, 5, 245f, 17f, 24f, 0, "leak_terbang", null));

        Add(new UnitDef(UnitTypeId.Calonarang, FactionId.LeakRangda,
            new("Calonarang", "Calonarang Dread Archmage"),
            new("Penyihir agung legendaris yang memanggil badai api kutukan dan meruntuhkan benteng.",
                "Legendary arch-sorceress unleashing devastating cursed firestorms against armies and forts."),
            UnitDomain.Land, UnitRole.Siege, new(70, 30, 20, 165, 65), 3, 12.5f,
            260, 200, 84f, 46, 225f, 1.95f, 3, 305f, 16f, 58f, 4, "leak_terbang", null));

        // === ALIANSI HUTAN NUSANTARA ===
        Add(new UnitDef(UnitTypeId.PemburuDayak, FactionId.AliansiHutan,
            new("Pemburu Dayak", "Dayak Jungle Hunter"),
            new("Pejuang tangkas bersumpit beracun dan mandau tajam, mematikan di medan hutan.",
                "Agile Borneo hunter striking swiftly with venom blowdarts and razor mandau blades."),
            UnitDomain.Land, UnitRole.Ranged, new(45, 35, 0, 55, 0), 1, 6f,
            125, 0, 96f, 19, 170f, 1.15f, 2, 285f, 13f, 0f, 6, "pemburu_dayak", null));

        Add(new UnitDef(UnitTypeId.PenunggangEnggang, FactionId.AliansiHutan,
            new("Penunggang Enggang", "Hornbill Sky Rider"),
            new("Penunggang burung Enggang raksasa yang mengintai kepulauan dan menyergap dari langit.",
                "Airborne Borneo rider soaring atop giant hornbills to raid across islands."),
            UnitDomain.Air, UnitRole.Cavalry, new(75, 45, 0, 110, 15), 2, 9f,
            190, 0, 128f, 25, 135f, 1.15f, 2, 345f, 15f, 0f, 6, "garuda_purba", null));

        Add(new UnitDef(UnitTypeId.PenjagaHutan, FactionId.AliansiHutan,
            new("Penjaga Hutan", "Ancient Forest Warden"),
            new("Ksatria perisai talawang raksasa yang menahan gempuran berat musuh.",
                "Stalwart talawang-shielded champion anchoring the forest line against heavy assaults."),
            UnitDomain.Land, UnitRole.Melee, new(70, 45, 15, 85, 5), 2, 8f,
            270, 0, 82f, 24, 28f, 1.1f, 5, 235f, 15f, 0f, 0, "pemburu_dayak", null));

        Add(new UnitDef(UnitTypeId.DukunRimba, FactionId.AliansiHutan,
            new("Dukun Rimba", "Jungle Spirit Shaman"),
            new("Pemanggil roh leluhur yang memperkuat sekutu dan melempar kilat rimba.",
                "Ancestral spirit medium bolstering allies and striking foes with emerald spirit bolts."),
            UnitDomain.Land, UnitRole.Caster, new(50, 30, 0, 85, 25), 2, 8.5f,
            155, 150, 86f, 22, 185f, 1.35f, 2, 285f, 13f, 34f, 6, "pemburu_dayak", null));

        Add(new UnitDef(UnitTypeId.OrangBunian, FactionId.AliansiHutan,
            new("Orang Bunian", "Bunian Phantom Assassin"),
            new("Makhluk halus rimba yang samar dari penglihatan musuh dan menghantam cepat dari bayangan.",
                "Elusive woodland spirit assassin delivering lethal ambush strikes from the mist."),
            UnitDomain.Land, UnitRole.Melee, new(60, 20, 0, 105, 30), 2, 8.5f,
            160, 0, 118f, 34, 30f, 0.85f, 2, 300f, 12f, 0f, 0, "pemburu_dayak", null));

        // === NEUTRAL MYTHIC MONSTERS & WORLD BOSS ===
        Add(new UnitDef(UnitTypeId.GarudaPurba, FactionId.NeutralMythic,
            new("Garuda Purba", "Primordial Garuda"),
            new("Penguasa langit Nusantara purba bersayap api keemasan.",
                "Ancient golden-winged sovereign of the Nusantara skies."),
            UnitDomain.Air, UnitRole.Monster, new(0, 0, 0, 0, 0), 0, 0f,
            680, 0, 114f, 44, 145f, 1.35f, 5, 360f, 22f, 42f, 7, "garuda_purba", null));

        Add(new UnitDef(UnitTypeId.NagaBesukih, FactionId.NeutralMythic,
            new("Naga Besukih", "Naga Besukih"),
            new("Naga suci penjaga Gunung Agung yang menyemburkan api permata.",
                "Sacred dragon guardian of Mount Agung breathing jeweled fire."),
            UnitDomain.Amphibious, UnitRole.Monster, new(0, 0, 0, 0, 0), 0, 0f,
            760, 0, 86f, 48, 175f, 1.55f, 6, 320f, 22f, 48f, 7, "armada_laut_selatan", null));

        Add(new UnitDef(UnitTypeId.ButoIjo, FactionId.NeutralMythic,
            new("Buto Ijo", "Buto Ijo Giant"),
            new("Raksasa hijau pemegang gada batu yang menjaga harta dan tambang emas purba.",
                "Towering green giant wielding a volcanic stone club around ancient gold veins."),
            UnitDomain.Land, UnitRole.Monster, new(0, 0, 0, 0, 0), 0, 0f,
            520, 0, 74f, 38, 34f, 1.4f, 5, 250f, 20f, 32f, 0, "siluman_buaya", null));

        Add(new UnitDef(UnitTypeId.GenderuwoAgung, FactionId.NeutralMythic,
            new("Genderuwo Agung", "Elder Genderuwo"),
            new("Penguasa bayangan rimba yang meneror prajurit di malam hari.",
                "Colossal forest shadow fiend haunting ancient banyan groves."),
            UnitDomain.Land, UnitRole.Monster, new(0, 0, 0, 0, 0), 0, 0f,
            460, 0, 82f, 35, 32f, 1.25f, 4, 260f, 18f, 24f, 0, "leak_terbang", null));

        Add(new UnitDef(UnitTypeId.HarimauJadiJadian, FactionId.NeutralMythic,
            new("Harimau Jadi-Jadian", "Mystic Weretiger"),
            new("Siluman harimau Sumatra-Jawa yang sangat cepat dan mematikan.",
                "Ferocious shapeshifting tiger spirit stalking mountain passes."),
            UnitDomain.Land, UnitRole.Monster, new(0, 0, 0, 0, 0), 0, 0f,
            340, 0, 128f, 32, 26f, 0.9f, 3, 270f, 15f, 0f, 0, "pemburu_dayak", null));

        Add(new UnitDef(UnitTypeId.Banaspati, FactionId.NeutralMythic,
            new("Banaspati", "Banaspati Flame Wraith"),
            new("Bola api mistis melayang yang membakar segala yang mendekati Retakan.",
                "Hovering volcanic flame wraith scorching all who near the Jagat Raya rifts."),
            UnitDomain.Air, UnitRole.Monster, new(0, 0, 0, 0, 0), 0, 0f,
            310, 0, 104f, 34, 165f, 1.3f, 2, 290f, 15f, 38f, 7, "leak_terbang", null));

        Add(new UnitDef(UnitTypeId.BataraKala, FactionId.NeutralMythic,
            new("Batara Kala — Bos Dunia", "Batara Kala — World Boss"),
            new("Dewa waktu dan kehancuran yang bangkit dari Retakan Jagat Raya. Membutuhkan seluruh kekuatan Nusantara untuk menaklukkannya.",
                "Colossal god of time and ruin emerging from the Jagat Raya Rift. Requires united armies and Heroes to defeat."),
            UnitDomain.Amphibious, UnitRole.WorldBoss, new(0, 0, 0, 0, 0), 0, 0f,
            3600, 500, 72f, 88, 195f, 1.65f, 9, 420f, 30f, 88f, 7, "leak_terbang", "batara_kala"));

        // === HEROES ===
        Add(new UnitDef(UnitTypeId.HeroGajahMada, FactionId.SuryaNusantara,
            new("Mahapatih Gajah Mada", "Grand Vizier Gajah Mada"),
            new("Panglima legendaris Majapahit pemegang Sumpah Palapa. Menginspirasi seluruh pasukan dengan aura komando dan tebasan Keris Surya.",
                "Legendary Majapahit supreme commander. Inspires nearby forces with the Palapa Oath and unleashes golden Keris shockwaves."),
            UnitDomain.Land, UnitRole.Hero, new(120, 60, 0, 260, 60), 3, 16f,
            680, 240, 102f, 44, 34f, 0.95f, 7, 340f, 18f, 26f, 0, "jawara", "gajah_mada",
            [
                new HeroSkillDef("palapa", 'Q', new("Sumpah Palapa", "Palapa Oath"),
                    new("Memulihkan HP dan meningkatkan serangan seluruh sekutu di sekitar.", "Heals and empowers all nearby allied forces."),
                    14f, 15, 220f, 120f, SkillEffectKind.WarCryAura),
                new HeroSkillDef("amuk", 'W', new("Amuk Keris Surya", "Solar Keris Shockwave"),
                    new("Meledakkan gelombang api keris yang melukai semua musuh di area.", "Unleashes a golden keris blast damaging all enemies in range."),
                    10f, 10, 155f, 135f, SkillEffectKind.ShockwaveStrike),
                new HeroSkillDef("bantuan", 'E', new("Panggil Bhayangkara", "Summon Bhayangkara"),
                    new("Memanggil 3 pengawal Jawara elit Majapahit ke medan perang.", "Summons 3 elite Majapahit Jawara royal guards."),
                    24f, 25, 110f, 3f, SkillEffectKind.SummonGuardians)
            ]));

        Add(new UnitDef(UnitTypeId.HeroGatotkaca, FactionId.SuryaNusantara,
            new("Raden Gatotkaca", "Prince Gatotkaca"),
            new("Satria Pringgadani berotot kawat bertulang besi yang terbang membelah langit Nusantara.",
                "Flying warrior of wire muscles and iron bones descending like thunder upon enemy ranks."),
            UnitDomain.Air, UnitRole.Hero, new(120, 40, 40, 280, 80), 3, 18f,
            740, 220, 126f, 50, 40f, 0.95f, 8, 370f, 18f, 34f, 5, "garuda_purba", "gatotkaca",
            [
                new HeroSkillDef("brajamusti", 'Q', new("Hantaman Brajamusti", "Brajamusti Thunder Slam"),
                    new("Menghantam bumi dengan petir emas berkekuatan besar.", "Slams down with golden lightning devastating surrounding foes."),
                    11f, 15, 175f, 165f, SkillEffectKind.ShockwaveStrike),
                new HeroSkillDef("ototkawat", 'W', new("Otot Kawat Tulang Besi", "Iron Bone Invulnerability"),
                    new("Memulihkan 240 HP dan memperkuat pertahanan sementara.", "Restores 240 HP and fortifies heroic resilience."),
                    16f, 15, 120f, 240f, SkillEffectKind.IronShield),
                new HeroSkillDef("antakusuma", 'E', new("Sinar Antakusuma", "Antakusuma Starburst"),
                    new("Memancarkan aura semangat tempur kepada pasukan Nusantara.", "Radiates starlight rallying nearby allied troops."),
                    18f, 20, 240f, 110f, SkillEffectKind.WarCryAura)
            ]));

        Add(new UnitDef(UnitTypeId.HeroSiPitung, FactionId.SuryaNusantara,
            new("Si Pitung", "Si Pitung of Betawi"),
            new("Pendekar rakyat legendaris dengan golok kilat dan jurus silat mematikan.",
                "Legendary people's champion armed with lightning-fast golok silat strikes."),
            UnitDomain.Land, UnitRole.Hero, new(100, 40, 0, 220, 40), 3, 14f,
            580, 200, 116f, 46, 30f, 0.8f, 5, 340f, 16f, 0f, 0, "jawara", "si_pitung",
            [
                new HeroSkillDef("silat", 'Q', new("Jurus Golok Kilat", "Lightning Golok Flurry"),
                    new("Tebasan silat cepat melukai semua lawan di sekeliling.", "Rapid silat whirlwind slicing all adjacent enemies."),
                    9f, 10, 130f, 140f, SkillEffectKind.ShockwaveStrike),
                new HeroSkillDef("rakyat", 'W', new("Rakyat Bersatu", "People United"),
                    new("Memanggil 3 Jawara milisi rakyat ke samping Si Pitung.", "Rallies 3 Jawara militia fighters to Si Pitung's side."),
                    22f, 20, 100f, 3f, SkillEffectKind.SummonGuardians),
                new HeroSkillDef("kebal", 'E', new("Ilmu Rawa Rontek", "Rawa Rontek Vigor"),
                    new("Menyembuhkan luka tempur seketika.", "Instantly mends battle wounds with ancient martial vigor."),
                    15f, 15, 90f, 220f, SkillEffectKind.IronShield)
            ]));

        Add(new UnitDef(UnitTypeId.HeroNyaiRoroKidul, FactionId.LautSelatan,
            new("Nyai Roro Kidul", "Queen Nyai Roro Kidul"),
            new("Ratu Penguasa Laut Selatan. Mengendalikan tsunami zamrud dan armada gaib samudra.",
                "Sovereign Queen of the Southern Sea commanding emerald tsunamis and oceanic legions."),
            UnitDomain.Amphibious, UnitRole.Hero, new(100, 60, 0, 280, 90), 3, 18f,
            720, 320, 108f, 46, 205f, 1.1f, 6, 360f, 19f, 44f, 3, "armada_laut_selatan", "nyai_roro_kidul",
            [
                new HeroSkillDef("tsunami", 'Q', new("Tsunami Laut Selatan", "Southern Sea Tsunami"),
                    new("Menerjang musuh dengan gelombang zamrud raksasa.", "Sweeps enemies away in a crushing emerald tidal surge."),
                    12f, 15, 200f, 165f, SkillEffectKind.TidalWave),
                new HeroSkillDef("samudra", 'W', new("Panggilan Samudra", "Call of the Abyss"),
                    new("Memanggil 3 Prajurit Ombak dari kedalaman laut.", "Summons 3 Wave Warriors from the ocean depths."),
                    22f, 25, 120f, 3f, SkillEffectKind.SummonGuardians),
                new HeroSkillDef("kabut", 'E', new("Restu Ratu Kidul", "Queen's Jade Blessing"),
                    new("Memulihkan pasukan Laut Selatan di sekitar.", "Rejuvenates nearby Southern Sea forces."),
                    16f, 15, 220f, 160f, SkillEffectKind.WarCryAura)
            ]));

        Add(new UnitDef(UnitTypeId.HeroNyiBlorong, FactionId.LautSelatan,
            new("Nyi Blorong", "Empress Nyi Blorong"),
            new("Panglima ular zamrud pembawa kekayaan emas dan bisa mematikan.",
                "Emerald serpent commander wielding deadly venom strikes and mystic allure."),
            UnitDomain.Amphibious, UnitRole.Hero, new(100, 40, 0, 260, 75), 3, 16f,
            640, 260, 112f, 48, 150f, 1.0f, 5, 340f, 18f, 30f, 3, "siluman_buaya", "nyi_blorong",
            [
                new HeroSkillDef("bisa", 'Q', new("Gelombang Bisa Emas", "Golden Venom Wave"),
                    new("Menyerang musuh dalam area dengan racun zamrud.", "Bathes nearby foes in emerald serpent venom."),
                    11f, 15, 165f, 145f, SkillEffectKind.TidalWave),
                new HeroSkillDef("pengawal", 'W', new("Ular Penjaga", "Serpent Guard"),
                    new("Memanggil 2 Siluman Buaya pengawal.", "Summons 2 Crocodile Shifter bodyguards."),
                    24f, 25, 110f, 2f, SkillEffectKind.SummonGuardians),
                new HeroSkillDef("sisik", 'E', new("Sisik Permata", "Jeweled Scales"),
                    new("Memulihkan ketahanan Nyi Blorong.", "Restores Nyi Blorong's vitality."),
                    15f, 15, 100f, 200f, SkillEffectKind.IronShield)
            ]));

        Add(new UnitDef(UnitTypeId.HeroJakaTarubGelap, FactionId.LautSelatan,
            new("Jaka Tarub Gelap", "Shadow Jaka Tarub"),
            new("Pemanah terkutuk yang memburu lawan dari kabut pantai dengan panah bayangan.",
                "Cursed coastal marksman hunting foes from the sea mist with shadow arrows."),
            UnitDomain.Land, UnitRole.Hero, new(90, 60, 0, 230, 50), 3, 15f,
            560, 200, 110f, 48, 220f, 0.95f, 4, 360f, 16f, 24f, 4, "pemanah_keraton", "si_pitung",
            [
                new HeroSkillDef("panahkabut", 'Q', new("Hujan Panah Mistis", "Mystic Arrow Volley"),
                    new("Menghujani area dengan panah energi gelap.", "Rains dark mystic arrows across target area."),
                    10f, 15, 165f, 150f, SkillEffectKind.DarkCurse),
                new HeroSkillDef("bayangan", 'W', new("Langkah Kabut", "Mist Stride"),
                    new("Memulihkan energi dan kesehatan.", "Recovers health and shadow focus."),
                    15f, 10, 90f, 190f, SkillEffectKind.IronShield)
            ]));

        Add(new UnitDef(UnitTypeId.HeroRangda, FactionId.LeakRangda,
            new("Ratu Rangda", "Queen Rangda"),
            new("Ratu ilmu hitam penguasa Leak dan kutukan Calonarang.",
                "Sovereign dark sorceress commanding Leak spirits and devastating ancient curses."),
            UnitDomain.Land, UnitRole.Hero, new(80, 40, 20, 270, 100), 3, 17f,
            660, 340, 98f, 50, 210f, 1.15f, 5, 360f, 19f, 52f, 4, "leak_terbang", "rangda",
            [
                new HeroSkillDef("kutukan", 'Q', new("Kutukan Calonarang", "Curse of Calonarang"),
                    new("Meledakkan api kutukan ungu yang meluluhlantakkan barisan musuh.", "Detonates violet cursed flames shattering enemy lines."),
                    11f, 15, 195f, 175f, SkillEffectKind.DarkCurse),
                new HeroSkillDef("panggilleak", 'W', new("Bangkitkan Leak", "Awaken Flying Leaks"),
                    new("Memanggil 3 Leak Terbang dari alam roh.", "Summons 3 Flying Leaks from the spirit world."),
                    22f, 25, 120f, 3f, SkillEffectKind.SummonGuardians),
                new HeroSkillDef("apiabdi", 'E', new("Api Pengorbanan", "Sacrificial Flame"),
                    new("Menyerap energi gaib untuk memulihkan sekutu kegelapan.", "Draws mystic fire to mend nearby dark forces."),
                    16f, 15, 200f, 150f, SkillEffectKind.WarCryAura)
            ]));

        Add(new UnitDef(UnitTypeId.HeroPanglimaDayak, FactionId.AliansiHutan,
            new("Panglima Burung Dayak", "Dayak Hornbill Warlord"),
            new("Panglima agung rimba Kalimantan pemegang Mandau keramat dan perisai Talawang.",
                "Supreme warlord of Kalimantan wielding sacred Mandau and ancestral Talawang shield."),
            UnitDomain.Land, UnitRole.Hero, new(100, 80, 0, 240, 60), 3, 16f,
            670, 240, 112f, 48, 36f, 0.9f, 6, 360f, 18f, 30f, 0, "pemburu_dayak", "panglima_dayak",
            [
                new HeroSkillDef("mandau", 'Q', new("Tebasan Mandau Terbang", "Flying Mandau Whirl"),
                    new("Memutar Mandau keramat yang menyabet semua musuh di sekitar.", "Unleashes spinning sacred mandau blades against surrounding foes."),
                    10f, 12, 165f, 155f, SkillEffectKind.ShockwaveStrike),
                new HeroSkillDef("rohrimba", 'W', new("Seruan Roh Rimba", "Call of Jungle Spirits"),
                    new("Memanggil 3 Pemburu Dayak penyergap.", "Calls 3 elite Dayak Hunters from the canopy."),
                    22f, 20, 120f, 3f, SkillEffectKind.SummonGuardians),
                new HeroSkillDef("totem", 'E', new("Restu Leluhur Borneo", "Borneo Ancestral Blessing"),
                    new("Memulihkan dan mengobarkan semangat pasukan hutan.", "Heals and rallies all nearby Forest Alliance warriors."),
                    15f, 15, 230f, 150f, SkillEffectKind.WarCryAura)
            ]));

        // === EXP-01: RISE OF SRIWIJAYA UNITS & HERO ===
        Add(new UnitDef(UnitTypeId.LaksamanaSriwijaya, FactionId.Sriwijaya,
            new("Laksamana Sriwijaya", "Sriwijaya Marine Admiral"),
            new("Ksatria amfibi elit Palembang bersenjata tombak emas yang lincah di darat maupun pesisir.",
                "Elite Palembang amphibious marine excelling in both coastal landings and melee clashes."),
            UnitDomain.Amphibious, UnitRole.Melee, new(60, 20, 0, 80, 10), 2, 7.5f,
            210, 0, 98f, 24, 30f, 1.0f, 4, 260f, 14f, 0f, 0, "jawara", null));

        Add(new UnitDef(UnitTypeId.KapalApiMelayu, FactionId.Sriwijaya,
            new("Kapal Api Melayu", "Malay Fire-Ship"),
            new("Kapal perang penyembur api naga Sriwijaya yang membakar armada musuh dan benteng pantai!",
                "Legendary Sriwijaya incendiary warship blasting streams of blazing dragon-fire across enemy fleets!"),
            UnitDomain.Naval, UnitRole.Warship, new(50, 150, 20, 160, 20), 3, 12f,
            450, 0, 104f, 46, 215f, 1.45f, 5, 340f, 23f, 56f, 8, "kapal_api_melayu", null));

        Add(new UnitDef(UnitTypeId.KapalBorobudur, FactionId.Sriwijaya,
            new("Kapal Borobudur", "Borobudur Heavy Warship"),
            new("Kapal layar cadik raksasa berlapis kayu jati dengan meriam jarak jauh nan kokoh.",
                "Massive outrigger armored flagship unleashing long-range siege broadsides."),
            UnitDomain.Naval, UnitRole.Warship, new(70, 210, 40, 200, 15), 3, 14.5f,
            660, 0, 86f, 50, 265f, 2.0f, 7, 360f, 25f, 52f, 2, "jong_majapahit", null));

        Add(new UnitDef(UnitTypeId.HeroDapuntaHyang, FactionId.Sriwijaya,
            new("Dapunta Hyang Sri Jayanasa", "Emperor Dapunta Hyang"),
            new("Pendiri Kemaharajaan Sriwijaya. Memimpin armada laut dengan aura maritim dan badai api Selat Malaka.",
                "Founder of the Sriwijaya Empire commanding maritime supremacy and flaming Malacca broadsides."),
            UnitDomain.Amphibious, UnitRole.Hero, new(110, 80, 0, 270, 70), 3, 16f,
            710, 260, 108f, 46, 175f, 1.0f, 7, 360f, 18f, 36f, 8, "kapal_api_melayu", "dapunta_hyang",
            [
                new HeroSkillDef("kedukan", 'Q', new("Prasasti Kedukan Bukit", "Kedukan Bukit Rally"),
                    new("Mengobarkan semangat dan memulihkan seluruh pasukan & kapal di sekitar.", "Heals and empowers all nearby troops and warships."),
                    14f, 15, 240f, 145f, SkillEffectKind.WarCryAura),
                new HeroSkillDef("badaiapi", 'W', new("Badai Api Selat", "Malacca Firestorm"),
                    new("Membakar area luas dengan kobaran api Melayu.", "Engulfs target zone in blazing Malay naphtha fire."),
                    11f, 15, 185f, 160f, SkillEffectKind.ShockwaveStrike),
                new HeroSkillDef("armada", 'E', new("Panggil Laksamana", "Summon Admiralty Guard"),
                    new("Memanggil 3 Laksamana Sriwijaya elit ke medan tempur.", "Summons 3 elite Sriwijaya Marines into battle."),
                    22f, 25, 115f, 3f, SkillEffectKind.SummonGuardians)
            ]));

        // === EXP-02: KINGDOM OF BORNEO UNITS, HERO & WORLD BOSS ===
        Add(new UnitDef(UnitTypeId.KsatriaYupaKutai, FactionId.KutaiBorneo,
            new("Ksatria Yupa Kutai", "Kutai Yupa Halberdier"),
            new("Pengawal kerajaan Kutai Martadipura berlapis perisai emas dan tombak sabit.",
                "Gilded bronze halberdier of ancient Kutai Martadipura holding firm against monsters."),
            UnitDomain.Land, UnitRole.Melee, new(60, 25, 10, 75, 0), 2, 7f,
            230, 0, 88f, 24, 34f, 1.05f, 5, 240f, 14f, 0f, 0, "pemburu_dayak", null));

        Add(new UnitDef(UnitTypeId.PerahuMahakam, FactionId.KutaiBorneo,
            new("Perahu Perang Mahakam", "Mahakam River Warboat"),
            new("Perahu perang sungai yang gesit melesat di arus Kalimantan dengan sumpit api dan meriam ringan.",
                "Swift Bornean riverboat gliding through inland channels with flaming darts and light cannon."),
            UnitDomain.Naval, UnitRole.Warship, new(40, 120, 0, 115, 10), 2, 9.5f,
            350, 0, 114f, 32, 205f, 1.35f, 4, 330f, 20f, 32f, 6, "kora_kora", null));

        Add(new UnitDef(UnitTypeId.PawangSungai, FactionId.KutaiBorneo,
            new("Pawang Sungai Mahakam", "Mahakam River Shaman"),
            new("Tetua sakti penjaga arus sungai yang menembakkan pusaran air zamrud berdaya ledak.",
                "Bornean river mystic casting surging emerald whirlpools across enemy formations."),
            UnitDomain.Amphibious, UnitRole.Caster, new(50, 25, 0, 95, 25), 2, 8.5f,
            165, 160, 92f, 26, 195f, 1.3f, 2, 290f, 13f, 38f, 3, "pemburu_dayak", null));

        Add(new UnitDef(UnitTypeId.NagaErau, FactionId.NeutralMythic,
            new("Naga Erau — Bos Mahakam", "Naga Erau — Borneo River Boss"),
            new("Naga raksasa legendaris Sungai Mahakam bersisik emas-zamrud. Mengendalikan pusaran sungai dan api suci!",
                "Colossal emerald-gold dragon boss of the Mahakam River unleashing tidal firestorms!"),
            UnitDomain.Amphibious, UnitRole.WorldBoss, new(0, 0, 0, 0, 0), 0, 0f,
            3200, 450, 84f, 80, 200f, 1.55f, 8, 420f, 29f, 84f, 3, "naga_erau", "naga_erau"));

        Add(new UnitDef(UnitTypeId.HeroMulawarman, FactionId.KutaiBorneo,
            new("Maharaja Mulawarman", "King Mulawarman of Kutai"),
            new("Raja agung Kutai Martadipura pemegang Yupa Emas. Memberkati kemakmuran kerajaan dan membelah barisan musuh dengan Mandau Surya.",
                "Great King of Kutai Martadipura blessing his realm with Golden Yupa wealth and fiery Mandau strikes."),
            UnitDomain.Land, UnitRole.Hero, new(110, 70, 20, 260, 60), 3, 16f,
            720, 240, 106f, 49, 36f, 0.92f, 7, 350f, 18f, 30f, 0, "pemburu_dayak", "mulawarman",
            [
                new HeroSkillDef("yupa", 'Q', new("Anugerah Yupa Emas", "Golden Yupa Blessing"),
                    new("Memulihkan pasukan di sekitar dan memperkuat daya gempur.", "Restores allied health and empowers their blades."),
                    14f, 15, 230f, 155f, SkillEffectKind.WarCryAura),
                new HeroSkillDef("mandaukutai", 'W', new("Tebasan Mandau Emas", "Golden Mandau Cleave"),
                    new("Sabetan api emas membelah seluruh musuh di sekitar Mulawarman.", "Sweeping golden flame slash cleaving all nearby foes."),
                    10f, 12, 165f, 155f, SkillEffectKind.ShockwaveStrike),
                new HeroSkillDef("erauguard", 'E', new("Panggil Ksatria Kutai", "Summon Kutai Vanguard"),
                    new("Memanggil 3 Ksatria Yupa Kutai pengawal raja.", "Summons 3 elite Kutai Yupa guards."),
                    22f, 20, 115f, 3f, SkillEffectKind.SummonGuardians)
            ]));

        // === EXP-03: EASTERN ARCHIPELAGO UNITS & HERO ===
        Add(new UnitDef(UnitTypeId.KoraKoraPerang, FactionId.MalukuTimur,
            new("Kora-Kora Perang", "Maluku Kora-Kora War Canoe"),
            new("Perahu perang bercadik khas Maluku super cepat dilengkapi meriam putar untuk serbuan pesisir kilat!",
                "Blazing-fast multi-oared Maluku outrigger war canoe armed with bronze swivel cannons!"),
            UnitDomain.Naval, UnitRole.Warship, new(40, 130, 10, 120, 10), 2, 9f,
            390, 0, 124f, 36, 210f, 1.35f, 4, 350f, 21f, 38f, 2, "kora_kora", null));

        Add(new UnitDef(UnitTypeId.PrajuritAsmat, FactionId.MalukuTimur,
            new("Prajurit Asmat", "Asmat Shock Warrior"),
            new("Pejuang pemberani Papua berperisai ukir sakral dengan serangan jarak dekat ganas.",
                "Fearless Papuan shock infantry bearing intricately carved ancestral shields."),
            UnitDomain.Land, UnitRole.Melee, new(55, 20, 0, 70, 5), 1, 6f,
            195, 0, 102f, 26, 28f, 0.92f, 4, 250f, 14f, 0f, 0, "pemburu_dayak", "panglima_asmat"));

        Add(new UnitDef(UnitTypeId.RohCenderawasih, FactionId.MalukuTimur,
            new("Roh Cenderawasih", "Bird-of-Paradise Spirit"),
            new("Roh burung surga Papua bercahaya emas yang melayang menembakkan sinar suci ke musuh.",
                "Radiant golden Bird-of-Paradise celestial spirit raining purifying light from the sky."),
            UnitDomain.Air, UnitRole.Caster, new(55, 20, 0, 110, 30), 2, 9f,
            195, 160, 126f, 28, 195f, 1.2f, 3, 355f, 15f, 36f, 5, "roh_cenderawasih", null));

        Add(new UnitDef(UnitTypeId.HeroSultanBaabullah, FactionId.MalukuTimur,
            new("Sultan Baabullah", "Sultan Baabullah of Ternate"),
            new("Penguasa 72 pulau rempah Maluku. Ahli artileri pesisir, diplomasi laut, dan serbuan Kora-Kora.",
                "Lord of Seventy-Two Spice Islands mastering naval cannon barrages and Kora-Kora lightning strikes."),
            UnitDomain.Amphibious, UnitRole.Hero, new(110, 70, 20, 270, 65), 3, 16f,
            700, 260, 110f, 48, 205f, 1.0f, 6, 370f, 18f, 40f, 2, "kora_kora", "sultan_baabullah",
            [
                new HeroSkillDef("rempah", 'Q', new("Sumpah Rempah Maluku", "Spice Islands Rally"),
                    new("Memulihkan dan mengobarkan semangat tempur seluruh pasukan Timur.", "Heals and rallies all nearby Eastern Archipelago forces."),
                    14f, 15, 240f, 150f, SkillEffectKind.WarCryAura),
                new HeroSkillDef("meriamternate", 'W', new("Hujan Meriam Ternate", "Ternate Cannon Barrage"),
                    new("Membombardir area dengan salvo meriam rempah berdaya ledak tinggi.", "Shells target area with explosive royal Ternate ordnance."),
                    11f, 15, 195f, 170f, SkillEffectKind.ShockwaveStrike),
                new HeroSkillDef("serbuanasmat", 'E', new("Panggil Prajurit Asmat", "Call Asmat Vanguard"),
                    new("Memanggil 3 Prajurit Asmat & 1 Roh Cenderawasih.", "Calls 3 fierce Asmat warriors into battle."),
                    22f, 25, 115f, 3f, SkillEffectKind.SummonGuardians)
            ]));

        // === EXP-04: LEGENDS OF NUSANTARA CROSS-ERA HEROES ===
        Add(new UnitDef(UnitTypeId.HeroKenArok, FactionId.SuryaNusantara,
            new("Ken Arok — Sang Amurwabhumi", "Ken Arok of Singasari"),
            new("Pendiri Singasari pemegang Keris Mpu Gandring yang menyala. Daya serang tertinggi dengan tebasan api terkutuk!",
                "Founder of Singasari wielding the blazing Keris Mpu Gandring for devastating fiery cleaves!"),
            UnitDomain.Land, UnitRole.Hero, new(120, 40, 0, 300, 80), 3, 17f,
            760, 250, 116f, 62, 34f, 0.85f, 6, 350f, 18f, 34f, 0, "jawara", "ken_arok",
            [
                new HeroSkillDef("gandring", 'Q', new("Tebasan Mpu Gandring", "Mpu Gandring Cleave"),
                    new("Meledakkan api keris keramat yang menghanguskan musuh di area.", "Unleashes blazing cursed keris shockwave upon surrounding foes."),
                    9f, 15, 175f, 190f, SkillEffectKind.ShockwaveStrike),
                new HeroSkillDef("singasari", 'W', new("Amarah Singasari", "Wrath of Singasari"),
                    new("Memulihkan 260 HP dan melipatgandakan semangat perang.", "Restores 260 HP and ignites unstoppable battle fury."),
                    15f, 15, 110f, 260f, SkillEffectKind.IronShield),
                new HeroSkillDef("tumapel", 'E', new("Panggil Prajurit Tumapel", "Summon Tumapel Elite"),
                    new("Memanggil 3 Jawara Tumapel elit.", "Summons 3 elite Tumapel champions."),
                    22f, 25, 110f, 3f, SkillEffectKind.SummonGuardians)
            ]));

        Add(new UnitDef(UnitTypeId.HeroHayamWuruk, FactionId.SuryaNusantara,
            new("Prabu Hayam Wuruk", "Emperor Hayam Wuruk"),
            new("Maharaja Zaman Keemasan Majapahit. Memancarkan sinar Surya Agung yang menyembuhkan dan memperkuat seluruh pasukan!",
                "Golden Age Emperor of Majapahit radiating imperial sunlight that heals and empowers entire armies!"),
            UnitDomain.Land, UnitRole.Hero, new(120, 60, 40, 310, 90), 3, 18f,
            780, 320, 108f, 52, 165f, 0.95f, 8, 380f, 19f, 36f, 5, "jawara", "hayam_wuruk",
            [
                new HeroSkillDef("keemasan", 'Q', new("Zaman Keemasan Majapahit", "Golden Age Aura"),
                    new("Menyembuhkan besar-besaran & memperkuat semua pasukan Nusantara di radius luas!", "Massively heals and empowers all allied armies across a wide radius!"),
                    13f, 15, 290f, 210f, SkillEffectKind.WarCryAura),
                new HeroSkillDef("suryaraya", 'W', new("Sinar Surya Agung", "Grand Solar Judgment"),
                    new("Menjatuhkan petir matahari emas yang menghancurkan barisan lawan.", "Calls down golden solar lightning shattering hostile forces."),
                    11f, 15, 195f, 180f, SkillEffectKind.ShockwaveStrike),
                new HeroSkillDef("bhayangkara", 'E', new("Garda Istana Surya", "Imperial Sun Guard"),
                    new("Memanggil 4 prajurit elit Istana Surya.", "Summons 4 Imperial Palace elite guards."),
                    22f, 25, 120f, 4f, SkillEffectKind.SummonGuardians)
            ]));

        Add(new UnitDef(UnitTypeId.HeroSisingamangaraja, FactionId.AliansiHutan,
            new("Sisingamangaraja XII", "King Sisingamangaraja XII"),
            new("Raja pejuang agung Tanah Batak dan Danau Toba pemegang pedang sakti Gajah Dompak.",
                "Heroic Batak Warrior-King of Lake Toba wielding the divine Gajah Dompak blade."),
            UnitDomain.Land, UnitRole.Hero, new(110, 60, 20, 290, 75), 3, 17f,
            770, 260, 112f, 56, 38f, 0.9f, 8, 360f, 18f, 32f, 5, "pemburu_dayak", "sisingamangaraja",
            [
                new HeroSkillDef("gajahdompak", 'Q', new("Kilat Gajah Dompak", "Gajah Dompak Thunder"),
                    new("Mengayunkan pedang sakti yang memicu gelombang petir Danau Toba.", "Sweeps the divine sword unleashing Lake Toba thunderbolts."),
                    10f, 15, 185f, 175f, SkillEffectKind.ShockwaveStrike),
                new HeroSkillDef("batupersidangan", 'W', new("Perisai Batu Samosir", "Samosir Stone Shield"),
                    new("Memulihkan 280 HP dan meneguhkan pertahanan tak tergoyahkan.", "Restores 280 HP and grants unbreakable fortitude."),
                    15f, 15, 110f, 280f, SkillEffectKind.IronShield),
                new HeroSkillDef("panglimabatak", 'E', new("Seruan Tanah Batak", "Call of Lake Toba"),
                    new("Memulihkan dan membangkitkan semangat seluruh pasukan sekutu.", "Heals and inspires nearby allied troops."),
                    15f, 15, 250f, 170f, SkillEffectKind.WarCryAura)
            ]));
    }

    private static void InitArtifacts()
    {
        void Add(ArtifactDef a) => Artifacts[a.Id] = a;

        Add(new ArtifactDef(ArtifactId.KerisMpuGandring,
            new("Keris Mpu Gandring", "Keris of Mpu Gandring"),
            new("Singasari — Jawa Timur", "Singasari — East Java"),
            new("+18 Serangan, +12% Kecepatan Gerak", "+18 Attack, +12% Move Speed"),
            18, 0, 60, 0.12f, 0f));

        Add(new ArtifactDef(ArtifactId.KotangAntakusuma,
            new("Kotang Antakusuma", "Vest of Antakusuma"),
            new("Pringgadani — Kahyangan", "Pringgadani — Celestial Forge"),
            new("+6 Zirah, +180 HP Maks, +15% Kecepatan", "+6 Armor, +180 Max HP, +15% Speed"),
            4, 6, 180, 0.15f, 40f));

        Add(new ArtifactDef(ArtifactId.GadaRujakpala,
            new("Gada Rujakpala", "Mace of Rujakpala"),
            new("Jodhipati — Tanah Jawa", "Jodhipati — Ancient Java"),
            new("+24 Serangan, +120 HP Maks", "+24 Attack, +120 Max HP"),
            24, 2, 120, 0f, 0f));

        Add(new ArtifactDef(ArtifactId.SelendangLautSelatan,
            new("Selendang Laut Selatan", "Shawl of the Southern Sea"),
            new("Keraton Gaib Parangtritis", "Mystic Palace of Parangtritis"),
            new("+10 Serangan, +4 Zirah, +60 Aura Komando", "+10 Attack, +4 Armor, +60 Command Aura"),
            10, 4, 140, 0.10f, 60f));

        Add(new ArtifactDef(ArtifactId.TopengRangda,
            new("Topeng Rangda Purba", "Primordial Mask of Rangda"),
            new("Pura Dalem — Bali Kuno", "Pura Dalem — Ancient Bali"),
            new("+22 Serangan, +80 HP Maks, Aura Teror", "+22 Attack, +80 Max HP, Terror Aura"),
            22, 1, 80, 0.08f, 50f));

        Add(new ArtifactDef(ArtifactId.MandauTerbang,
            new("Mandau Terbang Keramat", "Sacred Flying Mandau"),
            new("Pedalaman Rimba Kalimantan", "Deep Borneo Rainforest"),
            new("+16 Serangan, +3 Zirah, +18% Kecepatan", "+16 Attack, +3 Armor, +18% Speed"),
            16, 3, 100, 0.18f, 30f));

        Add(new ArtifactDef(ArtifactId.YupaEmasKutai,
            new("Prasasti Yupa Emas", "Golden Yupa Relic"),
            new("Kutai Martadipura — Kalimantan Timur", "Kutai Martadipura — East Borneo"),
            new("+14 Serangan, +5 Zirah, +160 HP Maks", "+14 Attack, +5 Armor, +160 Max HP"),
            14, 5, 160, 0.08f, 55f));

        Add(new ArtifactDef(ArtifactId.GajahDompak,
            new("Pedang Sakti Gajah Dompak", "Divine Blade Gajah Dompak"),
            new("Tanah Batak — Danau Toba", "Batak Highlands — Lake Toba"),
            new("+26 Serangan, +4 Zirah, +150 HP, +12% Kecepatan", "+26 Attack, +4 Armor, +150 HP, +12% Speed"),
            26, 4, 150, 0.12f, 45f));
    }

    private static void InitCampaigns()
    {
        CampaignActs.Add(new CampaignActDef(
            1,
            new("Babak I: Kebangkitan Majapahit Baru", "Act I: Rise of Neo-Majapahit"),
            new("Mempersatukan Tanah Jawa", "Uniting the Heartland of Java"),
            new("Retakan Jagat Raya pertama pecah di lembah Trowulan. Mahapatih Gajah Mada harus membangun kembali Pendopo Agung, mengamankan Lumbung Padi, dan menumpas pasukan perusuh kegelapan di Jawa Timur.",
                "The first Jagat Raya Rift tears open above Trowulan valley. Grand Vizier Gajah Mada must rebuild the Pendopo Agung, secure rice granaries, and crush the encroaching dark vanguard in East Java."),
            new("Bangun pasukan dan hancurkan markas Legiun Kegelapan atau kuasai 2 Candi Wilayah.",
                "Build your army and destroy the Dark Legion stronghold or capture 2 Territory Shrines."),
            MapTheme.JawaMajapahit, FactionId.SuryaNusantara, FactionId.LeakRangda, null,
            UnitTypeId.HeroGajahMada, UnitTypeId.HeroRangda, false, 101, 96, 0.35f, 0.68f, 2, true));

        CampaignActs.Add(new CampaignActDef(
            2,
            new("Babak II: Perang Laut Nusantara", "Act II: War of the Nusantara Seas"),
            new("Menguasai Jalur Rempah Antar Pulau", "Securing the Inter-Island Spice Lanes"),
            new("Selat strategis dikepung armada hantu. Dirikan Dermaga Nusantara, luncurkan Kapal Jong Majapahit dan Kapal Sriwijaya, lalu rebut pelabuhan dan jalur perdagangan kepulauan.",
                "Strategic straits are blockaded by phantom fleets. Raise the Nusantara Shipyard, launch Majapahit Jong warships and Sriwijaya galleys, and reclaim the archipelago trade lanes."),
            new("Dominasi lautan, kuasai 3 Candi Kepulauan, dan kalahkan armada musuh.",
                "Dominate the seas, seize 3 Island Shrines, and sink the enemy stronghold."),
            MapTheme.SelatMalaka, FactionId.SuryaNusantara, FactionId.LautSelatan, null,
            UnitTypeId.HeroGajahMada, UnitTypeId.HeroNyiBlorong, false, 202, 104, 0.22f, 0.44f, 3, true));

        CampaignActs.Add(new CampaignActDef(
            3,
            new("Babak III: Bangkitnya Laut Selatan", "Act III: Awakening of the Southern Sea"),
            new("Invasi Nyai Roro Kidul", "Invasion of Queen Nyai Roro Kidul"),
            new("Gelombang zamrud menyapu pantai Parangtritis. Pasukan amfibi Siluman Buaya dan Kraken Nusantara menyerbu daratan bersama Ratu Laut Selatan sendiri!",
                "Emerald tidal waves crash over Parangtritis coast. Amphibious Crocodile Shifters and Nusantara Krakens storm the shores led by Queen Nyai Roro Kidul herself!"),
            new("Pertahankan pesisir Jawa bersama Si Pitung & Gatotkaca, lalu patahkan invasi Laut Selatan.",
                "Defend the southern coast with Gatotkaca and shatter the Southern Sea beachhead."),
            MapTheme.LautSelatan, FactionId.SuryaNusantara, FactionId.LautSelatan, null,
            UnitTypeId.HeroGatotkaca, UnitTypeId.HeroNyaiRoroKidul, false, 303, 104, 0.43f, 0.78f, 3, true));

        CampaignActs.Add(new CampaignActDef(
            4,
            new("Babak IV: Kutukan Leak", "Act IV: Curse of the Leak"),
            new("Bali Jatuh ke Tangan Rangda", "Bali Under Rangda's Shadow"),
            new("Langit Pulau Dewata memerah oleh kobaran api Leak Terbang. Aliansi Nusantara mendarat untuk membebaskan candi suci dari kutukan Calonarang dan Ratu Rangda.",
                "The skies of Bali burn crimson with swarms of Flying Leaks. Expeditionary forces land to liberate the ancient temples from Calonarang and Queen Rangda."),
            new("Bersihkan sarang Kuil Rangda dan taklukkan Ratu Rangda.",
                "Purge the Temples of Rangda and vanquish Queen Rangda."),
            MapTheme.PulauBali, FactionId.SuryaNusantara, FactionId.LeakRangda, null,
            UnitTypeId.HeroSiPitung, UnitTypeId.HeroRangda, false, 404, 96, 0.56f, 0.73f, 3, true));

        CampaignActs.Add(new CampaignActDef(
            5,
            new("Babak V: Perang Jagat Raya", "Act V: The Jagat Raya World War"),
            new("Aliansi Hutan & Surya Bersatu", "Forest & Sun Kingdoms Unite"),
            new("Seluruh kepulauan dari Kalimantan hingga Raja Ampat berkobar. Pimpin Aliansi Hutan Nusantara menembus rimba dan pulau karang menghadapi kepungan dua kekuatan kegelapan.",
                "War engulfs the archipelago from Borneo to Raja Ampat. Lead the Forest Alliance across primeval jungles and karst islands against a twin-front dark offensive."),
            new("Kuasai 3 Candi Wilayah atau hancurkan benteng musuh di kepulauan timur.",
                "Control 3 Territory Shrines or destroy the hostile fortresses across the eastern islands."),
            MapTheme.RajaAmpatKalimantan, FactionId.AliansiHutan, FactionId.LautSelatan, FactionId.LeakRangda,
            UnitTypeId.HeroPanglimaDayak, UnitTypeId.HeroNyaiRoroKidul, false, 505, 112, 0.69f, 0.42f, 3, true));

        CampaignActs.Add(new CampaignActDef(
            6,
            new("Babak VI: Gerbang Alam Roh", "Act VI: Gate of the Spirit Realm"),
            new("Kaldera Gunung Bromo Terbuka", "Mount Bromo Caldera Awakens"),
            new("Portal dimensi raksasa terbuka di lautan pasir Gunung Bromo. Garuda Purba, Banaspati, dan Legiun Kegelapan mengalir keluar tanpa henti.",
                "A colossal spirit portal opens inside Mount Bromo's volcanic caldera. Primordial Garudas, Banaspati wraiths, and dark legions pour out relentlessly."),
            new("Tutup Candi Retakan dan hancurkan benteng penjaga Gerbang Alam Roh.",
                "Seal the Rift Monoliths and shatter the garrison defending the Spirit Gate."),
            MapTheme.KalderaBromo, FactionId.SuryaNusantara, FactionId.LeakRangda, FactionId.LautSelatan,
            UnitTypeId.HeroGajahMada, UnitTypeId.HeroRangda, false, 606, 104, 0.48f, 0.54f, 3, true));

        CampaignActs.Add(new CampaignActDef(
            7,
            new("Babak Akhir: Pertempuran Garuda Emas", "Final Act: Battle of the Golden Garuda"),
            new("Menghadapi Batara Kala Sang Bos Dunia", "Confronting World Boss Batara Kala"),
            new("Di puncak Retakan Jagat Raya, sang Dewa Kehancuran Batara Kala menampakkan wujudnya. Kumpulkan Artefak Pusaka, satukan armada darat dan laut, lalu segel Retakan demi masa depan Nusantara!",
                "At the heart of the Jagat Raya Rift, the Destroyer God Batara Kala manifests. Gather legendary Pusaka Artifacts, unite land and naval armadas, and seal the Rift forever!"),
            new("Kalahkan Bos Dunia BATARA KALA dan hancurkan Candi Retakan utama!",
                "Slay the World Boss BATARA KALA and shatter the Prime Rift Citadel!"),
            MapTheme.SinggasanaJagatRaya, FactionId.SuryaNusantara, FactionId.LeakRangda, FactionId.LautSelatan,
            UnitTypeId.HeroGatotkaca, UnitTypeId.HeroNyaiRoroKidul, true, 707, 112, 0.84f, 0.56f, 4, false));

        // === EXPANSION PLAYABLE CAMPAIGN ACTS (ACTS 8–11) ===
        CampaignActs.Add(new CampaignActDef(
            8,
            new("Ekspansi I: Rise of Sriwijaya", "Expansion I: Rise of Sriwijaya"),
            new("Penguasa Sungai Musi & Selat Malaka", "Sovereign of Musi River & Malacca Strait"),
            new("Dapunta Hyang Sri Jayanasa mengerahkan Kapal Api Melayu dan Kapal Borobudur dari Palembang untuk membebaskan Selat Malaka dari kepungan Armada Laut Selatan!",
                "Emperor Dapunta Hyang launches Malay Fire-Ships and Borobudur Warships from Palembang to shatter the Southern Sea blockade across the Malacca Strait!"),
            new("Luncurkan armada Kapal Api Melayu, kuasai 3 Candi Selat, dan hancurkan benteng Laut Selatan.",
                "Deploy Malay Fire-Ships, seize 3 Strait Shrines, and destroy the Southern Sea stronghold."),
            MapTheme.SungaiMusiSriwijaya, FactionId.Sriwijaya, FactionId.LautSelatan, null,
            UnitTypeId.HeroDapuntaHyang, UnitTypeId.HeroNyiBlorong, false, 808, 108, 0.15f, 0.30f, 3, true));

        CampaignActs.Add(new CampaignActDef(
            9,
            new("Ekspansi II: Kingdom of Borneo", "Expansion II: Kingdom of Borneo"),
            new("Takhta Kutai & Kebangkitan Naga Erau", "Throne of Kutai & Awakening of Naga Erau"),
            new("Di sepanjang Sungai Mahakam, Maharaja Mulawarman memimpin Ksatria Yupa dan Perahu Perang Mahakam menumpas kultus gelap serta menjinakkan bos sungai raksasa Naga Erau!",
                "Along the emerald Mahakam River, King Mulawarman leads Kutai Yupa Halberdiers and River Warboats against dark raiders and the colossal river-dragon boss Naga Erau!"),
            new("Kalahkan Bos Dunia NAGA ERAU dan bersihkan markas musuh di tepi Mahakam!",
                "Vanquish World Boss NAGA ERAU and secure the Mahakam River basin!"),
            MapTheme.SungaiMahakamBorneo, FactionId.KutaiBorneo, FactionId.LeakRangda, null,
            UnitTypeId.HeroMulawarman, UnitTypeId.HeroRangda, true, 909, 108, 0.50f, 0.28f, 3, false));

        CampaignActs.Add(new CampaignActDef(
            10,
            new("Ekspansi III: Eastern Archipelago", "Expansion III: Eastern Archipelago"),
            new("Perang Rempah Maluku & Papua", "Spice Wars of Maluku & Papua"),
            new("Sultan Baabullah menyatukan armada Kora-Kora Perang, Prajurit Asmat, dan Roh Cenderawasih demi mempertahankan kepulauan cengkih-pala dari kepungan dua faksi kegelapan!",
                "Sultan Baabullah unites rapid Kora-Kora war canoes, Asmat shock warriors, and Bird-of-Paradise spirits to defend the spice islands against twin dark armadas!"),
            new("Kuasai 3 Candi Kepulauan Rempah atau hancurkan benteng penyerbu di Laut Banda.",
                "Control 3 Spice Archipelago Shrines or shatter the invading strongholds across the Banda Sea."),
            MapTheme.KepulauanMalukuRempah, FactionId.MalukuTimur, FactionId.LautSelatan, FactionId.LeakRangda,
            UnitTypeId.HeroSultanBaabullah, UnitTypeId.HeroNyaiRoroKidul, false, 1010, 108, 0.88f, 0.34f, 3, true));

        CampaignActs.Add(new CampaignActDef(
            11,
            new("Ekspansi IV: Legends of Nusantara", "Expansion IV: Legends of Nusantara"),
            new("Perang Lintas Zaman — Danau Toba", "Cross-Era Grand War — Lake Toba"),
            new("Seluruh pahlawan agung lintas zaman—Prabu Hayam Wuruk, Ken Arok, dan Sisingamangaraja XII—bangkit bersama di kaldera Danau Toba menghadapi serbuan puncak Batara Kala & Naga Erau!",
                "Cross-era legends—Emperor Hayam Wuruk, Ken Arok, and Sisingamangaraja XII—unite at Lake Toba caldera against the ultimate dual threat of Batara Kala & Naga Erau!"),
            new("Taklukkan BATARA KALA & NAGA ERAU di Pulau Samosir untuk kemenangan abadi Nusantara!",
                "Slay BATARA KALA & NAGA ERAU at Samosir Island for eternal Nusantara victory!"),
            MapTheme.DanauTobaLegenda, FactionId.SuryaNusantara, FactionId.LeakRangda, FactionId.LautSelatan,
            UnitTypeId.HeroHayamWuruk, UnitTypeId.HeroRangda, true, 1111, 116, 0.11f, 0.17f, 4, false));
    }

    private static void InitExpansions()
    {
        Expansions.Add(new ExpansionDef("EXP-01",
            new("Rise of Sriwijaya [TERSEDIA]", "Rise of Sriwijaya [PLAYABLE]"),
            new("Ekspansi Maritim I — Babak VIII", "Maritime Expansion I — Act VIII"),
            new("Faksi penuh Kemaharajaan Sriwijaya di Palembang! Hadir dengan Hero Dapunta Hyang, Kapal Api Melayu penyembur api, Kapal Borobudur, Laksamana Sriwijaya, dan peta Sungai Musi.",
                "Full playable Empire of Sriwijaya! Features Hero Dapunta Hyang, blazing Malay Fire-Ships, Borobudur Warships, Sriwijaya Admirals, and the Musi River Delta map."),
            new("✓ Faksi Baru: Sriwijaya  •  ✓ Babak VIII  •  ✓ Kapal Api Melayu & Kapal Borobudur",
                "✓ Playable Faction: Sriwijaya  •  ✓ Act VIII  •  ✓ Malay Fire-Ship & Borobudur Warship")));

        Expansions.Add(new ExpansionDef("EXP-02",
            new("Kingdom of Borneo [TERSEDIA]", "Kingdom of Borneo [PLAYABLE]"),
            new("Ekspansi Rimba II — Babak IX", "Rainforest Expansion II — Act IX"),
            new("Faksi penuh Kerajaan Kutai Martadipura & Rimba Borneo! Hadir dengan Maharaja Mulawarman, Ksatria Yupa, Perahu Mahakam, Pawang Sungai, dan Bos Dunia Naga Erau.",
                "Full playable Kingdom of Kutai Borneo! Features King Mulawarman, Yupa Halberdiers, Mahakam River Warboats, River Shamans, and World Boss Naga Erau."),
            new("✓ Faksi Baru: Kutai Borneo  •  ✓ Babak IX  •  ✓ Bos Dunia Naga Erau & Prasasti Yupa Emas",
                "✓ Playable Faction: Kutai Borneo  •  ✓ Act IX  •  ✓ World Boss Naga Erau & Golden Yupa Relic")));

        Expansions.Add(new ExpansionDef("EXP-03",
            new("Eastern Archipelago [TERSEDIA]", "Eastern Archipelago [PLAYABLE]"),
            new("Ekspansi Timur III — Babak X", "Eastern Islands Expansion III — Act X"),
            new("Faksi penuh Kesultanan Maluku & Timur Nusantara! Pimpin Sultan Baabullah, Kora-Kora Perang super cepat, Prajurit Asmat, dan Roh Cenderawasih di Laut Banda.",
                "Full playable Eastern Archipelago Sultanate! Command Sultan Baabullah, lightning-fast Kora-Kora war canoes, Asmat shock troops, and Bird-of-Paradise Spirits."),
            new("✓ Faksi Baru: Maluku Timur  •  ✓ Babak X  •  ✓ Kora-Kora, Asmat & Roh Cenderawasih",
                "✓ Playable Faction: Eastern Archipelago  •  ✓ Act X  •  ✓ Kora-Kora, Asmat & Cenderawasih")));

        Expansions.Add(new ExpansionDef("EXP-04",
            new("Legends of Nusantara [TERSEDIA]", "Legends of Nusantara [PLAYABLE]"),
            new("Ekspansi Mitologi IV — Babak XI & Editor Peta", "Mythology Expansion IV — Act XI & Map Editor"),
            new("Membuka pahlawan lintas zaman (Ken Arok, Prabu Hayam Wuruk, Sisingamangaraja XII), mode Grand Legends Raid 1.000 Unit di Danau Toba, serta Editor Peta Kepulauan interaktif!",
                "Unlocks cross-era Heroes (Ken Arok, Emperor Hayam Wuruk, Sisingamangaraja XII), 1,000-unit Grand Legends Raid at Lake Toba, and the Interactive Archipelago Map Editor!"),
            new("✓ 3 Hero Legenda  •  ✓ Mode Legends Raid  •  ✓ Editor Peta Kustom Nusantara",
                "✓ 3 Cross-Era Heroes  •  ✓ Grand Legends Raid Mode  •  ✓ Interactive Archipelago Map Editor")));
    }

    public static BuildingTypeId[] GetFactionBuildings(FactionId faction) =>
        Factions.TryGetValue(faction, out var def) ? def.BuildableBuildings : [];

    public static UnitTypeId[] GetBuildingTrainList(BuildingTypeId building, FactionId faction)
    {
        if (!Buildings.TryGetValue(building, out var def)) return [];
        if (building == BuildingTypeId.Padepokan)
        {
            return faction switch
            {
                FactionId.SuryaNusantara => [UnitTypeId.HeroGajahMada, UnitTypeId.HeroGatotkaca, UnitTypeId.HeroSiPitung, UnitTypeId.HeroHayamWuruk, UnitTypeId.HeroKenArok],
                FactionId.LautSelatan => [UnitTypeId.HeroNyaiRoroKidul, UnitTypeId.HeroNyiBlorong, UnitTypeId.HeroJakaTarubGelap],
                FactionId.LeakRangda => [UnitTypeId.HeroRangda, UnitTypeId.Calonarang],
                FactionId.AliansiHutan => [UnitTypeId.HeroPanglimaDayak, UnitTypeId.HeroSisingamangaraja, UnitTypeId.OrangBunian],
                FactionId.Sriwijaya => [UnitTypeId.HeroDapuntaHyang, UnitTypeId.HeroHayamWuruk, UnitTypeId.LaksamanaSriwijaya],
                FactionId.KutaiBorneo => [UnitTypeId.HeroMulawarman, UnitTypeId.HeroPanglimaDayak, UnitTypeId.PawangSungai],
                FactionId.MalukuTimur => [UnitTypeId.HeroSultanBaabullah, UnitTypeId.HeroSisingamangaraja, UnitTypeId.RohCenderawasih],
                _ => def.Trains
            };
        }
        if (building == BuildingTypeId.DermagaNusantara)
        {
            return faction switch
            {
                FactionId.SuryaNusantara => [UnitTypeId.KapalSriwijaya, UnitTypeId.KapalJongMajapahit, UnitTypeId.LantakaLaut],
                FactionId.LautSelatan => [UnitTypeId.UlarNagaLaut, UnitTypeId.ArmadaLautSelatan, UnitTypeId.KrakenNusantara],
                FactionId.LeakRangda => [UnitTypeId.ArmadaLautSelatan, UnitTypeId.LeakTerbang],
                FactionId.AliansiHutan => [UnitTypeId.KapalSriwijaya, UnitTypeId.PenunggangEnggang],
                FactionId.Sriwijaya => [UnitTypeId.KapalSriwijaya, UnitTypeId.KapalApiMelayu, UnitTypeId.KapalBorobudur],
                FactionId.KutaiBorneo => [UnitTypeId.PerahuMahakam, UnitTypeId.KapalSriwijaya, UnitTypeId.PawangSungai],
                FactionId.MalukuTimur => [UnitTypeId.KoraKoraPerang, UnitTypeId.KapalSriwijaya, UnitTypeId.LantakaLaut],
                _ => def.Trains
            };
        }
        return def.Trains;
    }
}
