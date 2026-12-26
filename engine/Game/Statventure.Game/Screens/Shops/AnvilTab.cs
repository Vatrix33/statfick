using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Shops;
using Statventure.Game.Sounds;
using Statventure.Game.Ui;
using Statventure.UI.Dom;

namespace Statventure.Game.Screens.Shops;

/// <summary>
/// A shop's "Reforge" tab (GM6 step B3; Docs/Game/Towns.md, "How it works"; the old <c>reforge.js</c>): the anvil in the details'
/// place, the pieces it takes or the parts on offer in the list. A click on the free slot lists the pieces, a click on one
/// of the two parts that can change lists what may take its place, and "Reforge" pays and does it (<see cref="Data.Shops.Anvil"/>).
/// What lies on the anvil and which parts are chosen is kept here, only while the tab is shown (fault T 3), so any shop
/// with an anvil can have one: the Blacksmith and the Tailor (<see cref="ShopScreen"/>), later the Institute (GM7) and Hearth
/// Home (GM13).
/// <para>
/// Every part has a card that says all about it, under the pointer or the keyboard's focus. It lies over the window, whole
/// (GM6-34), and Escape closes it before the window.
/// </para>
/// <para>
/// The anvil is a picture that lives (GM6 step C3, <see cref="IFixtureViews"/>), for the eye alone: the hero's own weapon or shield lies
/// on it, armour stands beside it, as it is, and with its new part once it is reforged (GM6-88). Its surface is one for the tab's life, put into every stage that
/// is written, so that the hammer's blows go on over that; nothing waits for them (GM6-90).
/// </para>
/// </summary>
sealed class AnvilTab
{
    const string Slot = "[data-reforge-slot]", Commit = "#reforge-button", TakeOff = "[data-reforge-clear]";
    static string PartOf(int index) => $"[data-reforge-part=\"{index}\"]";

    readonly GameUi _ui;
    readonly ShopFrame _frame;
    readonly TownShops _towns;
    readonly Action<string, bool> _answer;
    readonly UiElement _card, _art = Markup.Element(AnvilMarkup.Picture);
    AnvilPiece? _piece;
    ReforgeParts _parts;
    int? _open;             // Whose list is open: 0 the pieces', 1 and 2 that part's.
    IReadOnlyList<ForgePartText?> _described = [null, null, null];
    int? _hovered, _carded; // The part under the pointer; the one whose card is asked for,
    bool _cardShut;         // and whether Escape closed it.

    /// <param name="answer">Says what came of a reforge, and whether it was done.</param>
    public AnvilTab(GameUi ui, ShopFrame frame, TownShops towns, Action<string, bool> answer)
    {
        (_ui, _frame, _towns, _answer) = (ui, frame, towns, answer);
        _card = Markup.Element($"<span class=\"reforge-part-card\" id=\"{frame.Detail.Id}-part-card\" role=\"tooltip\"></span>");
        frame.List.AddEventListener("click", Press);
        frame.Detail.AddEventListener("click", Press);
        frame.Detail.AddEventListener("mouseover", e => Hover(e.Target));
        frame.Detail.AddEventListener<UiMouseEvent>("mouseout", e => Hover(e.RelatedTarget));
        frame.Detail.AddEventListener("focusin", _ => ShowCard());
        frame.Detail.AddEventListener("focusout", _ => ShowCard());
        // What it stands at moves: the panel, the whole window (a narrow one scrolls), the program's window.
        frame.Detail.AddEventListener("scroll", _ => PlaceCard());
        frame.Hall.AddEventListener("scroll", _ => PlaceCard());
        ui.Document.AddEventListener("resize", _ => PlaceCard());
        frame.BeforeEscape += ShutCard;
        ui.Windows.Closed += closed =>
        {
            if (closed == frame.Layer)
                Empty();
        };
    }

    /// <summary>Whose anvil it is, which says what it takes.</summary>
    public ForgeAnvil Kind { get; set; }

    /// <summary>Takes off what lies on it, forgets what was chosen and lets its picture go: when the window opens or closes, and when a tab is chosen.</summary>
    public void Empty()
    {
        Clear();
        _frame.Fixtures.Hide(_art);
    }

    void Clear()
    {
        (_piece, _parts, _open) = (null, default, null);
        (_hovered, _described) = (null, [null, null, null]);
        // Whatever has the focus until the stage is written again.
        TakeCardAway();
        (_carded, _cardShut) = (null, false);
    }

    // ---------- What is pressed ----------

    void Press(UiEvent e)
    {
        for (var element = e.Target; element is not null && element != _frame.List && element != _frame.Detail; element = element.Parent)
        {
            if (element.HasAttribute("data-reforge-slot"))
                Show(0);
            else if (element.GetAttribute("data-reforge-part") is { } index)
                OpenPart(int.Parse(index));
            else if (element.GetAttribute("data-reforge-piece") is { } piece)
                Place(piece);
            else if (element.GetAttribute("data-reforge-choose") is { } part)
                Choose(part);
            else if (element.HasAttribute("data-reforge-clear"))
            {
                Clear();
                Render();
            }
            else if (element.Matches(Commit))
                Reforge();
            else
                continue;
            return;
        }
    }

    void Show(int? list, string? focus = null)
    {
        _open = list;
        Render(focus);
    }

    // The main part never changes; the same part again closes its list.
    void OpenPart(int index)
    {
        if (index > 0)
            Show(_open == index ? null : index);
    }

    void Place(string key)
    {
        if (Work() is not var (_, anvil, party) || anvil.Pieces(party).FirstOrDefault(one => AnvilMarkup.KeyOf(one) == key) is not { } piece)
            return;
        _piece = piece;
        _ui.Sound(SoundNames.PieceLaid);
        Show(null, PartOf(1));
    }

    void Choose(string key)
    {
        if (_piece is not { } piece || _open is not ({ } index and > 0) || Work() is not var (_, anvil, _))
            return;
        foreach (var option in anvil.Options(piece.Id, _parts, index))
            if (AnvilMarkup.KeyOf(index, option.Part) == key)
            {
                _parts = _parts.With(index, option.Part);
                Show(null, PartOf(index));
                return;
            }
    }

    void Reforge()
    {
        if (_piece is not { } piece || Work() is not var (_, anvil, party))
            return;
        var done = anvil.Reforge(party, piece, _parts);
        if (done.Success)
        {
            (_piece, _parts, _open) = (done.Piece, default, null);
            // Saved, the window is written again.
            _towns.Keep(done.Party);
            _frame.Fixtures.Strike(_art);
            _ui.Sound(SoundNames.ItemForged);
        }
        else
            Render();
        _answer(done.Message, done.Success);
    }

    // ---------- What is shown ----------

    /// <summary>What the anvil works with now; null when the hero can't trade.</summary>
    (ShopState State, Anvil Anvil, AnvilParty Party)? Work() =>
        _towns.Look() is { } state && _towns.Party() is { } party ? (state, new Anvil(state.Items, Kind), party) : null;

    /// <summary>
    /// Writes the stage and the list. The focus goes to <paramref name="focus"/>, else stays on the control it was on; where that is
    /// off or gone, it goes to the first part that can change, else to the free slot (fault T 7).
    /// </summary>
    public void Render(string? focus = null)
    {
        if (Work() is not var (state, anvil, party))
            return;
        // As it is now; whoever had it may be gone (a companion, GM11).
        if (_piece is { } lying && (_piece = anvil.Pieces(party).FirstOrDefault(one => AnvilMarkup.KeyOf(one) == AnvilMarkup.KeyOf(lying))) is null)
            Clear();
        var focused = _frame.Detail.Descendants().FirstOrDefault(e => e.IsFocused);
        focus ??= focused is null ? null : Array.Find([PartOf(0), PartOf(1), PartOf(2), Slot, Commit, TakeOff], focused.Matches);
        ShowList(state, anvil, party);
        _frame.ShowDetail(Stage(state, anvil, party));
        ShowPicture(state);
        if (focus is not null)
        {
            // Only what is laid out can take the focus.
            _frame.Layer.Document?.UpdateLayout();
            foreach (var selector in (string[])[focus, PartOf(1), Slot])
                if (_frame.Detail.Descendants().FirstOrDefault(e => e.Matches(selector)) is { IsFocusable: true } target)
                {
                    target.Focus();
                    break;
                }
        }
        ShowCard(again: true);
    }

    /// <summary>The picture in the place the stage has for it, with what lies there now.</summary>
    void ShowPicture(ShopState state)
    {
        var place = _frame.Detail.Descendants().First(e => e.HasClass(AnvilMarkup.PictureClass));
        place.Parent!.InsertBefore(_art, place);
        place.Remove();
        if (Kind == ForgeAnvil.Tailor)
            _frame.Fixtures.ShowTable(_art);
        else
            _frame.Fixtures.ShowAnvil(_art, _piece is { } piece ? state.Items.GetOrUnavailable(piece.Id) : null, state.Items.Forge.Tables, state.Look);
    }

    string On => AnvilMarkup.PlaceOf(Kind);

    (AnvilPiece?, int?) _listed;

    void ShowList(ShopState state, Anvil anvil, AnvilParty party)
    {
        // Another list begins at its top.
        if (_listed != (_piece, _open))
            _frame.List.ScrollTop = 0;
        _listed = (_piece, _open);
        var (html, items, chosen) = ("", new Dictionary<string, GameItem>(), (string?)null);
        if (_open == 0)
        {
            foreach (var piece in anvil.Pieces(party))
            {
                var item = items[AnvilMarkup.KeyOf(piece)] = state.Items.GetOrUnavailable(piece.Id);
                html += AnvilMarkup.PieceRow(piece, item, state.Pack.Context.Limitless);
            }
            if (items.Count == 0)
                html = ShopMarkup.Empty(AnvilMarkup.NothingFits);
        }
        else if (_open is { } index && _piece is { } piece)
        {
            var spec = With(SpecOf(state, piece), _parts);
            foreach (var option in anvil.Options(piece.Id, _parts, index))
            {
                html += AnvilMarkup.OptionRow(index, option, state.Items.Forge.DescribePart(With(spec, default(ReforgeParts).With(index, option.Part)), index)!);
                if (option.Chosen)
                    chosen = AnvilMarkup.KeyOf(index, option.Part);
            }
        }
        else
            html = ShopMarkup.Empty(_piece is null ? AnvilMarkup.ClickTheSlot(On) : AnvilMarkup.ClickAPart(On));
        // The row marked is the chosen part's, whatever was pointed at.
        _frame.Previewed = chosen;
        _frame.ShowList($"On the {On}", html, items.GetValueOrDefault);
    }

    string Stage(ShopState state, Anvil anvil, AnvilParty party)
    {
        if (_piece is not { } piece)
        {
            _described = [null, null, null];
            return AnvilMarkup.EmptyStage(_open == 0, On);
        }
        var (spec, offer) = (SpecOf(state, piece), anvil.Offer(party.Purse, piece.Id, _parts));
        var chosen = With(spec, _parts);
        _described = [.. chosen.Parts.Select((_, index) => state.Items.Forge.DescribePart(chosen, index))];
        var item = state.Items.GetOrUnavailable(piece.Id);
        var becomes = offer.Id is { } id ? state.Items.GetOrUnavailable(id) : null;
        return AnvilMarkup.Stage(item, piece.Place, On, _described, [.. chosen.Parts.Zip(spec.Parts, (now, own) => now != own)],
            becomes, becomes is null ? null : anvil.ChangedParts(item, becomes), offer, _open);
    }

    static ForgeSpec SpecOf(ShopState state, AnvilPiece piece) => state.Items.Get(piece.Id)!.ForgedSpec!;

    static ForgeSpec With(ForgeSpec spec, ReforgeParts parts) => spec with
    {
        Parts = [.. spec.Parts.Select((part, index) => index > 0 && part is not null && parts[index] is { } chosen ? part with { Maker = chosen.Maker, Material = chosen.Material } : part)],
    };

    // ---------- A part's card ----------

    void Hover(UiElement? over)
    {
        _hovered = IndexOf(over);
        ShowCard();
    }

    int? IndexOf(UiElement? element)
    {
        for (; element is not null; element = element.Parent)
            if (element.GetAttribute("data-reforge-part") is { } index)
                return int.Parse(index);
        return null;
    }

    UiElement? Part(int? index) => index is { } at ? _frame.Detail.Descendants().FirstOrDefault(e => e.Matches(PartOf(at))) : null;

    /// <summary>Shows the card of the part under the pointer, else of the one the keyboard is on, else none; one that Escape shut stays shut until another is asked for.</summary>
    /// <param name="again">The stage was written again: so is the card.</param>
    void ShowCard(bool again = false)
    {
        var asked = _hovered ?? (_frame.Layer.Document?.FocusedElement is { } focused && focused.Matches(":focus-visible") ? IndexOf(focused) : null);
        if (asked == _carded && (!again || _cardShut))
            return;
        TakeCardAway();
        (_carded, _cardShut) = (asked, false);
        if (Part(asked) is not { } part || _described[asked!.Value] is not { } described)
            return;
        Markup.SetInnerHtml(_card, AnvilMarkup.Card(described));
        part.SetAttribute("aria-describedby", _card.Id!);
        _frame.Layer.Append(_card);
        PlaceCard();
    }

    bool ShutCard()
    {
        if (_card.Parent is null || Part(_carded) is not { } part || !InSight(part))
            return false;
        TakeCardAway();
        _cardShut = true;
        return true;
    }

    void TakeCardAway()
    {
        _card.Remove();
        Part(_carded)?.RemoveAttribute("aria-describedby");
    }

    /// <summary>
    /// Under its part as the old card stood (as wide as the part within its border, at least 240 px, and 4 px off it), above it where
    /// there is no room below, and further left where the window ends: whole in the program's window. A part scrolled out of sight has none.
    /// </summary>
    void PlaceCard()
    {
        if (_card.Parent is null || Part(_carded) is not { } part || _card.Document is not { } document)
            return;
        const float gap = 4, least = 240, margin = 8;
        document.UpdateLayout();
        var border = part.Style!.BorderLeft / document.Zoom;
        var (at, origin) = (part.GetBoundingClientRect().Inflate(-border), _frame.Layer.GetBoundingClientRect());
        _card.SetStyle("visibility", InSight(part) ? null : "hidden");
        _card.SetStyle("width", Px(MathF.Max(at.Width, least)));
        document.UpdateLayout();
        var (window, card) = (document.ViewportSize / document.Zoom, _card.GetBoundingClientRect());
        var top = at.Bottom + gap + card.Height <= window.Y - margin ? at.Bottom + gap : MathF.Max(margin, at.Top - gap - card.Height);
        _card.SetStyle("left", Px(MathF.Min(at.Left, window.X - margin - card.Width) - origin.Left));
        _card.SetStyle("top", Px(top - origin.Top));
    }

    // Both its panel and a narrow window scroll.
    bool InSight(UiElement part) => part.GetBoundingClientRect().Intersect(_frame.Detail.GetBoundingClientRect()).Intersect(_frame.Hall.GetBoundingClientRect()).Height > 0;

    static string Px(float value) => FormattableString.Invariant($"{value}px");
}
