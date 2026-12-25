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
/// The pot is a picture that lives (GM6 step C3, <see cref="IFixtureViews"/>), for the eye alone: what it shows stands in words beside it
/// (GM6-87). Nothing waits for a brew to be over.
/// </para>
/// </summary>
sealed class CauldronPanel
{
    readonly ShopFrame _frame;
    readonly List<UiElement> _boxes;
    readonly UiElement _pot, _field, _brew, _clear, _pack;

    public CauldronPanel(ShopFrame frame)
    {
        _frame = frame;
        Element = Markup.Element(Html);
        UiElement Find(string attribute) => Element.Descendants().First(e => e.HasAttribute(attribute));
        _boxes = [.. Element.Descendants().Where(e => e.HasAttribute("data-cauldron-slot"))];
        (_pot, _field, _brew, _clear, _pack) = (Element.Descendants().First(e => e.HasClass("cauldron-pot")), Find("data-cauldron-field"), Find("data-cauldron-brew"), Find("data-cauldron-clear"), Find("data-cauldron-pack"));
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

    static string Html { get; } =
        "<section class=\"cauldron-panel\" id=\"apothecary-cauldron\" aria-label=\"The cauldron\" hidden>" +
        $"<div class=\"cauldron-boxes\">{string.Concat(Enumerable.Range(0, AlchemyRecipe.Boxes).Select(index => $"<button type=\"button\" data-cauldron-slot=\"{index}\"></button>"))}</div>" +
        "<div class=\"cauldron-body\"><surface class=\"cauldron-pot\" aria-hidden=\"true\"></surface><div data-cauldron-field></div></div>" +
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
        _frame.Fixtures.ShowPot(_pot, new PotContents(cauldron.Filled, makes?.Id));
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

    /// <summary>What lay in the boxes was brewed: the pot is stirred, and <paramref name="made"/> comes up out of it (GM6-48).</summary>
    public void Brew(Cauldron cauldron, GameItem made) => _frame.Fixtures.Brew(_pot, new PotContents(cauldron.Filled, made.Id));

    /// <summary>The window closed: the pot's picture is let go.</summary>
    public void Close() => _frame.Fixtures.Hide(_pot);
}
