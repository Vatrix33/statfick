using System.Text.Json;
using Statventure.Game.Data.Items;
using Statventure.Game.Screens.Inventory;
using Statventure.Game.Settings;
using Statventure.UI.Dom;
using static Statventure.Game.Tests.ShopReferenceTests;

namespace Statventure.Game.Tests;

/// <summary>
/// The pack with its potions against the old one (GM6 step B5; Docs/Game/Towns.md, "How it works"), as
/// <see cref="ShopReferenceTests"/> holds the shops' windows: every state captured in Chromium is brought about in the port's
/// window with the same hero and pack; every element lies where the old one lay and every text says the same, but for what
/// <see cref="LikeTheOld"/> names.
/// </summary>
public class PackReferenceTests
{
    static string Flask(string name) => "consumable-" + name;

    static readonly string Health = Flask("potion-of-health");

    /// <summary>The captures' pack (<c>drinks()</c> in <c>Reference/town-capture.js</c>).</summary>
    static readonly string[] Drinks = [Health, Health, Health, Flask("potion-of-lesser-mana"), Flask("panacea"), Flask("elixir-of-might"), Flask("viper-flask"), Flask("viper-flask"), Flask("spring-trap"), Flask("camping-supplies")];

    /// <summary>How a state comes about: the hero's HP and Mana, whose details are shown, what is pressed.</summary>
    sealed record Scene(string Details, int Hp = 60, int Mana = 90, string? Use = null);

    static readonly Dictionary<string, Scene> Scenes = new()
    {
        ["pack-use"] = new(Health),
        ["pack-use-full-dark"] = new(Flask("panacea"), Hp: 9999, Mana: 9999),
        ["pack-used"] = new(Health, Use: Health),
        ["pack-use-small"] = new(Flask("potion-of-lesser-mana")),
    };

    public static TheoryData<float, string> States
    {
        get
        {
            var data = new TheoryData<float, string>();
            foreach (var scale in Captures.Keys)
                foreach (var name in Scenes.Keys)
                    data.Add(scale, name);
            return data;
        }
    }

    [Fact]
    public void EveryCapturedStateOfThePackIsHere() => Assert.Equal(
        Captures[1].Value.GetProperty("states").EnumerateArray().Select(state => state.GetProperty("name").GetString()!).Where(name => name.StartsWith("pack-", StringComparison.Ordinal)), Scenes.Keys);

    [Theory]
    [MemberData(nameof(States))]
    public void ThePackIsTheOldOne(float scale, string name)
    {
        var (scene, state) = (Scenes[name], Captured(scale, name));
        var viewport = state.GetProperty("viewport");
        using var w = new ShopWindow(viewport[0].GetSingle(), viewport[1].GetSingle(), scale, name.EndsWith("-dark", StringComparison.Ordinal) ? GameTheme.Dark : GameTheme.Light,
            ShopWindow.Hero(Drinks, [Health]) with { Hp = scene.Hp, Mana = scene.Mana });
        new InventoryScreen().Attach(w.S.Parts);
        w.Document.AddStylesheet(Captures[scale].Value.GetProperty("freeze").GetString()!, "freeze");
        w.Document.AddStylesheet(Captures[scale].Value.GetProperty("flat").GetString()!, "flat");
        w.H.Ui.Commands.Run(InventoryScreen.OpenCommand);
        w.Q("#inventory-modal [data-item-filter=\"consumable\"]").Click();
        w.H.Frame();
        w.H.Ui.Commands.Run(InventoryScreen.DetailsCommand, scene.Details);
        if (scene.Use is { } use)
            w.Press($"[data-use-item=\"{use}\"]");
        var (old, says) = (new OldPage(state), new List<string>());
        LikeTheOld(w, old.Window);
        if (name == "pack-use-small")
            w.Document.AddStylesheet(OldNarrowRows, "old narrow rows");
        w.H.Frame();
        var problems = Compare(old, w.Q("#inventory-modal"), says);
        Assert.True(problems.Count == 0, $"{name}: {problems.Count} differences\n" + string.Join("\n", problems.Take(40)) + "\nsays: " + string.Join("\n", says));
        Assert.Empty(says);
    }

    /// <summary>In a narrow window the buttons stood beside the words also where these had no room (GM6-142).</summary>
    const string OldNarrowRows = """
        .inventory-entry { flex-wrap: nowrap; gap: 10px; }
        .inventory-entry > .item-select-button { min-width: 0; max-width: none; padding-bottom: 13px; }
        .inventory-entry .item-entry-meta { width: auto; min-width: auto; }
        .inventory-entry > .item-equip-actions { max-width: 150px; margin: 0 10px 0 0; }
        """;

    /// <summary>
    /// Puts what is the port's own back as it was, so that all around it can be compared: the line with "Refresh files" (GM3-P38), the
    /// rows without their pictures (Q6), the details without theirs, and "Consumable" said twice of a consumable, where it says what it is used as (GM6-65).
    /// </summary>
    static void LikeTheOld(ShopWindow w, UiElement old)
    {
        var content = w.Q("#inventory-modal .inventory-content");
        content.Parent!.InsertBefore(Markup.Element(Markup.Serialize(old.Descendants().Single(e => e.HasClass("item-source-line")))), content);
        foreach (var picture in content.Descendants().Where(e => e.HasClass("item-row-view")).ToList())
            picture.Remove();
        // The details of a consumable have a picture (GM6-85).
        Assert.Single(content.Descendants(), e => e.HasClass("goods-art")).Remove();
        var kinds = content.Descendants().Where(e => e.Matches(".item-entry-meta > span:last-child")).ToList();
        Assert.Equal(["· Potion", "· Potion", "· Potion", "· Potion", "· Poison", "· Trap", "· Supplies"], kinds.Select(kind => kind.TextContent).TakeLast(7));
        foreach (var kind in kinds)
            kind.TextContent = "· Consumable";
    }
}
