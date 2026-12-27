namespace Statventure.Game.Data.Shops;

// The Institute of Magic's goods (old-game/scripts/magic-tower.js 70–89).
public sealed partial class StockMaker
{
    /// <summary>The Institute, as the maker of the main part of all it sells.</summary>
    const string Institute = "institute-of-magic";

    const int InstituteCasters = 6, InstituteClothes = 6, InstituteSpells = 12;

    /// <summary><see cref="StockUp"/> for the Institute (none: it wasn't looked into yet): new goods come when they come to every shop.</summary>
    public InstituteStock StockUpInstitute(InstituteStock? stock, double level, double minutes, Func<double> random) =>
        stock is not null && !StockRules.GoodsChanged(stock.Window, minutes, Settings.WindowMinutes)
            ? stock
            : MakeInstitute(level, random) with { Window = StockRules.Window(minutes, Settings.WindowMinutes) };

    /// <summary>The Institute's goods, in the old order of draws: staffs and wands, clothing, Doctor's Orders, the spells. None of these is one the hero can't learn yet, as one in ten Towers has.</summary>
    InstituteStock MakeInstitute(double level, Func<double> random)
    {
        var casters = Forged(InstituteCasters, () => items.Forge.Generate(new() { Level = level, CasterShare = 1, Maker = Institute }, random));
        var clothes = Forged(InstituteClothes, () => Armour(level, clothing: true, vampiric: false, random, Institute));
        var orders = items.Forged(() => items.Forge.GenerateMasterwork(InstituteStock.DoctorsOrders, level, random));
        return new()
        {
            Casters = Single(casters), Clothing = Single(orders is null ? clothes : [.. clothes, orders.Id]),
            Spells = [.. DrawLearnable(InstituteSpells, level, random).Select(spell => spell.Id)],
        };
    }
}
