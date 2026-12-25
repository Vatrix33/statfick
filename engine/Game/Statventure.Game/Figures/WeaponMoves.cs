using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Forge;

namespace Statventure.Game.Figures;

/// <summary>How a figure holds its weapon while nothing else asks for its arms (the user's Q56), as the battle's state machine numbers them (its parameter <c>stance</c>).</summary>
public enum WeaponHold
{
    /// <summary>In one hand, a shield or a second weapon in the other: the clips' own arms.</summary>
    OneHanded,
    /// <summary><c>hold-two-handed</c>.</summary>
    TwoHanded,
    /// <summary>A staff or a wand: <c>hold-staff</c>.</summary>
    Staff,
    /// <summary>Bare hands and natural weapons: <c>hold-unarmed</c>.</summary>
    Unarmed,
    /// <summary><c>hold-bow</c>.</summary>
    Bow,
    /// <summary><c>hold-crossbow</c>.</summary>
    Crossbow,
}

/// <summary>
/// How a weapon is held and struck with (GM5 step B1; Docs/Game/Hero.md, "How it works", step 4b's clip table): its
/// <see cref="Hold"/> and the clip of its blow, which starts and ends in that hold. The table names the common weapons; one
/// it doesn't name goes with its likeness, else by the hands it takes, so a mod's new weapon is swung too.
/// </summary>
public sealed record WeaponMoves(WeaponHold Hold, string Attack)
{
    /// <summary>The blow of a weapon in the left hand, whatever it is.</summary>
    public const string OffHand = "swing-off-hand";

    /// <summary>The thrust of a spear or a lance in both hands, a clip not every library has: without it they are swung.</summary>
    public const string BothHandsThrust = "thrust-two-handed";

    /// <summary>
    /// The moves of <paramref name="weapon"/>; with <paramref name="offHandEmpty"/> a weapon made for it (the spear) is wielded in
    /// both hands, and with <paramref name="thrusts"/> a spear or a lance in them thrusts (<see cref="BothHandsThrust"/>).
    /// </summary>
    public static WeaponMoves Of(Weapon weapon, bool offHandEmpty, bool thrusts = false)
    {
        var item = weapon.Item?.Forge as ForgeWeaponItem;
        var unforged = weapon.Item?.Forge as ForgePlaceholderItem;
        // Bare hands, and what a beast is born with.
        if (item is null && unforged is null)
            return new(WeaponHold.Unarmed, "punch");
        // Plasma Blade is a wand that cuts like a longsword. Gear that isn't forged yet (the test enemies') is held as the first
        // kind it may become, which it is named after.
        var type = item is null ? unforged!.ForgedAs.FirstOrDefault() : item.AttacksAs ?? weapon.Item!.ForgedSpec?.Type;
        if (type is not null && PartModelPaths.Crossbows.Contains(type))
            return new(WeaponHold.Crossbow, "crossbow");
        if (item?.IsBow ?? weapon.Type == "ranged")
            return new(WeaponHold.Bow, "bow");
        // The quarterstaff is a staff in the hands, though it is no caster's.
        if (type is "staff" or "wand" or "quarterstaff")
            return new(WeaponHold.Staff, "strike");
        if (weapon.Handed == 2 || offHandEmpty && item?.TwoHandedPrimaryBonus > 0)
            return new(WeaponHold.TwoHanded, thrusts && type is "spear" or "lance" ? BothHandsThrust : "swing-two-handed");
        return new(WeaponHold.OneHanded, type switch { "dagger" => "stab", "rapier" or "spear" => "thrust", _ => "swing" });
    }
}
