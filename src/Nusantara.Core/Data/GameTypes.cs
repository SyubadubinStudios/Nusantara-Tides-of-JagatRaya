namespace Nusantara.Core.Data;

public enum FactionId : byte
{
    SuryaNusantara = 0,
    LautSelatan = 1,
    LeakRangda = 2,
    AliansiHutan = 3,
    NeutralMythic = 4,
    // Expansions (EXP-01, EXP-02, EXP-03)
    Sriwijaya = 5,
    KutaiBorneo = 6,
    MalukuTimur = 7
}

public enum GameMode : byte
{
    Campaign = 0,
    Conquest = 1,
    MythologyWar = 2,
    NavalEmpire = 3,
    Survival = 4,
    CoopCampaign = 5,
    // EXP-04: Legends of Nusantara
    LegendsRaid = 6
}

public enum AiDifficulty : byte
{
    Muda = 0,       // Easy
    Ksatria = 1,    // Normal
    Senopati = 2,   // Hard
    Mahapatih = 3   // Brutal
}

public enum ResourceType : byte
{
    Pangan = 0,
    Kayu = 1,
    Batu = 2,
    Emas = 3,
    DupaSakti = 4
}

public struct ResourceBank
{
    public int Pangan;
    public int Kayu;
    public int Batu;
    public int Emas;
    public int DupaSakti;

    public ResourceBank(int pangan, int kayu, int batu, int emas, int dupa)
    {
        Pangan = pangan;
        Kayu = kayu;
        Batu = batu;
        Emas = emas;
        DupaSakti = dupa;
    }

    public readonly bool CanAfford(in ResourceBank cost) =>
        Pangan >= cost.Pangan &&
        Kayu >= cost.Kayu &&
        Batu >= cost.Batu &&
        Emas >= cost.Emas &&
        DupaSakti >= cost.DupaSakti;

    public void Spend(in ResourceBank cost)
    {
        Pangan -= cost.Pangan;
        Kayu -= cost.Kayu;
        Batu -= cost.Batu;
        Emas -= cost.Emas;
        DupaSakti -= cost.DupaSakti;
    }

    public void Add(ResourceType type, int amount)
    {
        switch (type)
        {
            case ResourceType.Pangan: Pangan += amount; break;
            case ResourceType.Kayu: Kayu += amount; break;
            case ResourceType.Batu: Batu += amount; break;
            case ResourceType.Emas: Emas += amount; break;
            case ResourceType.DupaSakti: DupaSakti += amount; break;
        }
    }

    public readonly int Get(ResourceType type) => type switch
    {
        ResourceType.Pangan => Pangan,
        ResourceType.Kayu => Kayu,
        ResourceType.Batu => Batu,
        ResourceType.Emas => Emas,
        ResourceType.DupaSakti => DupaSakti,
        _ => 0
    };
}

public enum UnitDomain : byte
{
    Land = 0,
    Naval = 1,
    Amphibious = 2,
    Air = 3
}

public enum UnitRole : byte
{
    Worker = 0,
    Melee = 1,
    Ranged = 2,
    Cavalry = 3,
    Siege = 4,
    Caster = 5,
    Warship = 6,
    TradeShip = 7,
    Hero = 8,
    Monster = 9,
    WorldBoss = 10
}

public enum UnitTypeId : byte
{
    // Shared worker
    Pekerja = 0,

    // Kerajaan Surya Nusantara
    Jawara = 1,
    PrajuritTombak = 2,
    PemanahKeraton = 3,
    PenunggangKudaSumba = 4,
    MeriamLantaka = 5,
    KapalJongMajapahit = 6,
    KapalSriwijaya = 7,
    LantakaLaut = 8,

    // Kerajaan Laut Selatan
    PrajuritOmbak = 9,
    SilumanBuaya = 10,
    UlarNagaLaut = 11,
    PenunggangPariRaksasa = 12,
    DuyungTempur = 13,
    ArmadaLautSelatan = 14,
    KrakenNusantara = 15,

    // Pasukan Leak & Rangda
    LeakTerbang = 16,
    RangdaPriest = 17,
    BarongTerkutuk = 18,
    Calonarang = 19,

    // Aliansi Hutan Nusantara
    PemburuDayak = 20,
    PenunggangEnggang = 21,
    PenjagaHutan = 22,
    DukunRimba = 23,
    OrangBunian = 24,

    // Neutral Mythic Monsters & World Boss
    GarudaPurba = 25,
    NagaBesukih = 26,
    ButoIjo = 27,
    GenderuwoAgung = 28,
    HarimauJadiJadian = 29,
    Banaspati = 30,
    BataraKala = 31,

    // Core Heroes
    HeroGajahMada = 32,
    HeroGatotkaca = 33,
    HeroSiPitung = 34,
    HeroNyaiRoroKidul = 35,
    HeroNyiBlorong = 36,
    HeroJakaTarubGelap = 37,
    HeroRangda = 38,
    HeroPanglimaDayak = 39,

    // EXP-01: Rise of Sriwijaya
    LaksamanaSriwijaya = 40,
    KapalApiMelayu = 41,
    KapalBorobudur = 42,
    HeroDapuntaHyang = 43,

    // EXP-02: Kingdom of Borneo
    KsatriaYupaKutai = 44,
    PerahuMahakam = 45,
    PawangSungai = 46,
    NagaErau = 47,
    HeroMulawarman = 48,

    // EXP-03: Eastern Archipelago
    KoraKoraPerang = 49,
    PrajuritAsmat = 50,
    RohCenderawasih = 51,
    HeroSultanBaabullah = 52,

    // EXP-04: Legends of Nusantara
    HeroKenArok = 53,
    HeroHayamWuruk = 54,
    HeroSisingamangaraja = 55
}

public enum BuildingTypeId : byte
{
    PendopoAgung = 0,
    LumbungPadi = 1,
    BalaiPrajurit = 2,
    PandaiBesiKeraton = 3,
    CandiPenjaga = 4,
    DermagaNusantara = 5,
    Padepokan = 6,
    IstanaSurya = 7,
    AltarLautSelatan = 8,
    KuilRangda = 9,
    BalaiRimba = 10,
    CandiRetakan = 11,
    // Expansion Buildings
    KratonSriwijaya = 12,
    LaminKutai = 13,
    BentengRempahMaluku = 14
}

public enum ArtifactId : byte
{
    None = 0,
    KerisMpuGandring = 1,
    KotangAntakusuma = 2,
    GadaRujakpala = 3,
    SelendangLautSelatan = 4,
    TopengRangda = 5,
    MandauTerbang = 6,
    // Expansion Artifacts
    YupaEmasKutai = 7,
    GajahDompak = 8
}

public enum SkillBranch : byte
{
    Warfare = 0,    // Keprajuritan
    Mysticism = 1,  // Kesaktian
    Command = 2     // Panglima
}

public enum OrderType : byte
{
    Idle = 0,
    Move = 1,
    AttackTarget = 2,
    AttackMove = 3,
    Harvest = 4,
    ReturnResource = 5,
    Build = 6,
    Patrol = 7,
    Hold = 8,
    TradeRoute = 9
}

public enum TileKind : byte
{
    DeepOcean = 0,
    CoastalWater = 1,
    ShallowFord = 2,
    SandBeach = 3,
    GrassPlains = 4,
    RiceTerrace = 5,
    JungleForest = 6,
    VolcanicRock = 7,
    SacredStone = 8,
    LavaRim = 9
}

public enum WeatherType : byte
{
    CerahTropis = 0,
    AnginMuson = 1,
    BadaiLautSelatan = 2,
    KabutRetakan = 3
}

public enum MapTheme : byte
{
    JawaMajapahit = 0,
    SelatMalaka = 1,
    LautSelatan = 2,
    PulauBali = 3,
    RajaAmpatKalimantan = 4,
    KalderaBromo = 5,
    SinggasanaJagatRaya = 6,
    // Expansion Map Regions
    SungaiMusiSriwijaya = 7,
    SungaiMahakamBorneo = 8,
    KepulauanMalukuRempah = 9,
    DanauTobaLegenda = 10
}
