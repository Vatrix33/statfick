using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Shops;
using Statventure.Game.Data.World;
using Statventure.Game.Screens.Shops;
using Statventure.Game.Sounds;

namespace Statventure.Game.Tests;

/// <summary>
/// What is heard in the shops' windows (GM6 step C7; Docs/Game/Towns.md, "How it works"): each thing done sounds once and as itself, a
/// refusal as a refusal, whatever only turns a page of the window as any button. That one sound of an action is heard, the one that
/// says most, is <see cref="GameSoundsTests"/>'.
/// </summary>
public class TownSoundsTests
{
    const string Trap = "consumable-spring-trap", Tripwire = "consumable-tripwire", Camp = "consumable-camping-supplies";
    const string Mint = "ingredient-meadowmint", Berry = "ingredient-redcap-berry", Reed = "ingredient-riverreed", Edelweiss = "ingredient-cloudbreak-edelweiss";
    const string Health = "consumable-potion-of-lesser-health", Mana = "consumable-potion-of-lesser-mana", Vigor = "consumable-draught-of-vigor", Tonic = "consumable-manaflow-tonic";
    const string Close = ".modal-close", Commit = "#reforge-button", Brew = "[data-cauldron-brew]", Clear = "[data-cauldron-clear]";

    static string Buy(string id) => $"[data-buy-item=\"{id}\"]";
    static string SellOne(string id) => $"[data-sell-item=\"{id}\"]";
    static string SellAll(string id) => $"[data-sell-all-item=\"{id}\"]";
    static string Herb(string id) => $"[data-cauldron-add=\"{id}\"]";
    static string Box(int number) => $"[data-cauldron-slot=\"{number - 1}\"]";
    static string Use(string id) => $"[data-use-recipe=\"{id}\"]";

    /// <summary>What is heard while something is done, up to the end of its action.</summary>
    static string Heard(ShopWindow w, Action done)
    {
        w.H.Frame();
        w.H.Sounds.Clear();
        done();
        w.H.Frame();
        return string.Join(", ", w.H.Sounds);
    }

    static string Click(ShopWindow w, string selector) => Heard(w, () => w.Click(selector));

    [Fact]
    public void AShopIsEnteredAndLeftByItsDoor()
    {
        using var w = new ShopWindow();
        foreach (var shop in new[] { "blacksmith", "tailor", "general" })
        {
            Assert.Equal(SoundNames.ShopDoor, Heard(w, () => w.Open(shop)));
            w.H.Wait(0.6); // After the last shop's × this one's would be a double click's second press (GM5-189).
            Assert.Equal(SoundNames.ShopDoor, Click(w, "#shop-modal " + Close));
        }
        Assert.Equal(SoundNames.ShopDoor, Heard(w, () => w.OpenApothecary()));
        Assert.Equal(SoundNames.ShopDoor, Heard(w, () => w.H.Key("Escape", "Escape")));
        // One shop after the other: a door each time, once.
        Assert.Equal(SoundNames.ShopDoor, Heard(w, () => w.Open("tailor")));
        Assert.Equal(SoundNames.ShopDoor, Heard(w, () => w.Open("general")));
        w.Click("#shop-modal " + Close);
        // Another window closes as it did.
        w.S.Session.Change(save => save with { Hero = ShopWindow.Hero([Camp], [Camp]) });
        w.Open("general", "sell");
        w.Click(SellOne(Camp));
        Assert.Equal(SoundNames.Close, Heard(w, () => w.Answer(yes: false)));
        w.Click("#shop-modal " + Close);
        // Who may not trade stays outside, and hears nothing.
        w.Towns.Busy = () => true;
        Assert.Equal("", Heard(w, () => w.Screen.Open(ShopKind.Tailor)));
        Assert.Equal("", Heard(w, () => w.Apothecary.Open()));
    }

    [Fact]
    public void APurchaseIsHeardAsCoinsAndASaleAsAHandfulIntoThePurse()
    {
        using var w = new ShopWindow(hero: ShopWindow.Hero([Trap, Trap, Trap, Camp, Camp], [Camp], purse: (0, 10, 5))).InAWorld();
        w.Stock(ShopKind.General, (Trap, 2), (Tripwire, 1));
        w.Open("general");
        Assert.Equal(SoundNames.Coins, Click(w, Buy(Trap)));
        Assert.Equal(SoundNames.Coins, Heard(w, () => w.H.Key("Enter", "Enter")));
        Assert.Equal(SoundNames.Coins, Click(w, "[data-buy-carriage]"));
        Assert.Equal(SoundNames.Press, Click(w, "#shop-sell-mode"));
        Assert.Equal(SoundNames.ItemSold, Click(w, SellOne(Trap)));
        Assert.Equal(SoundNames.ItemSold, Click(w, SellAll(Trap)));
        // A favourite is asked for: the question opens, a no closes it, and a yes is the sale.
        Assert.Equal(SoundNames.Open, Click(w, SellOne(Camp)));
        Assert.Equal(SoundNames.Close, Heard(w, () => w.Answer(yes: false)));
        w.Click(SellOne(Camp));
        Assert.Equal(SoundNames.ItemSold, Heard(w, () => w.Answer()));

        w.Open("blacksmith", "sell");
        w.S.Session.Change(save => save with { Hero = ShopWindow.Hero([ShopWindow.Dagger, ShopWindow.Shield]) });
        Assert.Equal(SoundNames.ItemSold, Click(w, "#shop-sell-unfavorited"));
    }

    [Fact]
    public void WhereNothingIsBoughtOrSoldNoCoinsAreHeard()
    {
        using var w = new ShopWindow(hero: ShopWindow.Hero([Trap], [Trap], purse: (0, 0, 5))).InAWorld();
        w.Stock(ShopKind.General, (Tripwire, 1));
        w.Open("general");
        // The shelf changed, the purse too, and the window hasn't been told.
        w.Stock(ShopKind.General, (Trap, 1));
        Assert.Equal(SoundNames.Refused, Click(w, Buy(Tripwire)));
        w.InAWorld(new WorldCarriage());
        w.Q("[data-buy-carriage]").RemoveAttribute("disabled");
        Assert.Equal(SoundNames.Refused, Click(w, "[data-buy-carriage]"));
        // Asked for, and gone before the yes.
        w.Click("#shop-sell-mode");
        w.Click(SellOne(Trap));
        w.S.Session.Change(save => save with { Hero = ShopWindow.Hero() });
        Assert.Equal(SoundNames.Refused, Heard(w, () => w.Answer()));
        // New goods come by themselves.
        Assert.Equal("", Heard(w, () => w.Towns.Minutes = 1440));
        Assert.Equal("New goods have arrived.", w.Said);
    }

    [Fact]
    public void ThePieceIsHeardOnTheAnvilAndTheHammerWhenItIsPaid()
    {
        using var w = new ShopWindow(hero: ShopWindow.Hero([ShopWindow.Bow, ShopWindow.Robe]));
        w.Towns.Companions = new ShopWindow.Party(ShopWindow.Torvald);
        w.Open("blacksmith", "reforge");
        Assert.Equal(SoundNames.Press, Click(w, "[data-reforge-slot]"));
        Assert.Equal(SoundNames.PieceLaid, Click(w, $"[data-reforge-piece=\"player|{ShopWindow.Bow}|spare\"]"));
        Assert.Equal(SoundNames.Press, Click(w, ShopWindow.Part(1)));
        Assert.Equal(SoundNames.Press, Heard(w, () => w.Option("Damascus Steel", "Dwarven").Descendants().First(e => e.Tag == "button").Click()));
        Assert.Equal(SoundNames.ItemForged, Click(w, Commit));
        Assert.StartsWith("is-success: ", w.Said, StringComparison.Ordinal);
        Assert.Equal(SoundNames.Press, Click(w, "[data-reforge-clear]"));
        // Its owner left, and nobody told the window: neither is heard.
        var axe = ShopWindow.Torvald.Gear.Equipment.PrimaryHand!;
        w.Lay(axe, "companion-torvald", "PrimaryHand");
        w.Choose(1, "Iron", "Roundtable");
        w.Towns.Companions = null;
        Assert.Equal(SoundNames.Refused, Heard(w, () => w.Press(Commit)));
        w.Towns.Companions = new ShopWindow.Party(ShopWindow.Torvald);
        w.Press("[data-reforge-slot]");
        w.Towns.Companions = null;
        Assert.Equal(SoundNames.Press, Heard(w, () => w.Press($"[data-reforge-piece=\"companion-torvald|{axe}|PrimaryHand\"]")));
        // The Tailor's as the Blacksmith's.
        w.Open("tailor", "reforge");
        w.Press("[data-reforge-slot]");
        Assert.Equal(SoundNames.PieceLaid, Click(w, $"[data-reforge-piece=\"player|{ShopWindow.Robe}|spare\"]"));
    }

    [Fact]
    public void AtTheApothecarysEachTradeIsHeardAsItself()
    {
        using var w = new ShopWindow(hero: ShopWindow.Hero([Health, Health, Mint, Mint], [Health], purse: (0, 0, 9)));
        w.Stock(new ApothecaryStock { Potions = [new() { Item = Vigor, Quantity = 1 }], Recipes = [Tonic, Vigor] });
        w.OpenApothecary();
        Assert.Equal(SoundNames.Coins, Click(w, Buy(Mana)));
        Assert.Equal(SoundNames.Press, Click(w, "#apothecary-recipes-mode"));
        Assert.Equal(SoundNames.RecipeLearnt, Click(w, $"[data-learn-recipe=\"{Tonic}\"]"));
        w.Click("#apothecary-sell-mode");
        Assert.Equal(SoundNames.ItemSold, Click(w, SellOne(Mint)));
        Assert.Equal(SoundNames.Open, Click(w, SellAll(Health)));
        Assert.Equal(SoundNames.ItemSold, Heard(w, () => w.Answer()));
        // What is gone under the click, and what is gone before the yes.
        w.Click("#apothecary-potions-mode");
        w.Stock(new ApothecaryStock { Recipes = [Vigor] });
        Assert.Equal(SoundNames.Refused, Click(w, Buy(Vigor)));
        w.Click("#apothecary-recipes-mode");
        w.Stock(new ApothecaryStock());
        Assert.Equal(SoundNames.Refused, Click(w, $"[data-learn-recipe=\"{Vigor}\"]"));
        w.S.Session.Change(save => save with { Hero = ShopWindow.Hero([Health], [Health]) });
        w.Click("#apothecary-sell-mode");
        w.Click(SellOne(Health));
        w.S.Session.Change(save => save with { Hero = ShopWindow.Hero() });
        Assert.Equal(SoundNames.Refused, Heard(w, () => w.Answer()));
    }

    [Fact]
    public void AtTheCauldronWhatIsLaidInIsHeardAndTheBrew()
    {
        using var w = new ShopWindow(hero: ShopWindow.Hero([Mint, Mint, Berry, Berry, Reed, Reed, Edelweiss]));
        w.OpenApothecary("brewing");
        Assert.Equal(SoundNames.IngredientAdded, Click(w, Herb(Mint)));
        Assert.Equal(SoundNames.IngredientAdded, Click(w, Herb(Edelweiss)));
        // Taken out, one or all: the button alone.
        Assert.Equal(SoundNames.Press, Click(w, Box(2)));
        Assert.Equal(SoundNames.Press, Click(w, Clear));
        Assert.Equal(SoundNames.Refused, Click(w, Box(1)));
        Assert.Equal(SoundNames.Refused, Click(w, Brew));
        Assert.Equal(SoundNames.Refused, Click(w, Use(Mana)));
        // A recipe's three fall in at once, the third of three that make something as the others.
        Assert.Equal(SoundNames.IngredientAdded, Click(w, Use(Health)));
        Assert.Equal(SoundNames.Refused, Click(w, Herb(Mint)));
        Assert.Equal(SoundNames.PotionBrewed, Click(w, Brew));
        w.Click(Herb(Berry));
        w.Click(Herb(Reed));
        Assert.Equal(SoundNames.IngredientAdded, Click(w, Herb(Mint)));
        Assert.StartsWith("is-success: Meadowmint placed. These make ", w.Said, StringComparison.Ordinal);
        Assert.Equal(SoundNames.PotionBrewed, Heard(w, () =>
        {
            w.Q(Brew).Focus();
            w.H.Key("Enter", "Enter");
        }));
        // The pot comes to rest by itself.
        Assert.Equal("", Heard(w, () => w.H.Wait(1.5)));
    }
}
