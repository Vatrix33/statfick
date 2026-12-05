using Statventure.Game.Data.Effects;

namespace Statventure.Game.Data.Items;

/// <summary>
/// A key item as the old loader made it from its file entry (<c>loadConsumables</c>, old-game/scripts/combat.js 6358–6364):
/// the name trimmed (its first letter as written, unlike an artifact's), never in a shop. The rarity is the record's select
/// in small letters (the old loader took any case and made it small).
/// </summary>
public static class KeyItemLoading
{
    public static ItemKeyItem Load(ItemKeyItem item) => item with { Name = JsValues.Trim(item.Name) };
}
