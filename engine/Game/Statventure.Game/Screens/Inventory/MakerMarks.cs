namespace Statventure.Game.Screens.Inventory;

/// <summary>
/// The forge's makers' marks (Q14: the old inline SVG marks kept, at 16–46 px as the old screens drew them): the old
/// <c>ForgeArt.logo</c> (<c>old-game/scripts/forge-art.js</c> 1036–1040) over its <c>LOGOS</c> (543–570), each mark's
/// drawing as the old code wrote it out (the computed ones, Roundtable's and the Church of Talos's rims, with its numbers).
/// A maker with no mark here (a mod's) has none, as the old page drew none for a maker it had no mark for.
/// </summary>
static class MakerMarks
{
    /// <summary>
    /// The old <c>logo(makerId, className)</c>: the mark as an <c>svg</c> named by the maker's name (<paramref name="makerName"/>,
    /// the id where the maker isn't known), or "" for a maker with no mark.
    /// </summary>
    public static string Logo(string makerId, string? makerName, string className = "")
    {
        if (!Drawings.TryGetValue(makerId, out var drawing))
            return "";
        var name = makerName ?? makerId;
        return $"<svg class=\"forged-logo {className}\" viewBox=\"0 0 32 32\" role=\"img\" aria-label=\"{InventoryMarkup.E(name)} mark\"><title>{InventoryMarkup.E(name)}</title>{drawing}</svg>";
    }

    /// <summary>The marks' drawings in the 32 × 32 box, by maker.</summary>
    public static readonly IReadOnlyDictionary<string, string> Drawings = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["roundtable"] = """
            <circle cx="16" cy="16" r="13" fill="#2b3f66" stroke="#c9a24a" stroke-width="1.6"/><circle cx="16" cy="16" r="7.5" fill="#5a3a26" stroke="#c9a24a" stroke-width="1.2"/><rect x="-1" y="-1.4" width="2" height="2.8" rx=".4" fill="#c9a24a" transform="translate(26.2 16) rotate(0)"/><rect x="-1" y="-1.4" width="2" height="2.8" rx=".4" fill="#c9a24a" transform="translate(24.8 21.1) rotate(30)"/><rect x="-1" y="-1.4" width="2" height="2.8" rx=".4" fill="#c9a24a" transform="translate(21.1 24.8) rotate(60)"/><rect x="-1" y="-1.4" width="2" height="2.8" rx=".4" fill="#c9a24a" transform="translate(16 26.2) rotate(90)"/><rect x="-1" y="-1.4" width="2" height="2.8" rx=".4" fill="#c9a24a" transform="translate(10.9 24.8) rotate(120)"/><rect x="-1" y="-1.4" width="2" height="2.8" rx=".4" fill="#c9a24a" transform="translate(7.2 21.1) rotate(150)"/><rect x="-1" y="-1.4" width="2" height="2.8" rx=".4" fill="#c9a24a" transform="translate(5.8 16) rotate(180)"/><rect x="-1" y="-1.4" width="2" height="2.8" rx=".4" fill="#c9a24a" transform="translate(7.2 10.9) rotate(210)"/><rect x="-1" y="-1.4" width="2" height="2.8" rx=".4" fill="#c9a24a" transform="translate(10.9 7.2) rotate(240)"/><rect x="-1" y="-1.4" width="2" height="2.8" rx=".4" fill="#c9a24a" transform="translate(16 5.8) rotate(270)"/><rect x="-1" y="-1.4" width="2" height="2.8" rx=".4" fill="#c9a24a" transform="translate(21.1 7.2) rotate(300)"/><rect x="-1" y="-1.4" width="2" height="2.8" rx=".4" fill="#c9a24a" transform="translate(24.8 10.9) rotate(330)"/><path d="M16 3.5 L17.2 6 V20.5 H19.6 V22 H17.2 V25.5 H14.8 V22 H12.4 V20.5 H14.8 V6Z" fill="#e8ecef" stroke="#1a1a22" stroke-width=".7"/>
            """,
        ["dwarven"] = """
            <path d="M16 2.5 L28 9.5 V22.5 L16 29.5 L4 22.5 V9.5Z" fill="#3a2a1e" stroke="#b07a3a" stroke-width="1.6"/><path d="M6 19 L11 11 L14 15 L18 8 L26 19Z" fill="#6b6456" stroke="#b07a3a" stroke-width=".8"/><path d="M9.5 20.5 H22.5 L21 22.4 H18 L18.6 24.6 H13.4 L14 22.4 H11Z" fill="#c9c2b0" stroke="#1a1410" stroke-width=".7"/>
            """,
        ["elven"] = """
            <path d="M16 2.5 C25 6 28.5 15 26 22 C23 28 9 28 6 22 C3.5 15 7 6 16 2.5Z" fill="#2e3f22" stroke="#d8c46a" stroke-width="1.4"/><path d="M16 6 C22 10 23 18 16 26 C9 18 10 10 16 6Z" fill="#7fae5a" stroke="#1f2a16" stroke-width=".7"/><path d="M16 8 V24 M16 13 L19.4 10.6 M16 17 L20 14 M16 13 L12.6 10.6 M16 17 L12 14" stroke="#2e3f22" stroke-width=".8" fill="none"/>
            """,
        ["boreal-bolt"] = """
            <rect x="3" y="3" width="26" height="26" rx="3" fill="#1c2430" stroke="#b4bcc4" stroke-width="1.4"/><path d="M16 5 V25 M16 25 L13.6 21.6 M16 25 L18.4 21.6 M13.2 7.8 L16 5 L18.8 7.8" stroke="#dfe6ec" stroke-width="1.6" fill="none" stroke-linecap="round" stroke-linejoin="round"/><path d="M9.5 13 H22.5" stroke="#dfe6ec" stroke-width="1.6" stroke-linecap="round"/><circle cx="16" cy="13" r="2.2" fill="#1c2430" stroke="#dfe6ec" stroke-width="1"/>
            """,
        ["abyss"] = """
            <path d="M16 1.5 L19 7 L25.5 4.5 L24 11 L30.5 13 L25 17 L29 22.5 L22 22 L21 29 L16 24.5 L11 29 L10 22 L3 22.5 L7 17 L1.5 13 L8 11 L6.5 4.5 L13 7Z" fill="#1c1226" stroke="#7a4aa8" stroke-width="1.2"/><path d="M8.5 16 Q16 8.5 23.5 16 Q16 23.5 8.5 16Z" fill="#3a2250" stroke="#a882ff" stroke-width=".9"/><path d="M16 11.5 L17.4 16 L16 20.5 L14.6 16Z" fill="#cfa8ff"/>
            """,
        ["hellmade"] = """
            <path d="M16 3 C20 3 24 5 26 9 C29 7 30 4 29.5 2 C32 6 31 11 27.5 13 V20 C27.5 25 22 29.5 16 30 C10 29.5 4.5 25 4.5 20 V13 C1 11 0 6 2.5 2 C2 4 3 7 6 9 C8 5 12 3 16 3Z" fill="#3a1416" stroke="#e8b84a" stroke-width="1.3"/><path d="M16 9 C19 12 21 15 18.6 19 C21 18 21.6 16 21.2 14.6 C23.6 18 22 23 16 25 C10 23 8.4 18 10.8 14.6 C10.4 16 11 18 13.4 19 C11 15 13 12 16 9Z" fill="#c0283a" stroke="#e8b84a" stroke-width=".8"/><circle cx="16" cy="20" r="1.8" fill="#ffd27a"/>
            """,
        ["hearthforge"] = """
            <path d="M5 29 V14 C5 7.5 10 3 16 3 C22 3 27 7.5 27 14 V29Z" fill="#2a1a12" stroke="#c27a47" stroke-width="1.5"/><path d="M8.5 29 V15 C8.5 10.5 12 7 16 7 C20 7 23.5 10.5 23.5 15 V29Z" fill="#120a06"/><path d="M16 11 C19.5 15 21 18.5 19 22.6 C21.6 21.6 21.4 19 21 18 C23.4 21.6 21.4 27 16 27.5 C10.6 27 8.6 21.6 11 18 C10.6 19 10.4 21.6 13 22.6 C11 18.5 12.5 15 16 11Z" fill="#ff8a3a"/><path d="M16 17 C17.6 19 18 21 16 24 C14 21 14.4 19 16 17Z" fill="#ffe0a0"/><rect x="9" y="26.6" width="14" height="2.4" fill="#6b4a32" stroke="#c27a47" stroke-width=".6"/>
            """,
        ["outlaw"] = """
            <path d="M3.5 5 L28 3.5 L29 27.5 L4.5 29Z" fill="#2a2018" stroke="#a08a5a" stroke-width="1.3" stroke-dasharray="5 1.5"/><path d="M8 7.5 L24 24.5 M24 7.5 L8 24.5" stroke="#c8b48c" stroke-width="2.4" stroke-linecap="round"/><path d="M8 7.5 L11.5 9.5 L10 11 Z M24 7.5 L20.5 9.5 L22 11Z" fill="#c8b48c"/><circle cx="16" cy="16" r="3.4" fill="#2a2018" stroke="#8a4a2a" stroke-width="1.2"/><path d="M14.6 15.2 h.1 M17.3 15.2 h.1 M14.8 17.6 L17.2 17.6" stroke="#c8b48c" stroke-width="1" stroke-linecap="round"/>
            """,
        ["institute-of-magic"] = """
            <rect x="3" y="3" width="26" height="26" rx="2" fill="#1e2636" stroke="#9aa8bc" stroke-width="1.4"/><path d="M5.5 23 C9 21 13 21 16 23 C19 21 23 21 26.5 23 V12 C23 10 19 10 16 12 C13 10 9 10 5.5 12Z" fill="#e8e2d0" stroke="#1a1e28" stroke-width=".8"/><path d="M16 12 V23" stroke="#1a1e28" stroke-width=".8"/><path d="M8 14.5 h5 M8 16.5 h5 M8 18.5 h4 M19 14.5 h5 M19 16.5 h5 M19 18.5 h3" stroke="#6a7488" stroke-width=".7"/><path d="M16 3.6 L16.8 6.2 L19.4 7 L16.8 7.8 L16 10.4 L15.2 7.8 L12.6 7 L15.2 6.2Z" fill="#cfe0ff" stroke="#1a1e28" stroke-width=".5"/>
            """,
        ["church-of-talos"] = """
            <circle cx="16" cy="16" r="13" fill="#202838" stroke="#e8cf6a" stroke-width="1.4"/><path d="M29 16 L26.2 18.7" stroke="#e8cf6a" stroke-width="1"/><path d="M27.3 22.5 L23.5 23.5" stroke="#e8cf6a" stroke-width="1"/><path d="M22.5 27.3 L18.8 26.2" stroke="#e8cf6a" stroke-width="1"/><path d="M16 29 L13.3 26.2" stroke="#e8cf6a" stroke-width="1"/><path d="M9.5 27.3 L8.5 23.5" stroke="#e8cf6a" stroke-width="1"/><path d="M4.7 22.5 L5.8 18.8" stroke="#e8cf6a" stroke-width="1"/><path d="M3 16 L5.8 13.3" stroke="#e8cf6a" stroke-width="1"/><path d="M4.7 9.5 L8.5 8.5" stroke="#e8cf6a" stroke-width="1"/><path d="M9.5 4.7 L13.2 5.8" stroke="#e8cf6a" stroke-width="1"/><path d="M16 3 L18.7 5.8" stroke="#e8cf6a" stroke-width="1"/><path d="M22.5 4.7 L23.5 8.5" stroke="#e8cf6a" stroke-width="1"/><path d="M27.3 9.5 L26.2 13.2" stroke="#e8cf6a" stroke-width="1"/><path d="M18.5 4.5 L10.5 17.2 H15.4 L12.6 27.5 L22 13.4 H16.8 L20.6 4.5Z" fill="#ffe27a" stroke="#1a1a22" stroke-width=".8" stroke-linejoin="round"/>
            """,
        ["vampiric"] = """
            <path d="M16 29.5 C9 26 5 21 5 14 V6.5 L16 3 L27 6.5 V14 C27 21 23 26 16 29.5Z" fill="#2a0a12" stroke="#d8ae4a" stroke-width="1.3"/><path d="M9.5 9 L11.5 12.5 L13.6 9.4 L16 13 L18.4 9.4 L20.5 12.5 L22.5 9 L21.6 14.6 H10.4Z" fill="#d8ae4a" stroke="#1a0608" stroke-width=".6"/><path d="M16 16.5 C13.5 14.6 9.5 15.2 7.6 17.6 C10 17.4 11 18.6 11.6 20 C12.6 18.8 14.4 18.8 16 20.4 C17.6 18.8 19.4 18.8 20.4 20 C21 18.6 22 17.4 24.4 17.6 C22.5 15.2 18.5 14.6 16 16.5Z" fill="#a0101a" stroke="#1a0608" stroke-width=".6"/><path d="M16 21 C17.6 23.2 17.8 24.6 16 26 C14.2 24.6 14.4 23.2 16 21Z" fill="#e0303a"/>
            """,
    };
}
