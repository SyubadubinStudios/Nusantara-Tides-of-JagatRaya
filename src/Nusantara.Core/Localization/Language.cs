namespace Nusantara.Core.Localization;

public enum Language : byte
{
    Indonesian = 0,
    English = 1
}

/// <summary>
/// Immutable bilingual text pair supporting instantaneous Indonesian / English switching.
/// </summary>
public readonly record struct BiText(string Id, string En)
{
    public string Get(Language lang) => lang == Language.Indonesian ? Id : En;
    public string Current => Get(Loc.Current);
    public override string ToString() => Current;
}
