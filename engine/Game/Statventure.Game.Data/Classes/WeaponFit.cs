using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Items;

namespace Statventure.Game.Data.Classes;

/// <summary>Whether a weapon is one a class means (the old <c>weaponMatches</c> and <c>classWeaponBonus</c>, combat.js 2308–2316, app.js 670–684).</summary>
public static class WeaponFit
{
    /// <summary>Bare hands, and a quarterstaff, which has every bonus theirs.</summary>
    public const string Unarmed = "unarmed";
    /// <summary>Held in one hand.</summary>
    public const string OneHanded = "one-handed";
    /// <summary>Held in one hand, or a bow.</summary>
    public const string OneHandedOrBow = "one-handed-or-bow";
    /// <summary>A bow; also a ranged weapon called one.</summary>
    public const string Bow = "bow";
    /// <summary>What a beast has of its own: claws, horns.</summary>
    public const string Natural = "natural";

    /// <summary>Every type that can be asked for (<see cref="Fits"/>), as <see cref="Effects.EffectHelp.WeaponType"/> names them.</summary>
    public static IReadOnlyList<string> Types { get; } = ["melee", "ranged", Bow, "magic-wand", "spell-staff", OneHanded, OneHandedOrBow, Unarmed, Natural];

    /// <summary>Whether <paramref name="weapon"/> (none: bare hands) is of the type <paramref name="wanted"/> (empty or <c>all</c>: every weapon, bare hands too).</summary>
    public static bool Fits(string wanted, GameItem? weapon)
    {
        wanted = ArtifactFold.NormalizeWeaponType(wanted);
        if (wanted is "" or "all")
            return true;
        if (weapon is null)
            return wanted is Unarmed or "melee";
        return wanted switch
        {
            Unarmed => weapon.UnarmedBonuses,
            OneHanded => InOneHand(weapon),
            OneHandedOrBow => InOneHand(weapon) || IsBow(weapon),
            Bow => IsBow(weapon),
            Natural => weapon.Forge is ForgeNaturalWeaponItem,
            "ranged" => IsBow(weapon) || TypeOf(weapon) == wanted,
            _ => TypeOf(weapon) == wanted,
        };
    }

    /// <summary>Whether the weapon is a sword or a rapier held in one hand, as a fencer fights.</summary>
    public static bool IsFencers(GameItem? weapon) => weapon is { Category: "weapon", Handed: 1 } && (IsNamed(weapon, "sword") || IsNamed(weapon, "rapier"));

    static bool InOneHand(GameItem weapon) => (weapon.Handed ?? 1) == 1;

    static bool IsBow(GameItem weapon) => weapon.Forge is ForgeWeaponItem { IsBow: true } || TypeOf(weapon) is "bow" or "shortbow" or "longbow" || TypeOf(weapon) == "ranged" && IsNamed(weapon, "bow");

    static string TypeOf(GameItem weapon) => ArtifactFold.NormalizeWeaponType(weapon.Type);

    static bool IsNamed(GameItem weapon, string word) => weapon.Name.Contains(word, StringComparison.OrdinalIgnoreCase);
}
