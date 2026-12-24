using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Shops;

namespace Statventure.Game.Tests;

/// <summary>What the anvil does otherwise than the old one, or for later milestones (<see cref="Anvil"/>, GM6 step A5); the rest is <see cref="OldAnvilTests"/>'.</summary>
public class AnvilTests
{
    const string Sword = "weapon-forged-longsword-20-hfdws-rtrei-dwque-s0", NewSword = "weapon-forged-longsword-20-hfdws-rtiro-dwque-s0";
    const string Axe = "weapon-forged-greataxe-20-hfdam-elque-abrei-s0", NewAxe = "weapon-forged-greataxe-20-hfdam-rtiro-abrei-s0";
    const string Plate = "armor-forged-full-plate-20-rtdam-rtsca-abraw-s0", Robe = "armor-forged-robe-20-elmag-elwoo-imste-s0";
    const string Staff = "weapon-forged-staff-20-abhem1-eloak-elblk", Bow = "weapon-forged-longbow-28-hfman-rtpin-hmsth-s0";
    const string Mary = "weapon-masterwork-bloody-mary-20-bbmyt-abrei-rtrei-s0";

    static readonly ReforgeParts Iron = new(new ForgePartOption("roundtable", "iron"));

    static Anvil Of(ForgeAnvil kind, double discount = 0) => new(ItemRulesTests.Rules, kind, discount);

    static ActorGear Gear(string[] items, string? primary = null, string? off = null, string? armor = null, params string[] favourites) =>
        new() { Items = items, Equipment = new() { PrimaryHand = primary, OffHand = off, Armor = armor }, Favourites = favourites };

    static AnvilParty Party(ActorGear gear, params GearOwner[] companions) => new(new Purse { Platinum = 9 }, gear, companions);

    static string Listed(AnvilParty party, ForgeAnvil kind = ForgeAnvil.Smith) =>
        string.Join("; ", Of(kind).Pieces(party).Select(one => $"{one.Id.Split('-')[2]} {one.Slot?.ToString() ?? "spare"} {one.Count} {one.Place}"));

    static AnvilResult Reforged(AnvilParty party, string id, EquipmentSlot? slot, string? companion = null)
    {
        var result = Of(ForgeAnvil.Smith).Reforge(party, new AnvilPiece(companion, id, slot, 1, ""), Iron);
        Assert.True(result.Success, result.Message);
        return result;
    }

    /// <summary>GM6-10: worn copies are entries of their own, a two-handed weapon one, the spare ones share one; the hero's in the pack's order, then the companions'. Two alike worn at once are told apart by their hands (GM6-19).</summary>
    [Fact]
    public void EachWornCopyIsAnEntryOfItsOwn()
    {
        var alda = new GearOwner("alda", "Alda", Gear([Sword, Sword, Plate, Axe], Sword, Sword, Plate));
        var berta = new GearOwner("berta", "Berta", Gear([Robe], armor: Robe));
        Assert.Equal("full Armor 1 Your pack · equipped; longsword PrimaryHand 1 Your pack · main hand; longsword OffHand 1 Your pack · off hand; longsword spare 2 Your pack; "
            + "greataxe spare 1 Your pack; longsword PrimaryHand 1 Alda · main hand; longsword OffHand 1 Alda · off hand; full Armor 1 Alda · worn",
            Listed(Party(Gear([Plate, Sword, Axe, Sword, Robe, Sword, Staff, Sword, "consumable-tripwire"], Sword, Sword, Plate), alda, berta)));
        Assert.Equal("greataxe PrimaryHand 1 Your pack · equipped; greataxe spare 1 Your pack", Listed(Party(Gear([Axe, Axe], Axe, Axe))));
        Assert.Equal("", Listed(Party(Gear([Robe, Mary, "weapon-forged-nothing"]))));
        Assert.Equal("robe spare 1 Your pack", Listed(Party(Gear([Robe, Mary])), ForgeAnvil.Tailor));
        Assert.Equal("staff spare 1 Your pack", Listed(Party(Gear([Robe, Staff])), ForgeAnvil.Institute));
        Assert.Equal("bloody spare 1 Your pack", Listed(Party(Gear([Robe, Mary])), ForgeAnvil.Hearth));
    }

    /// <summary>GM6-10: the worn one or the spare, whichever was chosen; in the pack the new piece stands in the old one's place.</summary>
    [Fact]
    public void OnlyTheChosenCopyChanges()
    {
        var party = Party(Gear([Axe, Sword, Plate, Sword], Sword));
        var worn = Reforged(party, Sword, EquipmentSlot.PrimaryHand);
        Assert.Equal(Gear([Axe, NewSword, Plate, Sword], NewSword), worn.Party.Gear);
        Assert.Equal(new AnvilPiece(null, NewSword, EquipmentSlot.PrimaryHand, 1, "Your pack · equipped"), worn.Piece);
        var spare = Reforged(party, Sword, null);
        Assert.Equal(Gear([Axe, NewSword, Plate, Sword], Sword), spare.Party.Gear);
        Assert.Equal(new AnvilPiece(null, NewSword, null, 1, "Your pack"), spare.Piece);

        var both = Party(Gear([Sword, Sword], Sword, Sword));
        Assert.Equal(Gear([NewSword, Sword], NewSword, Sword), Reforged(both, Sword, EquipmentSlot.PrimaryHand).Party.Gear);
        Assert.Equal(Gear([NewSword, Sword], Sword, NewSword), Reforged(both, Sword, EquipmentSlot.OffHand).Party.Gear);
        Assert.Equal(Gear([NewAxe, Axe], NewAxe, NewAxe), Reforged(Party(Gear([Axe, Axe], Axe, Axe)), Axe, EquipmentSlot.PrimaryHand).Party.Gear);
        Assert.Equal(Gear([NewAxe, Axe], Axe, Axe), Reforged(Party(Gear([Axe, Axe], Axe, Axe)), Axe, null).Party.Gear);
    }

    [Fact]
    public void ACompanionsPieceChangesOnlyThere()
    {
        var gear = Gear([Sword], Sword);
        var party = Party(gear, new("alda", "Alda", Gear([Axe, Sword, Sword], Sword, Sword)), new("berta", "Berta", Gear([], Sword)));
        var alda = Reforged(party, Sword, EquipmentSlot.OffHand, "alda");
        Assert.Equal(gear, alda.Party.Gear);
        Assert.Equal([new("alda", "Alda", Gear([Axe, NewSword, Sword], Sword, NewSword)), party.Companions[1]], alda.Party.Companions);
        Assert.Equal(new AnvilPiece("alda", NewSword, EquipmentSlot.OffHand, 1, "Alda · worn"), alda.Piece);
        // Worn, but not in her pack.
        Assert.Equal([party.Companions[0], new("berta", "Berta", Gear([], NewSword))], Reforged(party, Sword, EquipmentSlot.PrimaryHand, "berta").Party.Companions);
    }

    /// <summary>The mark goes over to the new piece, and leaves the old with its last copy (T 12); what was no favourite becomes none.</summary>
    [Fact]
    public void TheFavouritesMarkGoesWithThePiece()
    {
        static IReadOnlyList<string> After(ActorGear gear) => Reforged(Party(gear), Sword, null).Party.Gear.Favourites;
        Assert.Equal([Axe, NewSword], After(Gear([Sword], favourites: [Sword, Axe])));
        Assert.Equal([Sword, Axe, NewSword], After(Gear([Sword, Sword], favourites: [Sword, Axe])));
        Assert.Equal([NewSword, Axe], After(Gear([Sword, NewSword], favourites: [NewSword, Sword, Axe])));
        Assert.Equal([Axe], After(Gear([Sword], favourites: [Axe])));
    }

    /// <summary>GM6-11: every paid reforge counts, a companion's too, and a bow's twice over: once as a bow.</summary>
    [Fact]
    public void EveryPaidReforgeIsCounted()
    {
        var party = Party(Gear([Sword, Bow]), new GearOwner("alda", "Alda", Gear([Plate], armor: Plate))) with { Counts = new(4, 2) };
        var one = Reforged(party, Sword, null).Party;
        Assert.Equal(new ReforgeCounts(5, 2), one.Counts);
        var smith = Of(ForgeAnvil.Smith);
        var plate = smith.Reforge(one, new("alda", Plate, EquipmentSlot.Armor, 1, ""), new(new ForgePartOption("roundtable", "linen"))).Party;
        Assert.Equal(new ReforgeCounts(6, 2), plate.Counts);
        var bow = smith.Reforge(plate, new(null, Bow, null, 1, ""), new(smith.Options(Bow, default, 1).First(option => !option.Chosen).Part)).Party;
        Assert.Equal(new ReforgeCounts(7, 3), bow.Counts);
        Assert.Equal(bow, smith.Reforge(bow, new(null, Sword, null, 1, ""), Iron).Party);
    }

    /// <summary>The new name and the price; where the name stays, the changed parts in their order (GM6-35).</summary>
    [Fact]
    public void AReforgeSaysWhatCameOfIt()
    {
        static string Said(ReforgeParts parts, string id = Axe) => Of(ForgeAnvil.Smith, 15).Reforge(Party(Gear([id])), new(null, id, null, 1, ""), parts).Message;
        static ForgePartOption Part(string maker, string material) => new(maker, material);
        Assert.Equal("Surehit Damascus Steel Greataxe was reforged into Empowered Damascus Steel Greataxe for 3 Gold · 6 Silver.", Said(new(null, Part("elven", "quenchwood"))));
        Assert.Equal("Surehit Damascus Steel Greataxe was reforged: Iron Pommel, Boreum Long Handle.", Said(new(Part("roundtable", "iron"), Part("dwarven", "boreum"))));
        Assert.Equal("Surehit Damascus Steel Greataxe was reforged: Boreum Long Handle.", Said(new(null, Part("dwarven", "boreum"))));
        // The part it has, chosen again, isn't one that changed; the same material by another maker is, and says whose.
        Assert.Equal("Surehit Damascus Steel Greataxe was reforged: Boreum Long Handle.", Said(new(Part("elven", "quenchwood"), Part("dwarven", "boreum"))));
        Assert.Equal("Surehit Damascus Steel Greataxe was reforged: Quenchwood Pommel by Dwarven.", Said(new(Part("dwarven", "quenchwood"))));
    }

    [Fact]
    public void ARefusalChangesNothing()
    {
        var party = Party(Gear([Sword, Axe], Sword));
        void Refuses(string why, AnvilPiece piece, ReforgeParts parts, ForgeAnvil kind = ForgeAnvil.Smith, AnvilParty? of = null, bool gone = false)
        {
            var result = Of(kind).Reforge(of ?? party, piece, parts);
            Assert.Equal((why, false, gone ? null : piece), (result.Message, result.Success, result.Piece));
            Assert.Same(of ?? party, result.Party);
        }
        var worn = new AnvilPiece(null, Sword, EquipmentSlot.PrimaryHand, 1, "Your pack · equipped");
        Refuses("Choose a new part first.", worn, default);
        Refuses("Choose a new part first.", worn, new(new ForgePartOption("roundtable", "reinforced-wood")));
        Refuses("That part can't go on this piece.", worn, new(new ForgePartOption("outlaw", "iron")));
        Refuses("The Tailor reforges clothing only.", worn, Iron, ForgeAnvil.Tailor);
        Refuses("This piece can't be reforged.", worn with { Id = "consumable-tripwire" }, Iron);
        Refuses("You can't afford the reforge.", worn, Iron, of: party with { Purse = new Purse { Gold = 3, Silver = 59 } });
        // No spare one, not in that hand, nobody of that name.
        Refuses("That piece is no longer there.", worn with { Slot = null }, Iron, gone: true);
        Refuses("That piece is no longer there.", worn with { Slot = EquipmentSlot.OffHand }, Iron, gone: true);
        Refuses("That piece is no longer there.", worn with { Companion = "alda" }, Iron, gone: true);
    }

    /// <summary>The price is what the button says and the purse pays, a discount off the whole of it, rounded as the old game rounds (Hearth Home's 15 %, GM13).</summary>
    [Fact]
    public void ADiscountComesOffTheWholePrice()
    {
        var both = Iron with { Third = new ForgePartOption("roundtable", "reinforced-wood") };
        double Price(double discount) => Of(ForgeAnvil.Smith, discount).Offer(new Purse(), Sword, both).Price;
        // 360 and 1,800; 3.4375 % off 2,160 is 2,085.75, 3.75 % 2,079, 1.875 % 2,119.5.
        Assert.Equal((2160, 1836, 2160, 2086, 2120), (Price(0), Price(15), Price(-10), Price(3.4375), Price(1.875)));
        // Halves go up, where C# would go to the even number: 360 less 3.75 % is 346.5.
        Assert.Equal(347, Of(ForgeAnvil.Smith, 3.75).Offer(new Purse(), Sword, Iron).Price);

        var hearth = Of(ForgeAnvil.Hearth, 15);
        var party = Party(Gear([Mary])) with { Purse = new Purse { Silver = 306 } };
        var steel = new ReforgeParts(hearth.Options(Mary, default, 1).First(option => option.Price == 306).Part);
        Assert.Equal(new AnvilOffer(null, 0, "Only Hearth Home reforges masterworks."), Of(ForgeAnvil.Smith).Offer(party.Purse, Mary, steel));
        Assert.Equal("", hearth.Offer(party.Purse, Mary, steel).Reason);
        Assert.Equal("You can't afford it.", hearth.Offer(new Purse { Silver = 305 }, Mary, steel).Reason);
        var done = hearth.Reforge(party, new(null, Mary, null, 1, ""), steel);
        Assert.Equal((true, new Purse()), (done.Success, done.Party.Purse));
    }

    /// <summary>An option's price is what choosing it adds: beside a changed inscription a handle brings the ink's new price along (R16), up or down.</summary>
    [Fact]
    public void AnOptionShowsWhatItAdds()
    {
        var institute = Of(ForgeAnvil.Institute);
        double Price(string id, ReforgeParts parts, int index, string material) => institute.Options(id, parts, index).First(option => option.Part.Material == material).Price;
        ReforgeParts Ink(string id) => new(null, institute.Options(id, default, 2).First(option => !option.Chosen).Part);
        // Oak (here another maker's) is common, birch uncommon.
        Assert.Equal((360, 1800), (Price(Staff, default, 1, "oakwood"), Price(Staff, default, 1, "elven-birch")));
        Assert.Equal((360, 1800 + 1800 - 360), (Price(Staff, Ink(Staff), 1, "oakwood"), Price(Staff, Ink(Staff), 1, "elven-birch")));
        var birch = Staff.Replace("eloak", "ctbir");
        Assert.Equal(360 + 360 - 1800, Price(birch, Ink(birch), 1, "oakwood"));
        // The whole price beside it (GM6-20): the ink's for birch, then for oak with the oak.
        Assert.Equal((-1080, 720), institute.Options(birch, Ink(birch), 1).Where(option => option.Part.Material == "oakwood").Select(option => (option.Price, option.Total)).First());
        var half = new Anvil(ItemRulesTests.Rules, ForgeAnvil.Institute, discountPercent: 50);
        Assert.Equal((-540, 360), half.Options(birch, Ink(birch), 1).Where(option => option.Part.Material == "oakwood").Select(option => (option.Price, option.Total)).First());
        Assert.Equal(["elven/oakwood"], institute.Options(Staff, default, 1).Where(option => option.Chosen).Select(option => $"{option.Part.Maker}/{option.Part.Material}"));
        // A part the piece hasn't, a piece the anvil doesn't take.
        Assert.Empty(Of(ForgeAnvil.Smith).Options("weapon-forged-quarterstaff-20-rtoak-rtiro-x-s0", default, 2));
        Assert.Empty(institute.Options(Sword, default, 1));
    }

    /// <summary>The Mastersmith's finer parts (GM8) are a number handed in: listed, priced and made.</summary>
    [Fact]
    public void AHigherLimitIsListedAndMade()
    {
        var finer = new Anvil(ItemRulesTests.Rules, ForgeAnvil.Smith, rarityAbove: 1);
        var rare = finer.Options(Sword, default, 1).First(option => option.Price == 7200).Part;
        Assert.DoesNotContain(Of(ForgeAnvil.Smith).Options(Sword, default, 1), option => option.Part == rare);
        Assert.True(finer.Reforge(Party(Gear([Sword])), new(null, Sword, null, 1, ""), new(rare)).Success);
    }
}
