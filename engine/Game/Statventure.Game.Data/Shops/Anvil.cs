using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Forge;
using Statventure.Game.Data.Items;

namespace Statventure.Game.Data.Shops;

/// <summary>
/// An anvil at work (GM6 step A5; Docs/Game/Towns.md, "How it works", step A5): the pieces it can take, what it asks for a
/// change, and the change itself. The old one is <c>old-game/scripts/reforge.js</c>; which parts fit and what they cost is
/// <see cref="ForgeRules"/>'. It holds no state: the window keeps what lies on it (<see cref="AnvilPiece"/>,
/// <see cref="ReforgeParts"/>), so there is only the open shop's anvil (fault T 3).
/// </summary>
/// <param name="items">The item rules.</param>
/// <param name="kind">Whose anvil it is.</param>
/// <param name="discountPercent">What the place and the hero take off the price, together (Hearth Home's 15, GM13; a Smith's 20, GM8).</param>
/// <param name="rarityAbove"><see cref="ForgeRules.ReforgeOptions"/>'.</param>
public sealed class Anvil(ItemRules items, ForgeAnvil kind, double discountPercent = 0, int rarityAbove = 0)
{
    // Only these three slots hold forged pieces.
    static readonly EquipmentSlot[] Slots = [EquipmentSlot.PrimaryHand, EquipmentSlot.OffHand, EquipmentSlot.Armor];

    /// <summary>
    /// What this anvil can take (R4): the hero's pack in its order, then what each companion wears (not what lies in their packs).
    /// Every worn copy is an entry of its own, before the spare ones of the same piece, which share one (GM6-10); a two-handed
    /// weapon is one.
    /// </summary>
    public IReadOnlyList<AnvilPiece> Pieces(AnvilParty party)
    {
        var pieces = new List<AnvilPiece>();
        foreach (var id in party.Gear.Items.Distinct(StringComparer.Ordinal).Where(Takes))
        {
            var worn = Worn(party.Gear.Equipment).Where(one => one.Id == id).ToList();
            pieces.AddRange(worn.Select(one => new AnvilPiece(null, id, one.Slot, 1, "Your pack · " + (worn.Count > 1 ? Hand(one.Slot) : "equipped"))));
            if (party.Gear.Count(id) - worn.Count is > 0 and var spare)
                pieces.Add(new AnvilPiece(null, id, null, spare, "Your pack"));
        }
        foreach (var (owner, name, gear) in party.Companions)
        {
            var worn = Worn(gear.Equipment).Where(one => Takes(one.Id)).ToList();
            pieces.AddRange(worn.Select(one => new AnvilPiece(owner, one.Id, one.Slot, 1, $"{name} · " + (worn.Count(other => other.Id == one.Id) > 1 ? Hand(one.Slot) : "worn"))));
        }
        return pieces;
    }

    // Two alike are told apart by their hands (GM6-19).
    static string Hand(EquipmentSlot slot) => slot == EquipmentSlot.PrimaryHand ? "main hand" : "off hand";

    // An id that names no item (Q11) can't be reforged either.
    ForgeSpec? SpecOf(string id) => items.Get(id)?.ForgedSpec;

    bool Takes(string id) => items.Forge.ReforgeReason(SpecOf(id), kind).Length == 0;

    // A two-handed weapon lies in the primary hand's slot alone.
    IEnumerable<(EquipmentSlot Slot, string Id)> Worn(ActorEquipment equipment) =>
        from slot in Slots
        where !string.IsNullOrEmpty(equipment[slot]) && !(slot == EquipmentSlot.OffHand && items.IsTwoHandedEquipped(equipment))
        select (slot, equipment[slot]!);

    double Discounted(double cost) => JsNumbers.Round(cost * (1 - Math.Max(0, discountPercent) / 100));

    /// <summary>
    /// The parts that may take the place of part <paramref name="index"/> (1 or 2), each with what choosing it adds to the price
    /// beside what is chosen for the other part, and the whole price with it. A handle's holds a changed inscription's new price, so
    /// a plainer handle can come out below 0 (GM6-20: the window shows both then, <see cref="ShopRules.FormatChange"/>).
    /// </summary>
    public IReadOnlyList<AnvilOption> Options(string id, ReforgeParts parts, int index)
    {
        if (SpecOf(id) is not { } spec || !Takes(id))
            return [];
        var chosen = parts[index] ?? (spec.Parts[index] is { } old ? new ForgePartOption(old.Maker, old.Material) : null);
        var kept = items.Forge.ReforgeCost(spec, parts.With(index, null));
        return [.. from part in items.Forge.ReforgeOptions(spec, index, rarityAbove)
                   let whole = items.Forge.ReforgeCost(spec, parts.With(index, part))
                   select new AnvilOption(part, Discounted(whole - kept), Discounted(whole), part == chosen)];
    }

    /// <summary>What the anvil makes of a piece with these parts, for what price, and why the Reforge button is off ("" when it isn't).</summary>
    public AnvilOffer Offer(Purse purse, string id, ReforgeParts parts)
    {
        var made = items.Forge.Reforge(SpecOf(id), parts, kind, rarityAbove);
        var price = Discounted(made.Cost);
        var reason = made.Id is null ? made.Reason
            : !made.Changed ? "Choose a new part first."
            : ShopRules.WalletValue(purse) < price ? "You can't afford it."
            : "";
        return new AnvilOffer(made.Changed ? made.Id : null, price, reason);
    }

    /// <summary>
    /// Reforges <paramref name="piece"/> and pays for it, or changes nothing and says why. Exactly the chosen one changes: the slot
    /// it is worn in (both hands for a two-handed weapon) and one copy in its owner's pack. Copies of a piece are alike, so the
    /// first makes room, the new one in its place. A favourite's mark goes over to the new piece, and leaves the old when no
    /// copy is left (T 12).
    /// </summary>
    public AnvilResult Reforge(AnvilParty party, AnvilPiece piece, ReforgeParts parts)
    {
        var offer = Offer(party.Purse, piece.Id, parts);
        if (offer.Id is not { } id)
            return new AnvilResult(party, piece, offer.Reason, false);
        if (ShopRules.Spend(party.Purse, offer.Price) is not { } purse)
            return new AnvilResult(party, piece, "You can't afford the reforge.", false);
        if (Find(party, piece) is null)
            return new AnvilResult(party, null, "That piece is no longer there.", false);
        var made = items.GetOrUnavailable(id);
        var after = party with
        {
            Purse = purse,
            Gear = piece.Companion is null ? Replaced(party.Gear, piece, id) : party.Gear,
            Companions = [.. party.Companions.Select(one => one.Id == piece.Companion ? one with { Gear = Replaced(one.Gear, piece, id) } : one)],
            Counts = new ReforgeCounts(party.Counts.Items + 1, party.Counts.Bows + (made.Forge is ForgeWeaponItem { IsBow: true } ? 1 : 0)),
        };
        return new AnvilResult(after, Find(after, piece with { Id = id }), Told(items.GetOrUnavailable(piece.Id), made, offer.Price), true);
    }

    /// <summary>What a reforge is told as: the new name and the price or, where the name stays as it was, the changed parts (GM6-35).</summary>
    string Told(GameItem old, GameItem made, double price) => ChangedParts(old, made) is { } parts
        ? $"{made.Name} was reforged: {parts}."
        : $"{old.Name} was reforged into {made.Name} for {ShopRules.FormatPrice(price)}.";

    /// <summary>
    /// The changed parts of a piece that keeps its name (GM6-35, GM6-55): "Silver Handle, Iron Pommel", with the maker where only that
    /// is another; none where the name is another, which says it.
    /// </summary>
    public string? ChangedParts(GameItem old, GameItem made)
    {
        if (made.Name != old.Name)
            return null;
        var (before, now) = (old.ForgedSpec!, made.ForgedSpec!);
        var changed = from index in (int[])[1, 2]
                      where before.Parts[index] != now.Parts[index]
                      let part = items.Forge.DescribePart(now, index)
                      select $"{part.Material} {part.Shape}{(before.Parts[index]!.Material == now.Parts[index]!.Material ? $" by {part.Maker}" : "")}";
        return string.Join(", ", changed);
    }

    // The entry for this owner's copy in this slot, or for their spare ones, as it is now.
    AnvilPiece? Find(AnvilParty party, AnvilPiece piece) =>
        Pieces(party).FirstOrDefault(one => (one.Companion, one.Id, one.Slot) == (piece.Companion, piece.Id, piece.Slot));

    ActorGear Replaced(ActorGear gear, AnvilPiece piece, string id)
    {
        var pack = gear.Items.ToList();
        // A companion may wear what their pack doesn't list.
        if (pack.IndexOf(piece.Id) is >= 0 and var at)
            pack[at] = id;
        var equipment = gear.Equipment;
        if (piece.Slot is { } slot)
        {
            if (slot == EquipmentSlot.PrimaryHand && items.IsTwoHandedEquipped(equipment))
                equipment = equipment.With(EquipmentSlot.OffHand, id);
            equipment = equipment.With(slot, id);
        }
        var favourites = gear.Favourites;
        if (favourites.Contains(piece.Id))
            favourites = [.. favourites.Where(one => one != piece.Id || pack.Contains(piece.Id)).Append(id).Distinct(StringComparer.Ordinal)];
        return gear with { Items = pack, Equipment = equipment, Favourites = favourites };
    }
}

/// <summary>A companion as the anvil sees one: their id, name and gear (GM11 makes them).</summary>
public sealed record GearOwner(string Id, string Name, ActorGear Gear);

/// <summary>How often something was reforged for pay, companions' gear included, and how often a bow or crossbow (GM6-11; the save's from step A8 on).</summary>
public readonly record struct ReforgeCounts(int Items, int Bows);

/// <summary>Whom an anvil works for: the hero's purse and gear, the companions, and the counts so far.</summary>
public sealed record AnvilParty(Purse Purse, ActorGear Gear, IReadOnlyList<GearOwner> Companions, ReforgeCounts Counts = default);

/// <summary>
/// A piece an anvil can take: whose it is (a companion's id, none for the hero), where it is worn (none for the spare copies in
/// the hero's pack, a two-handed weapon in the primary hand), how many copies the entry stands for, and where it is, in the old words.
/// </summary>
public sealed record AnvilPiece(string? Companion, string Id, EquipmentSlot? Slot, int Count, string Place);

/// <summary>
/// A part an anvil offers, what it adds to the price in Silver (below 0 when it makes the reforge cheaper), the whole price with
/// it, and whether it is the one now chosen (or kept).
/// </summary>
public readonly record struct AnvilOption(ForgePartOption Part, double Price, double Total, bool Chosen);

/// <summary>What would become of a piece (none when nothing would change or can), the price in Silver, and why it can't be done now, or "".</summary>
public sealed record AnvilOffer(string? Id, double Price, string Reason);

/// <summary>
/// What the Reforge button did: everything as it is now, the piece still on the anvil (none when it was gone), what the status
/// line says, and whether it was done.
/// </summary>
public sealed record AnvilResult(AnvilParty Party, AnvilPiece? Piece, string Message, bool Success);
