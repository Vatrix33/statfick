using Statventure.Game.Data.Items;
using Statventure.Game.Data.Shops;
using Statventure.UI.Dom;
using static Statventure.Game.Screens.Inventory.InventoryMarkup;

namespace Statventure.Game.Screens.Shops;

/// <summary>
/// The cauldron in the Apothecary's window (GM6 step B4; Docs/Game/Towns.md, "How it works"; <c>cauldronMarkup</c>,
/// <c>old-game/scripts/apothecary.js</c> 187–213): the three boxes, the pot with what is in them, Brew and Clear, and the pack's
/// ingredients. It shows and passes on what is pressed; the rules are <see cref="AlchemyRules"/>'.
/// <para>
/// A button that is off looks so (<c>aria-disabled</c>) but can be pressed and then says why (fault A 21), and so it keeps the focus
/// when a press turns it off: a brew empties the boxes under Brew, an ingredient's last copy goes into a box (fault A 19). The
/// boxes, the pot and the two buttons stay the same elements while the window lives; only the ingredients are written again.
/// </para>
/// <para>
/// While the pot bubbles after a brew, what was brewed comes up over it (GM6-48; the old pot held the potion until it was fetched,
/// GM6-4): its picture, for the eye alone, since the message names it. (The cauldron's model, step C3, will do it another way.)
/// </para>
/// </summary>
sealed class CauldronPanel
{
    /// <summary>How long the pot bubbles after a brew (old-game/scripts/apothecary.js 262); nothing waits for it.</summary>
    const double BubblingMilliseconds = 1200;
    const string BubblingClass = "is-brewing";

    readonly ShopFrame _frame;
    readonly List<UiElement> _boxes;
    readonly UiElement _brewed, _field, _brew, _clear, _pack;
    int _bubbling;

    public CauldronPanel(ShopFrame frame)
    {
        _frame = frame;
        Element = Markup.Element(Html);
        UiElement Find(string attribute) => Element.Descendants().First(e => e.HasAttribute(attribute));
        _boxes = [.. Element.Descendants().Where(e => e.HasAttribute("data-cauldron-slot"))];
        (_brewed, _field, _brew, _clear, _pack) = (Find("data-cauldron-brewed"), Find("data-cauldron-field"), Find("data-cauldron-brew"), Find("data-cauldron-clear"), Find("data-cauldron-pack"));
        foreach (var (box, index) in _boxes.Select((box, index) => (box, index)))
            box.AddEventListener("click", _ => BoxPressed?.Invoke(index));
        _brew.AddEventListener("click", _ => BrewPressed?.Invoke());
        _clear.AddEventListener("click", _ => ClearPressed?.Invoke());
        _pack.AddEventListener("click", e =>
        {
            for (var element = e.Target; element is not null && element != _pack; element = element.Parent)
                if (element.GetAttribute(Ingredient) is { } id)
                    IngredientPressed?.Invoke(id);
        });
    }

    const string Ingredient = "data-cauldron-add";

    // The pot is the old drawing until the cauldron's model (step C3).
    static string Html { get; } =
        "<section class=\"cauldron-panel\" id=\"apothecary-cauldron\" aria-label=\"The cauldron\" hidden>" +
        $"<div class=\"cauldron-boxes\">{string.Concat(Enumerable.Range(0, AlchemyRecipe.Boxes).Select(index => $"<button type=\"button\" data-cauldron-slot=\"{index}\"></button>"))}</div>" +
        "<div class=\"cauldron-body\"><svg class=\"cauldron-pot\" viewBox=\"0 0 200 150\" aria-hidden=\"true\">" +
        "<path d=\"M30 46H170Q172 120 100 134Q28 120 30 46Z\" fill=\"#2c2a28\" stroke=\"#121010\" stroke-width=\"3\"/>" +
        "<ellipse cx=\"100\" cy=\"46\" rx=\"70\" ry=\"13\" fill=\"#3e3c3a\" stroke=\"#121010\" stroke-width=\"3\"/>" +
        "<ellipse class=\"cauldron-brew\" cx=\"100\" cy=\"47\" rx=\"60\" ry=\"9\"/>" +
        "<path d=\"M52 132L40 148M148 132L160 148\" stroke=\"#121010\" stroke-width=\"5\"/></svg>" +
        "<span data-cauldron-brewed aria-hidden=\"true\"></span><div data-cauldron-field></div></div>" +
        "<div class=\"cauldron-actions\"><button type=\"button\" class=\"cauldron-action cauldron-brew-button\" data-cauldron-brew>Brew</button><button type=\"button\" class=\"cauldron-action\" data-cauldron-clear>Clear</button></div>" +
        "<div class=\"cauldron-pack\" data-cauldron-pack></div></section>";

    /// <summary>The panel, beside the list of recipes.</summary>
    public UiElement Element { get; }

    /// <summary>A box was pressed (0 to 2), an ingredient of the pack (its id), Brew, Clear; those that are off too.</summary>
    public event Action<int>? BoxPressed;
    public event Action<string>? IngredientPressed;
    public event Action? BrewPressed;
    public event Action? ClearPressed;

    /// <summary>Shows what lies in the boxes, what it makes for this hero, and the rest of the pack's ingredients.</summary>
    public void Show(Cauldron cauldron, IReadOnlyCollection<string> learned, ShopState state)
    {
        var limitless = state.Pack.Context.Limitless;
        foreach (var (box, index) in _boxes.Select((box, index) => (box, index)))
        {
            var item = cauldron.Boxes[index] is { } id ? state.Items.GetOrUnavailable(id) : null;
            box.ClassName = item is null ? "cauldron-slot" : "cauldron-slot is-filled " + RarityClass(item, limitless);
            box.SetAttribute("aria-label", item is null ? $"Box {index + 1}: empty" : $"Remove {item.Name} from box {index + 1}");
            Write(box, item is null ? $"<small>Box {index + 1}</small>" : $"<span class=\"cauldron-slot-art\">{Picture(item)}</span><small>{E(item.Name)}</small>");
        }
        var missing = AlchemyRecipe.Boxes - cauldron.Filled.Count;
        var makes = state.Alchemy.Makes(cauldron, learned) is { } recipe ? ApothecaryMarkup.ProductOf(recipe, state) : null;
        _field.ClassName = "cauldron-result" + (makes is not null ? " is-recognized " + RarityClass(makes, limitless) : missing == 0 ? " is-unknown" : "");
        Write(_field, makes is not null ? $"<span class=\"cauldron-result-art\">{Picture(makes)}</span><strong>{E(makes.Name)}</strong><small>These make {E(makes.Name)}</small>"
            : missing == 0 ? "<strong>No known recipe</strong><small>These three make nothing you know</small>"
            : $"<small>{(missing == AlchemyRecipe.Boxes ? "Three ingredients" : $"Add {missing} more")}</small>");
        // What the full boxes make takes the room over the pot.
        if (missing == 0)
            LetBrewedGo();
        SetOff(_brew, missing > 0, "Fill all three boxes first.");
        SetOff(_clear, missing == AlchemyRecipe.Boxes, "The boxes are empty.");
        ShowPack(state.Alchemy.Loose(cauldron, state.Hero.GearOrEmpty), limitless, state);

        void Write(UiElement part, string html) => _frame.ShowPart(part, html, state.Items.GetOrUnavailable);
    }

    /// <summary>The pack's ingredients, with the copies that aren't in a box. The focus stays on the one it was on; is that gone, it goes to the tab.</summary>
    void ShowPack(IReadOnlyList<ShopEntry> loose, bool limitless, ShopState state)
    {
        var focused = _pack.Document?.FocusedElement is { } element && element.IsDescendantOf(_pack) ? element.GetAttribute(Ingredient) : null;
        _frame.ShowPart(_pack, "<h4>Your ingredients</h4>" + (loose.Count == 0 ? "<p class=\"shop-empty\">You carry no ingredients.</p>"
            : string.Concat(loose.Select(entry =>
            {
                var item = state.Items.GetOrUnavailable(entry.Item);
                return $"<button type=\"button\" class=\"cauldron-chip {RarityClass(item, limitless)}\" {Ingredient}=\"{E(item.Id)}\"{(entry.Quantity == 0 ? $" aria-disabled=\"true\" title=\"{E($"You have no more {item.Name}.")}\"" : "")}>" +
                    $"<span>{Picture(item)}</span>{E(item.Name)} ×{entry.Quantity}</button>";
            }))), state.Items.GetOrUnavailable);
        if (focused is null)
            return;
        // Only what is laid out can take the focus.
        _pack.Document!.UpdateLayout();
        (_pack.ElementChildren.FirstOrDefault(chip => chip.GetAttribute(Ingredient) == focused) ?? _frame.TabOf(_frame.Mode)).Focus();
    }

    static string Picture(GameItem item) => $"<surface class=\"cauldron-view\" data-item=\"{E(item.Id)}\"></surface>";

    static void SetOff(UiElement button, bool off, string why)
    {
        button.SetAttribute("aria-disabled", off ? "true" : "false");
        button.SetAttribute("title", off ? why : null);
    }

    /// <summary>The pot bubbles for a moment, and <paramref name="made"/> comes up over it: it was brewed.</summary>
    public void Bubble(GameItem made, bool limitless)
    {
        var document = Element.Document!;
        // A picture of its own each time, so that a second one comes up anew.
        _brewed.ClassName = "cauldron-brewed " + RarityClass(made, limitless);
        _frame.ShowPart(_brewed, Picture(made), _ => made);
        Element.AddClass(BubblingClass);
        document.ClearTimeout(_bubbling);
        _bubbling = document.SetTimeout(Rest, BubblingMilliseconds);
    }

    /// <summary>The pot stands still again, with nothing over it.</summary>
    public void Rest()
    {
        Element.RemoveClass(BubblingClass);
        LetBrewedGo();
    }

    void LetBrewedGo() => _frame.ShowPart(_brewed, "", _ => null);
}
