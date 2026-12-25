using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Forge;

namespace Statventure.Game.Screens.Battle;

/// <summary>What a blow is like: a sword's cut, claws, a mace's knock, a spear's thrust, an arrow, a bare fist.</summary>
enum BlowKind { Blade, Claws, Blunt, Point, Shot, Fist }

/// <summary>
/// What a weapon strikes like, whoever strikes with it: what is heard of a blow (<see cref="BattleSounds"/>, step D5) and what is
/// seen of it (<see cref="StageEffects"/>, step D2) go by the same list.
/// </summary>
static class Blows
{
    /// <summary>
    /// The weapon's own kind ("mace", "beast-claws"; none for bare hands) and what it strikes like: one the lists don't name (a
    /// mod's) cuts, or pierces if it is shot. Gear that isn't forged yet (the test enemies') is the first kind it may become, as
    /// it is held (<see cref="Figures.WeaponMoves"/>).
    /// </summary>
    public static (string? Kind, BlowKind Like) Of(Weapon weapon)
    {
        if (weapon.Unarmed)
            return (null, weapon.Strikes switch
            {
                UnarmedName.Claws => BlowKind.Claws,
                UnarmedName.Blunt => BlowKind.Blunt,
                UnarmedName.Point => BlowKind.Point,
                UnarmedName.Blade => BlowKind.Blade,
                _ => BlowKind.Fist,
            });
        // (A crossbow is a bow too.)
        var (kind, shot) = weapon.Item!.Forge switch
        {
            ForgeNaturalWeaponItem natural => (natural.Natural, false),
            ForgeWeaponItem forged => (forged.AttacksAs ?? weapon.Item.ForgedSpec?.Type, forged.IsBow),
            ForgePlaceholderItem unforged => (unforged.ForgedAs.FirstOrDefault(), weapon.Type == "ranged"),
            _ => (null, false),
        };
        return (kind, kind switch
        {
            _ when shot => BlowKind.Shot,
            "mace" or "club" or "greatclub" or "greathammer" or "flail" or "quarterstaff" or "staff" or "wand" or "vulcanic-ram-horns" => BlowKind.Blunt,
            "spear" or "lance" or "rapier" or "sunhorn-antlers" => BlowKind.Point,
            "beast-claws" or "stardragon-claws" => BlowKind.Claws,
            _ => BlowKind.Blade,
        });
    }
}
