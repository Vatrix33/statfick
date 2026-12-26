using Statventure.Core;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Shops;
using Statventure.Game.Screens.Battle;
using Statventure.Game.Screens.Inventory;
using Statventure.Packs;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>
/// What a mod's data did to the shops, the anvil and the purse that the game's own can't (a review of GM6, 2026-12-23): entries
/// that each pass their checks, over the game's data. A piece the forge can't make or read back stays off the shelf, everything
/// else is there as ever, and nobody loses coins or gear. What the checks refuse is in <see cref="ForgeRecordTests"/>.
/// </summary>
public class ModFaultTests
{
    const string Sword = "weapon-forged-longsword-20-abdam-hfoak-hfque-s0", Plate = "armor-forged-full-plate-20-hmdws-hmraw-hmraw-s0";

    static ShopSettlement Castle => OldTowns.Castle;
    static ShopSettlement Town => OldTowns.Town;

    /// <summary>The game's data with mods' entries mounted over it, as a game with these mods has it.</summary>
    sealed class Modded : IDisposable
    {
        readonly ScratchFolder _folder = new();
        readonly VirtualFileSystem _data;

        public Modded(params (string Folder, string Name, object Record)[] entries)
        {
            foreach (var (folder, name, record) in entries)
            {
                var file = _folder[$"{folder}/{name}.json"];
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                File.WriteAllBytes(file, RecordSerializer.ToJsonUtf8(record.GetType(), record));
            }
            _data = new([Mount.Folder(Path.Combine(RaceOracle.Engine, "Assets", "Data")), Mount.Folder(_folder.Root)]);
            var lookup = TestLooks.Lookup(_data);
            Problems = [.. entries.SelectMany(entry => RecordChecks.Check(entry.Record, _data, lookup)).Select(problem => problem.ToString())];
            Rules = ItemRules.Load(_data);
        }

        /// <summary>What the mod check finds in the entries, each checked over all of them.</summary>
        public IReadOnlyList<string> Problems { get; }

        public ItemRules Rules { get; }

        public SettlementStock Stock(ShopSettlement place, ulong seed, double level = 40) =>
            new StockMaker(Rules, OldTowns.Goods).StockUp(new(), place, level, 0, Draws.From(seed).Next).Settlements[place.Id];

        /// <summary>Many stocks of a place: every shelf full, every piece on it one the rules can read. All the pieces.</summary>
        public List<GameItem> FullShelves(ShopSettlement place, ulong stocks = 30)
        {
            var pieces = new List<GameItem>();
            for (ulong seed = 0; seed < stocks; seed++)
            {
                var stock = Stock(place, seed);
                Assert.Equal(place.CastleCity ? (9, 6, 6) : (6, 4, 0), (stock.Blacksmith.Count, stock.Tailor.Count, stock.Tower.Count));
                pieces.AddRange(stock.Blacksmith.Concat(stock.Tailor).Concat(stock.Tower).Select(entry => Rules.Get(entry.Item) ?? throw new InvalidOperationException(entry.Item)));
            }
            return pieces;
        }

        public void Dispose()
        {
            _data.Dispose();
            _folder.Dispose();
        }
    }

    static T Game<T>(string folder, string id) where T : class => (T)OldForgeTables.Records.Single(r => r.Path == folder + "/" + id).Record;

    static ForgeMasterwork Masterwork(string id) => Game<ForgeMasterwork>(ForgeNames.MasterworksFolder, id);
    static ForgeMaker Maker(string id) => Game<ForgeMaker>(ForgeNames.MakersFolder, id);
    static ForgeWeapon Weapon(string id) => Game<ForgeWeapon>(ForgeNames.WeaponsFolder, id);

    static ForgeShopOffer Offer(double quantity = 2) => new() { RegionId = Town.RegionId, SettlementId = Town.Id, CostItemId = "key-item-blood-crystal", CostQuantity = quantity };

    static ActorSheet Hero(double silver, params string[] pack) => new() { Purse = ShopRules.Earn(new(), silver), Gear = new() { Items = pack } };

    // ---- The purse ----

    /// <summary>A rune may be of any rarity, but only three have a price: another adds none to its piece, and the piece still sells for its own.</summary>
    [Fact]
    public void ARuneWithoutAPriceAddsNoneToItsPiece()
    {
        var muscle = Game<ForgeRune>(ForgeNames.RunesFolder, "muscle");
        foreach (var rarity in new[] { "common", "uncommon", "masterwork", "exotic", "rare" })
        {
            using var mod = new Modded((ForgeNames.RunesFolder, "spark", muscle with { Name = "Rune of the Spark", Code = "spq", Rarity = rarity }));
            Assert.Empty(mod.Problems);
            foreach (var (bare, held) in new[] { ("weapon-forged-longsword-50-abdam-hfoak-hfque-s1", "spq"), ("armor-forged-full-plate-50-hmdws-hmraw-hmraw-s1", "spq") })
            {
                var (without, with) = (mod.Rules.Get(bare)!.PriceSilver, mod.Rules.Get(bare + held)!.PriceSilver);
                if (rarity == "rare")
                    Assert.True(with > without, $"{with}, without the rune {without}");
                else
                    Assert.Equal(without, with);
                var sale = new TradeRules(mod.Rules).Sell(ShopKind.Blacksmith, Hero(1234567, Sword, bare + held), [new() { Item = bare + held, Quantity = 1 }], TradeBonuses.None);
                Assert.Equal((1, Math.Floor(with / 2)), (sale.Count, sale.Silver));
                Assert.Equal(1234567 + Math.Floor(with / 2), ShopRules.WalletValue(sale.Hero.Purse));
            }
        }
    }

    /// <summary>Whatever a price comes to, being paid never takes from a purse.</summary>
    [Fact]
    public void BeingPaidNeverCosts()
    {
        var purse = new Purse { Silver = 67, Gold = 45, Platinum = 123 };
        foreach (var nothing in new[] { 0, 0.9, -5, -1e18, double.NaN, double.NegativeInfinity })
            Assert.Equal(purse, ShopRules.Earn(purse, nothing));
        Assert.Equal(purse with { Silver = 79 }, ShopRules.Earn(purse, 12.9));
    }

    // ---- The anvil ----

    /// <summary>
    /// Two mods with one code, each fine by itself: an id can only mean one of the two materials, so the anvil makes that one's parts and
    /// refuses the other's, for nothing, whether the id would name the wrong material or no part at all.
    /// </summary>
    [Fact]
    public void TheAnvilRefusesAPartTheNewIdWouldNotName()
    {
        var (oak, steel) = (Game<ForgeMaterial>(ForgeNames.MaterialsFolder, "oakwood"), Game<ForgeMaterial>(ForgeNames.MaterialsFolder, "steel"));
        // Both go into a longsword's guard; only the wood into its handle.
        var wood = oak with { Name = "Sunwood", Code = "zun", Armor = null, Handle = null };
        var metal = steel with { Name = "Sunsteel", Code = "zun", Armor = null, Weapon = steel.Weapon! with { Order = 5001 } };
        using var mods = new Modded(
            (ForgeNames.MaterialsFolder, "sunwood", wood with { Weapon = wood.Weapon! with { Order = 5000 } }), (ForgeNames.MaterialsFolder, "sunsteel", metal));
        Assert.Equal(2, mods.Problems.Count);
        var anvil = new Anvil(mods.Rules, ForgeAnvil.Smith);
        var party = new AnvilParty(ShopRules.Earn(new(), 100000), new() { Items = [Sword, Plate], Equipment = new() { PrimaryHand = Sword }, Favourites = [Sword] }, []);
        var piece = anvil.Pieces(party)[0];

        AnvilResult With(int part, string material)
        {
            var option = anvil.Options(Sword, new(), part).First(one => one.Part.Material == material).Part;
            return anvil.Reforge(party, piece, new ReforgeParts().With(part, option));
        }
        foreach (var part in new[] { 1, 2 })
        {
            var refused = With(part, "sunwood");
            Assert.Equal((false, "That part can't go on this piece."), (refused.Success, refused.Message));
            Assert.Equal((party, piece), (refused.Party, refused.Piece));
            var option = anvil.Options(Sword, new(), part).First(one => one.Part.Material == "sunwood").Part;
            Assert.Equal(new AnvilOffer(null, 0, "That part can't go on this piece."), anvil.Offer(party.Purse, Sword, new ReforgeParts().With(part, option)));
        }
        var made = With(1, "sunsteel");
        Assert.True(made.Success, made.Message);
        Assert.Equal("sunsteel", mods.Rules.Get(made.Party.Gear.Equipment.PrimaryHand)!.ForgedSpec!.Parts[1]!.Material);
        Assert.Equal(100000 - 360, ShopRules.WalletValue(made.Party.Purse));
    }

    // ---- What a piece is made of ----

    /// <summary>A maker without a bonus ("not set: nothing", as the field says) gives the piece nothing more, on the shelf and on the anvil.</summary>
    [Fact]
    public void AMakerWithoutABonusAddsNothing()
    {
        var oak = Game<ForgeMaterial>(ForgeNames.MaterialsFolder, "oakwood");
        var lodge = new ForgeMaker { Name = "Sun Lodge", Code = "zq", Roles = ["handle", "guard"], Order = 5000 };
        var wood = oak with { Name = "Sunwood", Code = "zun", Armor = null, Handle = null, Weapon = oak.Weapon! with { Makers = ["sun-lodge"], Order = 5000 } };
        using var mod = new Modded((ForgeNames.MakersFolder, "sun-lodge", lodge), (ForgeNames.MaterialsFolder, "sunwood", wood));
        Assert.Empty(mod.Problems);
        Assert.Contains(mod.FullShelves(Town).Concat(mod.FullShelves(Castle)), piece => piece.ForgedSpec!.Parts.Any(part => part?.Maker == "sun-lodge"));

        var anvil = new Anvil(mod.Rules, ForgeAnvil.Smith);
        var party = new AnvilParty(ShopRules.Earn(new(), 100000), new() { Items = [Sword] }, []);
        var made = anvil.Reforge(party, anvil.Pieces(party)[0], new(null, new ForgePartOption("sun-lodge", "sunwood")));
        Assert.True(made.Success, made.Message);
        // The new handle gives what its wood does, as oak, and nothing of the lodge's.
        var forge = mod.Rules.Forge;
        var spec = forge.Decode(made.Party.Gear.Items[0])!;
        var without = forge.Totals(spec with { Parts = [spec.Parts[0], spec.Parts[1], null] });
        Assert.Equal(without with { Crit = without.Crit + oak.Weapon!.Bonus.Crit!.Value }, forge.Totals(spec));
    }

    /// <summary>A maker of jewels and gems whom no stone names is never asked for one; once a stone names them they are.</summary>
    [Fact]
    public void AMakerWithoutAStoneMakesNoStaffs()
    {
        var lodge = Maker("elven") with { Name = "Sun Lodge", Code = "zq", Order = 5000 };
        var ruby = Game<ForgeStone>(ForgeNames.StonesFolder, "ruby");
        using var mod = new Modded((ForgeNames.MakersFolder, "sun-lodge", lodge));
        Assert.Empty(mod.Problems);
        static IEnumerable<string> Cutters(List<GameItem> pieces) => pieces.Select(piece => piece.ForgedSpec!).Where(spec => spec.Type is "staff" or "wand").Select(spec => spec.Parts[0]!.Maker);
        Assert.DoesNotContain("sun-lodge", Cutters(mod.FullShelves(Castle)));
        using var named = new Modded((ForgeNames.MakersFolder, "sun-lodge", lodge), (ForgeNames.StonesFolder, "ruby", ruby with { Makers = [.. ruby.Makers, "sun-lodge"] }));
        Assert.Contains("sun-lodge", Cutters(named.FullShelves(Castle)));
    }

    /// <summary>
    /// A staff's or wand's masterwork without a main maker is made by any maker of its jewel or gem ("not set: any maker who makes
    /// it", as the field says), and its id reads as made; one with a main maker is still theirs alone.
    /// </summary>
    [Fact]
    public void AStaffsMasterworkNeedsNoMainMaker()
    {
        foreach (var (type, element) in new[] { ("staff", null), ("wand", "fire") })
        {
            var gift = Masterwork("lament") with { Name = "Gift", Type = type, Element = element, MainMaker = null, ShopOffer = Offer() };
            using var mod = new Modded((ForgeNames.MasterworksFolder, "gift", gift));
            Assert.Empty(mod.Problems);
            var forge = mod.Rules.Forge;
            var makers = new HashSet<string>();
            for (ulong seed = 0; seed < 60; seed++)
            {
                var spec = forge.GenerateMasterwork("gift", 40, Draws.From(seed).Next)!;
                Assert.Equal(spec.Parts, forge.Decode(forge.Encode(spec))!.Parts);
                Assert.True(element is null || forge.Tables.Stones[spec.Parts[0]!.Material].Element == element);
                Assert.Contains(spec.Parts[0]!.Maker, forge.Tables.Stones[spec.Parts[0]!.Material].Makers);
                makers.Add(spec.Parts[0]!.Maker);
            }
            Assert.True(makers.Count > 1);
            // Only a maker of that part: the Dwarves cut no stones, "qq" is nobody.
            var id = forge.Encode(forge.GenerateMasterwork("gift", 40, Draws.From(1).Next)!);
            var code = forge.Tables.Makers[forge.Decode(id)!.Parts[0]!.Maker].Code;
            Assert.NotNull(forge.Decode(id));
            foreach (var other in new[] { "dw", "qq" })
                Assert.Null(forge.Decode(id.Replace($"-40-{code}", $"-40-{other}", StringComparison.Ordinal)));
            Assert.StartsWith("weapon-masterwork-gift-", mod.Stock(Town, 3).Blacksmith[0].Item);
            mod.FullShelves(Town, 10);
        }
    }

    /// <summary>A main maker who makes no staffs has no spell effects to add; the staff is theirs all the same.</summary>
    [Fact]
    public void AStaffsMainMakerNeedntMakeStaffs()
    {
        Assert.Null(Maker("roundtable").Caster);
        using var mod = new Modded((ForgeNames.MasterworksFolder, "gift", Masterwork("lament") with { Name = "Gift", MainMaker = "roundtable" }));
        Assert.Empty(mod.Problems);
        var spec = mod.Rules.Forge.GenerateMasterwork("gift", 40, Draws.From(1).Next)!;
        var gift = mod.Rules.Get(mod.Rules.Forge.Encode(spec))!;
        Assert.Equal((spec.Parts[0]!.Maker, "Greater Gift"), ("roundtable", gift.Name));
        Assert.DoesNotContain(mod.Rules.Forge.CasterEffects(spec), effect => effect.Source == "main-maker");
    }

    /// <summary>An element rune that names no element gives armour no resistance (and a weapon no element), and the lists its piece is in are whole.</summary>
    [Fact]
    public void AnElementRuneWithoutAnElementGivesNone()
    {
        var cinder = Game<ForgeRune>(ForgeNames.RunesFolder, "cinder");
        using var mod = new Modded((ForgeNames.RunesFolder, "spark", cinder with { Name = "Rune of the Spark", Code = "spq", Effect = new() }));
        Assert.Empty(mod.Problems);
        const string bare = "armor-forged-full-plate-50-hmdws-hmraw-hmraw-s1", sword = "weapon-forged-longsword-50-abdam-hfoak-hfque-s1spq";
        Assert.Equal([new ShopEntry { Item = bare + "spq", Quantity = 1 }, new ShopEntry { Item = sword, Quantity = 1 }],
            new TradeRules(mod.Rules).SellableIn(ShopKind.Blacksmith, Hero(0, bare + "spq", sword)));
        ForgeArmorTotals Totals(string id) => mod.Rules.Forge.ArmorTotals(mod.Rules.Forge.Decode(id)!);
        Assert.Equal(Totals(bare).Resist, Totals(bare + "spq").Resist);
        Assert.Equal(25, Totals(bare + "cin").Resist["fire"] - Totals(bare).Resist.GetValueOrDefault("fire"));
        Assert.Null(((ForgeWeaponItem)mod.Rules.Get(sword)!.Forge!).ElementShare);
    }

    /// <summary>
    /// A masterwork that attacks as a weapon without naming two scalings, or as a staff, keeps its own attacks (its check tells the modder),
    /// and the lists it is in are whole.
    /// </summary>
    [Fact]
    public void AMasterworkThatCantAttackAsAWeaponKeepsItsOwnAttacks()
    {
        var plasma = Masterwork("plasma-blade");
        var attacks = plasma.AttacksAs!;
        ForgeWeaponItem Made(ForgeAttacksAs? with, out string id)
        {
            using var mod = new Modded((ForgeNames.MasterworksFolder, "gift", plasma with { Name = "Gift", AttacksAs = with }));
            id = mod.Rules.Forge.Encode(mod.Rules.Forge.GenerateMasterwork("gift", 40, Draws.From(1).Next)!);
            Assert.Equal([new ShopEntry { Item = id, Quantity = 1 }], new TradeRules(mod.Rules).SellableIn(ShopKind.Blacksmith, Hero(0, "consumable-tripwire", id)));
            return (ForgeWeaponItem)mod.Rules.Get(id)!.Forge!;
        }
        var own = Made(null, out var gift);
        foreach (var bad in new[] { attacks with { Scaling = [] }, attacks with { Scaling = ["mind"] }, attacks with { Scaling = ["mind", "luck", "mind"] }, attacks with { Type = "staff" } })
        {
            var item = Made(bad, out var id);
            Assert.Equal((gift, own.BasePower, own.Handed, own.Primary, own.Secondary, null), (id, item.BasePower, item.Handed, item.Primary, item.Secondary, item.AttacksAs));
        }
        Assert.Equal("longsword", Made(attacks, out _).AttacksAs);
    }

    /// <summary>An enemy whose weapon nobody can forge comes into its battle with what its file gives it, and the battle begins (GM5-186).</summary>
    [Fact]
    public void AnEnemyWhoseWeaponNobodyMakesKeepsItsPlaceholder()
    {
        var goblin = TestEnemies.All.Single(enemy => enemy.Name == "Goblin").Sheet;
        using var mod = new Modded((ForgeNames.MakersFolder, "sun-lodge", new ForgeMaker { Name = "Sun Lodge", Code = "zq", Roles = ["handle"], Order = 5000 }),
            (ForgeNames.WeaponsFolder, "club", Weapon("club") with { OnlyMaker = "sun-lodge" }));
        Assert.Same(goblin, mod.Rules.Armed(goblin, Draws.From(1).Next));
        Assert.Equal("club", ItemRulesTests.Rules.Get(ItemRulesTests.Rules.Armed(goblin, Draws.From(1).Next).Gear!.Equipment.PrimaryHand)!.ForgedSpec!.Type);
    }

    // ---- Runes (GM7 step A18) ----

    /// <summary>
    /// A rune whose mod is gone, and a piece that holds one: they lie in the pack as what the game doesn't know, no one buys, fits or takes
    /// them, and whatever else the hero has can be worked on as ever.
    /// </summary>
    [Fact]
    public void ARuneThatIsGoneIsLeftAlone()
    {
        const string bare = "weapon-forged-longsword-50-abdam-hfoak-hfque-s1", held = bare + "spq", spark = "rune-spark", heft = "rune-heft";
        var hero = Hero(100000, held, spark, bare, heft);
        hero = hero with { Gear = hero.GearOrEmpty with { Equipment = new() { PrimaryHand = held }, Favourites = [spark] } };
        using (var mod = new Modded((ForgeNames.RunesFolder, "spark", Game<ForgeRune>(ForgeNames.RunesFolder, "muscle") with { Name = "Rune of the Spark", Code = "spq" })))
        {
            var with = new RuneTrade(mod.Rules, MagicPlace.Tower);
            Assert.Equal([held, bare], with.Pieces(hero).Select(one => one.Id));
            Assert.Equal([spark, heft], with.Choices(hero, bare, []).Select(one => one.Id));
            Assert.Equal([spark, heft], with.Sellable(hero).Select(one => one.Item));
            Assert.Equal(held, with.Fit(hero, new(bare, null, 1), [spark]).Piece?.Id);
        }
        var trade = new RuneTrade(ItemRulesTests.Rules, MagicPlace.Tower);
        Assert.Equal([new RunePiece(bare, null, 1)], trade.Pieces(hero));
        Assert.Equal([new RuneChoice(heft, 1, 3000, "")], trade.Choices(hero, bare, []));
        Assert.Equal([], trade.Choices(hero, held, []));
        // Even one that lay in the circle's slot.
        Assert.Equal([new RuneChoice(heft, 1, 3000, "")], trade.Choices(hero, bare, [spark]));
        Assert.Equal([new ShopEntry { Item = heft, Quantity = 1 }], trade.Sellable(hero));
        Assert.Equal((3000, 0), (trade.FitPrice([spark, heft]), trade.RemovalPrice(held)));
        foreach (var (work, why) in new[]
        {
            (trade.Fit(hero, new(bare, null, 1), [spark]), "Those runes no longer fit."), (trade.Fit(hero, new(held, EquipmentSlot.PrimaryHand, 1), [heft]), "That piece is no longer there."),
            (trade.TakeOut(hero, new(held, EquipmentSlot.PrimaryHand, 1)), "That piece is no longer there."),
        })
        {
            Assert.Equal((why, false), (work.Message, work.Success));
            Assert.Same(hero, work.Hero);
        }
        Assert.Same(hero, trade.Sell(hero, [new() { Item = spark, Quantity = 1 }], TradeBonuses.None).Hero);
        Assert.Equal(PurchaseRefusal.NotThere, trade.Buy(spark, hero, TradeBonuses.None).Refusal);
        var fitted = trade.Fit(hero, new(bare, null, 1), [heft]);
        Assert.True(fitted.Success);
        Assert.Equal(hero.GearOrEmpty with { Items = [held, spark, bare + "hef"] }, fitted.Hero.GearOrEmpty);
    }

    /// <summary>A masterwork whose fixed rune is gone is there without it: it reads, has a price and its details, and takes the runes it kept away.</summary>
    [Fact]
    public void AFixedRuneThatIsGoneIsLeftOut()
    {
        var (spear, plate) = (Masterwork("tidepiercer"), Masterwork("avalanche"));
        using var gone = new Modded((ForgeNames.MasterworksFolder, "gift", spear with { Name = "Gift", FixedRunes = ["spark"] }), (ForgeNames.MasterworksFolder, "coat", plate with { Name = "Coat", FixedRunes = ["spark", "still"] }));
        using var without = new Modded((ForgeNames.MasterworksFolder, "gift", spear with { Name = "Gift", FixedRunes = [] }), (ForgeNames.MasterworksFolder, "coat", plate with { Name = "Coat", FixedRunes = ["still"] }));
        Assert.Equal(2, gone.Problems.Count);
        Assert.Empty(without.Problems);
        foreach (var (key, rune) in new[] { ("gift", "cinder"), ("coat", "muscle") })
        {
            var spec = gone.Rules.Forge.GenerateMasterwork(key, 60, Draws.From(4).Next)! with { Slots = 2, Runes = [] };
            var id = gone.Rules.Forge.Encode(spec);
            string Told(ItemRules rules) => $"{rules.Get(id)!.Name} {rules.Get(id)!.PriceSilver} {InventoryMarkup.Runes(rules.Get(id)!.ForgedSpec!, key == "coat", rules.Forge)}";
            Assert.Equal(Told(without.Rules), Told(gone.Rules));
            var hero = Hero(100000, id, "rune-" + rune);
            Assert.Equal([new RuneChoice("rune-" + rune, 1, 3000, "")], new RuneTrade(gone.Rules, MagicPlace.Tower).Choices(hero, id, []));
            Assert.True(new RuneTrade(gone.Rules, MagicPlace.Tower).Fit(hero, new(id, null, 1), ["rune-" + rune]).Success);
        }
    }

    /// <summary>
    /// Two mods' runes with one code: an id can only mean one of them, so only that one is sold and fitted; whoever has the other fits it
    /// nowhere, for nothing, is told so before, and can still sell it.
    /// </summary>
    [Fact]
    public void ARuneTheNewIdWouldNotNameIsNotFitted()
    {
        const string bare = "weapon-forged-longsword-50-abdam-hfoak-hfque-s1", spark = "rune-spark", spur = "rune-spur";
        var muscle = Game<ForgeRune>(ForgeNames.RunesFolder, "muscle");
        using var mods = new Modded((ForgeNames.RunesFolder, "spark", muscle with { Name = "Rune of the Spark", Code = "spq" }), (ForgeNames.RunesFolder, "spur", muscle with { Name = "Rune of the Spur", Code = "spq" }));
        Assert.Equal(2, mods.Problems.Count);
        var trade = new RuneTrade(mods.Rules, MagicPlace.Tower);
        var hero = Hero(100000, bare, spark, spur);
        Assert.Equal([new RuneChoice(spark, 1, 3000, "Unknown rune"), new(spur, 1, 3000, "")], trade.Choices(hero, bare, []));
        var refused = trade.Fit(hero, new(bare, null, 1), [spark]);
        Assert.Equal((false, "Those runes no longer fit."), (refused.Success, refused.Message));
        Assert.Same(hero, refused.Hero);
        var fitted = trade.Fit(hero, new(bare, null, 1), [spur]);
        Assert.Equal([bare + "spq", spark], fitted.Hero.GearOrEmpty.Items);
        Assert.Equal([bare, spark, spur], trade.TakeOut(fitted.Hero, fitted.Piece!).Hero.GearOrEmpty.Items);
        // Nobody buys what no piece can take.
        Assert.Equal([.. new RuneTrade(ItemRulesTests.Rules, MagicPlace.Tower).ForSale.Append(spur).Order()], trade.ForSale.Order());
        var buying = trade.Buy(spark, hero, TradeBonuses.None);
        Assert.Equal((PurchaseRefusal.NotThere, "Rune of the Spark is no longer on the shelf."), (buying.Refusal, buying.Message));
        Assert.Same(hero, buying.Hero);
        Assert.Equal(6000, trade.Sell(hero, [new() { Item = spark, Quantity = 1 }], TradeBonuses.None).Silver);
    }

    /// <summary>
    /// A rune whose code isn't three small letters: the checks refuse its mod, and in data nobody checked it isn't for sale and goes into
    /// no weapon, armour or masterwork. The piece would become an id no one can read.
    /// </summary>
    [Fact]
    public void ARuneThatNoIdCanHoldIsNotFitted()
    {
        const string spark = "rune-spark", heft = "rune-heft";
        string[] bare = ["weapon-forged-longsword-50-abdam-hfoak-hfque-s3", "armor-forged-full-plate-50-hmdws-hmraw-hmraw-s2", "weapon-masterwork-tidepiercer-85-dwmyt-bbaby-hfegw-s3"];
        var hero = Hero(100000, [.. bare, spark, heft]);
        foreach (var code in new[] { "", "sp", "sp1", "SPQ", "spé", "spark", "cinhef" })
        {
            using var mod = new Modded((ForgeNames.RunesFolder, "spark", Game<ForgeRune>(ForgeNames.RunesFolder, "muscle") with { Name = "Rune of the Spark", Code = code }));
            Assert.NotEmpty(mod.Problems);
            var trade = new RuneTrade(mod.Rules, MagicPlace.Tower);
            Assert.DoesNotContain(spark, trade.ForSale);
            Assert.Equal(PurchaseRefusal.NotThere, trade.Buy(spark, hero, TradeBonuses.None).Refusal);
            foreach (var piece in bare)
            {
                Assert.Equal(["Unknown rune", ""], trade.Choices(hero, piece, []).OrderBy(one => one.Id == heft).Select(one => one.Reason));
                foreach (var runes in new string[][] { [spark], [heft, spark] })
                {
                    var refused = trade.Fit(hero, new(piece, null, 1), runes);
                    Assert.Equal((false, "Those runes no longer fit."), (refused.Success, refused.Message));
                    Assert.Same(hero, refused.Hero);
                }
                Assert.True(trade.Fit(hero, new(piece, null, 1), [heft]).Success);
            }
        }
    }

    // ---- Makers found only as loot (GM6-39) ----

    /// <summary>
    /// What a maker marked <c>lootOnly</c> makes is found, and that alone: no shop has a part of theirs, no anvil offers one, and what
    /// they made the main part of says so. Every maker of the game's in turn.
    /// </summary>
    [Fact]
    public void AMakerFoundOnlyAsLootIsNeverSold()
    {
        foreach (var (id, maker) in ItemRulesTests.Rules.Forge.Tables.Makers.Where(one => one.Key != "outlaw"))
        {
            using var mod = new Modded((ForgeNames.MakersFolder, id, maker with { LootOnly = true }));
            Assert.Empty(mod.Problems);
            var forge = mod.Rules.Forge;
            bool Has(GameItem piece) => piece.ForgedSpec!.Parts.Any(part => part?.Maker == id);
            var sold = mod.FullShelves(Castle with { Vampiric = true }, 25);
            Assert.DoesNotContain(sold, Has);
            Assert.All(sold, piece => Assert.True(piece.ShopAvailable));

            // It is found: as weapons, armour, staffs and wands, each kind this maker makes a main part of.
            var draws = Draws.From(7);
            List<ForgeSpec> made =
            [
                .. Enumerable.Range(0, 1200).Select(_ => forge.Generate(new() { Level = 60, Source = "loot", AllowVampiric = true }, draws.Next)),
                .. Enumerable.Range(0, 600).Select(_ => forge.GenerateArmor(new() { Level = 60, Source = "loot", AllowVampiric = true }, draws.Next)),
            ];
            var found = made.ConvertAll(spec => mod.Rules.Get(forge.Encode(spec))!);
            var theirs = found.Where(piece => piece.ForgedSpec!.Parts[0]!.Maker == id).ToList();
            Assert.Equal((maker.Roles.Count > 0, maker.Armor is not null, maker.Caster?.Parts.Any(part => part is "jewel" or "gem") == true),
                (theirs.Any(piece => piece.Forge is ForgeWeaponItem { Forged.Caster: null }), theirs.Any(piece => piece.Forge is ForgeArmorItem),
                    theirs.Any(piece => piece.Forge is ForgeWeaponItem { Forged.Caster: not null })));
            Assert.All(theirs, piece => Assert.Equal((false, $"Looted only ({maker.Name})"), (piece.ShopAvailable, mod.Rules.ForgedAvailability(piece))));
            // Other makers' pieces have none of it, as they never had Outlaw's.
            Assert.All(found.Except(theirs), piece => Assert.False(Has(piece) && piece.ShopAvailable, piece.Id));

            // A masterwork is its main maker's all the same; its other parts are never theirs.
            var masterworks = forge.Tables.Masterworks.Select(one => (one.Value.MainMaker, Spec: forge.GenerateMasterwork(one.Key, 60, draws.Next)!)).ToList();
            Assert.All(masterworks, one => Assert.Equal((one.MainMaker, false), (one.Spec.Parts[0]!.Maker, one.Spec.Parts.Skip(1).Any(part => part?.Maker == id))));
            foreach (var spec in made.Take(200).Concat(made.TakeLast(200)).Concat(masterworks.Select(one => one.Spec)))
                Assert.DoesNotContain(new[] { 1, 2 }.SelectMany(index => forge.ReforgeOptions(spec, index)), option => option.Maker == id);
        }
    }

    /// <summary>
    /// A masterwork's own maker makes it though they are marked and the only one with a stone for it; its handle and its inscription are
    /// others', and it is offered, as its modder says.
    /// </summary>
    [Fact]
    public void AMarkedMakersOwnMasterworkIsMade()
    {
        var staff = Masterwork("staff-of-the-guild");
        var maker = staff.MainMaker!;
        var stones = ItemRulesTests.Rules.Forge.Tables.Stones.Where(stone => stone.Value.Element == "fire").ToList();
        using var mod = new Modded([(ForgeNames.MakersFolder, maker, Maker(maker) with { LootOnly = true }),
            .. stones.Select(stone => (ForgeNames.StonesFolder, stone.Key, (object)(stone.Value with { Makers = [maker] }))),
            (ForgeNames.MasterworksFolder, "gift", staff with { Name = "Gift", Element = "fire", ShopOffer = Offer() })]);
        Assert.Empty(mod.Problems);
        var gifts = mod.FullShelves(Town).Where(piece => piece.ForgedSpec!.Masterwork == "gift").ToList();
        Assert.Equal(30, gifts.Count);
        Assert.All(gifts, piece => Assert.Equal((maker, false), (piece.ForgedSpec!.Parts[0]!.Maker, piece.ForgedSpec!.Parts.Skip(1).Any(part => part!.Maker == maker))));
    }

    /// <summary>
    /// The mark is what counts, not the name: without it Outlaw's work is sold like any, and a masterwork with a part of his is read. His
    /// crude materials stay his alone, and his fine ones nobody gives him.
    /// </summary>
    [Fact]
    public void WithoutTheMarkOutlawsWorkIsSold()
    {
        using var mod = new Modded((ForgeNames.MakersFolder, "outlaw", Maker("outlaw") with { LootOnly = false }));
        Assert.Empty(mod.Problems);
        var forge = mod.Rules.Forge;
        var sold = mod.FullShelves(Castle).Where(piece => piece.ForgedSpec!.Parts[0]!.Maker == "outlaw").ToList();
        Assert.Contains(sold, piece => piece.Forge is ForgeWeaponItem);
        Assert.Contains(sold, piece => piece.Forge is ForgeArmorItem);
        // The club is his alone, and a type of one maker is never sold.
        Assert.DoesNotContain(sold, piece => piece.ForgedSpec!.Type == "club");
        Assert.All(sold, piece => Assert.Equal(ShopRules.FormatPrice(piece.PriceSilver), mod.Rules.ForgedAvailability(piece)));
        Assert.All(sold.Where(piece => piece.Forge is ForgeArmorItem).SelectMany(piece => piece.ForgedSpec!.Parts).OfType<ForgePart>(), part =>
            Assert.False(forge.Tables.Materials[part.Material].Armor is { } armour && (part.Maker == "outlaw" ? armour.NoOutlaw : armour.OnlyOutlaw), $"{part}"));

        var draws = Draws.From(3);
        var masterworks = Enumerable.Range(0, 40).SelectMany(_ => forge.Tables.Masterworks.Keys.Select(key => forge.GenerateMasterwork(key, 60, draws.Next)!)).ToList();
        foreach (var armour in new[] { false, true })
            Assert.Contains(masterworks, spec => forge.Tables.Armors.ContainsKey(spec.Type) == armour && spec.Parts.Skip(1).Any(part => part?.Maker == "outlaw"));
        Assert.All(masterworks, spec => Assert.NotNull(mod.Rules.Get(forge.Encode(spec))));
        // With the mark an id can't name him, as in the old game.
        var his = forge.Encode(masterworks.First(spec => spec.Parts.Skip(1).Any(part => part?.Maker == "outlaw")));
        Assert.Null(ItemRulesTests.Rules.Get(his));
    }

    /// <summary>A mod that marks a maker takes nothing from a hero: what has a part of that maker, a masterwork too, is read as before.</summary>
    [Fact]
    public void WhatAHeroHasOfAMakerMarkedLaterStays()
    {
        var game = ItemRulesTests.Rules;
        var draws = Draws.From(5);
        foreach (var id in new[] { "hellmade", "elven", "dwarven" })
        {
            using var mod = new Modded((ForgeNames.MakersFolder, id, Maker(id) with { LootOnly = true }));
            var had = Enumerable.Range(0, 30).SelectMany(_ => game.Forge.Tables.Masterworks.Keys.Select(key => game.Forge.GenerateMasterwork(key, 60, draws.Next)!))
                .Where(spec => spec.Parts.Any(part => part?.Maker == id)).Select(game.Forge.Encode).ToList();
            Assert.True(had.Count > 20, $"{had.Count} of {id}");
            Assert.All(had, piece => Assert.Equal(game.Get(piece)!.Name, mod.Rules.Get(piece)?.Name));
        }
    }

    // ---- The shelves ----

    /// <summary>
    /// An offer whose cost isn't a whole number of its item, 1 or more, isn't made: it gave the piece away in every stock. The check
    /// tells the modder (GM6-41).
    /// </summary>
    [Fact]
    public void NothingIsOfferedForNothing()
    {
        foreach (var quantity in new[] { 0, -3, 0.5, 1.5, 1, 3 })
        {
            using var mod = new Modded((ForgeNames.MasterworksFolder, "gift", Masterwork("bloody-mary") with { Name = "Gift", ShopOffer = Offer(quantity) }));
            var offered = quantity is 1 or 3;
            Assert.Equal(offered ? [] : [FormattableString.Invariant($"the cost is a whole number of the item, 1 or more, not {quantity} (at $.shopOffer.costQuantity)")], mod.Problems);
            Assert.Equal(offered ? ["gift"] : [], ShopOffers.In(mod.Rules, Town).Select(offer => offer.Id));
            Assert.Equal(offered, mod.Stock(Town, 2).Blacksmith[0].Item.StartsWith("weapon-masterwork-gift-", StringComparison.Ordinal));
            mod.FullShelves(Town, 3);
        }
    }

    /// <summary>
    /// A shelf a save kept, opened with other mods than it was made with (GM6 step A8): what a mod offers there stays as long as it does. A piece
    /// that no shop sells any more goes: it isn't had for coins, nor for nothing.
    /// </summary>
    [Fact]
    public void ASavedShelfHasOnlyWhatIsStillSoldThere()
    {
        var artifacts = ItemRulesTests.Rules.Catalogue.Artifacts;
        var (plain, levelled) = (artifacts.First(artifact => !artifact.Value.Levelled), artifacts.First(artifact => artifact.Value.Levelled));
        ItemArtifact Offered(ItemArtifact artifact) => artifact with { ShopOffer = new() { RegionId = Town.RegionId, SettlementId = Town.Id, CostItemId = "key-item-blood-crystal", CostQuantity = 2 } };
        // One of the game's own masterworks that are only found is for sale with the mod; a second is the mod's.
        var found = ItemRulesTests.Rules.Forge.Tables.Masterworks.First(one => one.Value is { ShopOffer: null, SoldAt: null or "" } && ItemRulesTests.Rules.Forge.Tables.Weapons.ContainsKey(one.Value.Type)).Key;
        (string, string, object)[] Entries(double cost) => [(ForgeNames.MasterworksFolder, found, Masterwork(found) with { ShopOffer = Offer(cost) }),
            (ForgeNames.MasterworksFolder, "gift", Masterwork("bloody-mary") with { Name = "Gift", ShopOffer = Offer() }),
            (ItemNames.ArtifactsFolder, plain.Key, Offered(plain.Value)), (ItemNames.ArtifactsFolder, levelled.Key, Offered(levelled.Value))];

        using var mod = new Modded(Entries(cost: 2));
        var stocks = new ShopStocks().With(Town.Id, mod.Stock(Town, 3));
        IReadOnlyList<string> Rack(ItemRules rules) => [.. stocks.Corrected(rules).Settlements[Town.Id].Blacksmith.Select(entry => entry.Item)];
        var made = stocks.Settlements[Town.Id].Blacksmith.Select(entry => entry.Item).ToList();
        string[] offers = [.. new[] { plain.Key, levelled.Key + "-lv40" }.Order(StringComparer.Ordinal), .. made.Where(id => id.StartsWith("weapon-masterwork-", StringComparison.Ordinal))];
        Assert.Equal(4, offers.Length);
        Assert.Equal(offers.Order(StringComparer.Ordinal), made.Take(4).Order(StringComparer.Ordinal));
        Assert.Same(stocks, stocks.Corrected(mod.Rules));

        // Without the mod its own piece is nothing, and the game's are no longer for sale.
        Assert.NotNull(ItemRulesTests.Rules.Get(offers.Single(id => id.StartsWith($"weapon-masterwork-{found}-", StringComparison.Ordinal))));
        Assert.Equal(made.Skip(4), Rack(ItemRulesTests.Rules));
        // A later version of the mod asks nothing for one: it stays off the shelf as in a new stock (GM6-41).
        using var free = new Modded(Entries(cost: 0));
        Assert.Equal(made.Where(id => !id.StartsWith($"weapon-masterwork-{found}-", StringComparison.Ordinal)), Rack(free.Rules));
        // So does a piece whose maker's work is only found now (GM6-39).
        var maker = ItemRulesTests.Rules.Get(made[^1])!.ForgedSpec!.Parts[0]!.Maker;
        using var looted = new Modded((ForgeNames.MakersFolder, maker, Maker(maker) with { LootOnly = true }));
        Assert.Contains(made[^1], Rack(ItemRulesTests.Rules));
        Assert.DoesNotContain(made[^1], Rack(looted.Rules));
    }

    /// <summary>
    /// Pieces whose ids no rule can read stay off the shelf, which others fill: a new type of staff (the ids know only the staff and the
    /// wand), a weapon type or masterwork named as no id can hold it, a code two makers have.
    /// </summary>
    [Fact]
    public void APieceNoRuleCanReadStaysOffTheShelf()
    {
        using (var mod = new Modded((ForgeNames.WeaponsFolder, "sceptre", Weapon("staff") with { Name = "Sceptre", Order = 5000 })))
        {
            Assert.Empty(mod.Problems);
            Assert.Contains("sceptre", mod.Rules.Forge.CasterIds);
            Assert.DoesNotContain(mod.FullShelves(Castle), piece => piece.ForgedSpec!.Type == "sceptre");
        }
        using (var mod = new Modded((ForgeNames.WeaponsFolder, "war-scythe", Weapon("longsword") with { Name = "War Scythe", Order = 5000 }),
            (ForgeNames.WeaponsFolder, "warscythe", Weapon("longsword") with { Name = "Warscythe", Order = 5001 }),
            (ForgeNames.MasterworksFolder, "blade-2", Masterwork("bloody-mary") with { ShopOffer = Offer() })))
        {
            var pieces = mod.FullShelves(Town);
            Assert.Contains(pieces, piece => piece.ForgedSpec!.Type == "warscythe");
            Assert.DoesNotContain(pieces, piece => piece.ForgedSpec!.Type == "war-scythe" || piece.ForgedSpec.Masterwork is not null);
        }
        // Bloody Mary's main maker is Boreal Bolt; another mod's maker, later in the order, has their code.
        using (var mods = new Modded((ForgeNames.MakersFolder, "sun-lodge", Maker("boreal-bolt") with { Name = "Sun Lodge", Order = 5000 }),
            (ForgeNames.MasterworksFolder, "gift", Masterwork("bloody-mary") with { Name = "Gift", ShopOffer = Offer() })))
        {
            Assert.Single(ShopOffers.In(mods.Rules, Town));
            Assert.DoesNotContain(mods.FullShelves(Town), piece => piece.ForgedSpec!.Masterwork is not null);
        }
    }

    /// <summary>A piece the forge has no part for costs the shelf that try alone: here no shield can have a face, and no staff of death a stone.</summary>
    [Fact]
    public void APieceTheForgeCantMakeStaysOffTheShelf()
    {
        var hematite = Game<ForgeStone>(ForgeNames.StonesFolder, "hematite");
        using var mod = new Modded((ForgeNames.ArmorPartsFolder, "face", Game<ForgeArmorPart>(ForgeNames.ArmorPartsFolder, "face") with { Kinds = [] }),
            (ForgeNames.StonesFolder, "hematite", hematite with { Element = "blood" }),
            (ForgeNames.MasterworksFolder, "gift", Masterwork("staff-of-the-guild") with { Name = "Gift", ShopOffer = Offer() }));
        Assert.Empty(mod.Problems);
        Assert.Throws<ForgeRulesException>(() => mod.Rules.Forge.GenerateMasterwork("gift", 40, Draws.From(1).Next));
        Assert.Throws<ForgeRulesException>(() => mod.Rules.Forge.GenerateArmor(new() { Type = "buckler", Level = 40 }, Draws.From(1).Next));
        Assert.DoesNotContain(mod.FullShelves(Town), piece => piece.Type == "shield" || piece.ForgedSpec!.Masterwork is not null);
    }

    /// <summary>The same masterwork among what a sparkling enemy may leave: a battle ends as ever, without it (it stopped with an error as the last foe fell).</summary>
    [Fact]
    public void AFindTheForgeCantMakeIsntThere()
    {
        var hematite = Game<ForgeStone>(ForgeNames.StonesFolder, "hematite");
        using var mod = new Modded((ForgeNames.StonesFolder, "hematite", hematite with { Element = "blood" }),
            (ForgeNames.MasterworksFolder, "gift", Masterwork("staff-of-the-guild") with { Name = "Gift" }));
        Assert.Empty(mod.Problems);
        var rules = new BattleRules(mod.Rules, OldScenes.Rules.Sheets);
        ActorSheet Sheet(int level) => ActorRules.Settle(new() { Race = "human", Level = level, Hp = int.MaxValue, Mana = int.MaxValue, Purse = new() }, rules.Sheets);
        var (found, missing) = (0, 0);
        for (ulong seed = 0; seed < 400; seed++)
        {
            var foe = new Fighter("foe", "Foe", BattleSide.Enemies, Sheet(40)) { Traits = new() { Boss = true, Sparkling = true } };
            var battle = new Battle(rules, [new Fighter("hero", "Hero", BattleSide.Party, Sheet(40)), foe], Draws.From(seed).Next);
            battle.Start();
            foe.Sheet = foe.Sheet with { Hp = 0 };
            battle.EndTurn();
            Assert.Equal(BattleOutcome.Victory, battle.Outcome);
            Assert.All(battle.Spoils.Loot, loot => Assert.True(mod.Rules.Get(loot.Item) is { } item && item.ForgedSpec?.Masterwork is not ("gift" or "staff-of-the-guild"), loot.Item));
            found += battle.Spoils.Loot.Count;
            // 70 %, so more than half of them left something, but for the two nobody can make.
            missing += battle.Spoils.Loot.Count == 0 ? 1 : 0;
        }
        Assert.InRange(found, 200, 300);
        Assert.InRange(missing, 100, 160);
    }

    /// <summary>A weapon type may leave out its second part (its check asks for the first alone): its masterwork has none there either, and is offered like any.</summary>
    [Fact]
    public void AMasterworkHasNoPartWhereItsTypeHasNone()
    {
        IReadOnlyList<string?> shapes = ["long-blade", null, "short-handle"];
        using var mod = new Modded((ForgeNames.WeaponsFolder, "warscythe", Weapon("longsword") with { Name = "Warscythe", Shapes = shapes, Order = 5000 }),
            (ForgeNames.MasterworksFolder, "gift", Masterwork("bloody-mary") with { Name = "Gift", Type = "warscythe", Shapes = shapes, ShopOffer = Offer() }));
        Assert.Empty(mod.Problems);
        var pieces = mod.FullShelves(Town);
        Assert.Equal(30, pieces.Count(piece => piece.ForgedSpec!.Masterwork == "gift"));
        Assert.All(pieces.Where(piece => piece.ForgedSpec!.Type == "warscythe"), piece => Assert.Equal([false, true, false], piece.ForgedSpec!.Parts.Select(part => part is null)));
        Assert.Equal("Gift", mod.Rules.Get("masterwork-gift")!.Name);
    }

    /// <summary>
    /// A masterwork whose parts nobody makes, or whose type another mod made into something else, or whose metal is no weapon's any more: none is made
    /// or offered, and the id a drop table names it by is no item (it stopped with an error).
    /// </summary>
    [Fact]
    public void AMasterworkNobodyCanMakeIsNoItem()
    {
        var gift = Masterwork("bloody-mary") with { Name = "Gift", ShopOffer = Offer() };
        var mythilium = Game<ForgeMaterial>(ForgeNames.MaterialsFolder, "mythilium");
        void NoItem(ulong stocks, params (string Folder, string Name, object Record)[] entries)
        {
            using var mods = new Modded(entries);
            Assert.Single(ShopOffers.In(mods.Rules, Town));
            Assert.DoesNotContain(mods.FullShelves(Town, stocks), piece => piece.ForgedSpec!.Masterwork is not null);
            Assert.Null(mods.Rules.Get("masterwork-gift"));
        }
        // Jewels are for staffs: no maker makes a weapon's part of that role, neither its main part nor another.
        NoItem(3, (ForgeNames.ShapesFolder, "sphere", new ForgeShape { Name = "Sphere", Role = "jewel" }),
            (ForgeNames.WeaponsFolder, "orb", Weapon("longsword") with { Name = "Orb", Shapes = ["sphere"], Order = 5000 }),
            (ForgeNames.MasterworksFolder, "gift", gift with { Type = "orb", MainMaker = null, Shapes = ["sphere", null, null] }));
        NoItem(30, (ForgeNames.ShapesFolder, "crossguard", Game<ForgeShape>(ForgeNames.ShapesFolder, "crossguard") with { Role = "jewel" }), (ForgeNames.MasterworksFolder, "gift", gift));
        NoItem(3, (ForgeNames.WeaponsFolder, "staff", Weapon("longsword") with { Name = "Staff" }),
            (ForgeNames.MasterworksFolder, "gift", Masterwork("staff-of-the-guild") with { ShopOffer = Offer() }));
        NoItem(3, (ForgeNames.MaterialsFolder, "mythilium", mythilium with { Weapon = null }), (ForgeNames.MasterworksFolder, "gift", gift));
    }
}
