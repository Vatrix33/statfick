using System.Text.Json;
using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;

namespace Statventure.Tools.BattleStudy;

/// <summary>One who fights in a study: its sheet, and whether it casts (<see cref="Spell"/>).</summary>
sealed record Combatant(string? Name, ActorSheet Sheet, FighterTraits Traits, bool Casts);

/// <summary>A party and the enemies it meets (<c>cases.cjs</c>), of one of the sets of <see cref="Study"/>; <see cref="Index"/> is its place in the list, which its draws come from.</summary>
sealed record StudyCase(int Index, string Set, string Party, int Level, IReadOnlyList<Combatant> Heroes, IReadOnlyList<Combatant> Foes)
{
    public static IReadOnlyList<StudyCase> Read(string json)
    {
        using var document = JsonDocument.Parse(json);
        return [.. document.RootElement.EnumerateArray().Select((one, index) => new StudyCase(index, one.GetProperty("set"u8).GetString()!, one.GetProperty("party"u8).GetString()!, one.GetProperty("level"u8).GetInt32(),
            Side(one.GetProperty("heroes"u8)), Side(one.GetProperty("foes"u8))))];
    }

    static IReadOnlyList<Combatant> Side(JsonElement side) => [.. side.EnumerateArray().Select(Of)];

    static Combatant Of(JsonElement form)
    {
        static string? Text(JsonElement parent, ReadOnlySpan<byte> name) => parent.TryGetProperty(name, out var value) ? value.GetString() : null;
        double Number(ReadOnlySpan<byte> name) => form.TryGetProperty(name, out var value) ? value.GetDouble() : 0;
        var (attributes, worn) = (form.GetProperty("attributes"u8), form.GetProperty("equipment"u8));
        var equipment = new ActorEquipment
        {
            PrimaryHand = Text(worn, "primaryHand"u8), OffHand = Text(worn, "offHand"u8), Armor = Text(worn, "armor"u8), Artifact1 = Text(worn, "artifact1"u8), Artifact2 = Text(worn, "artifact2"u8),
        };
        var carried = form.TryGetProperty("items"u8, out var items) ? items.EnumerateArray().Select(item => item.GetString()!) : [];
        var sheet = new ActorSheet
        {
            Race = Text(form, "race"u8), Level = form.GetProperty("level"u8).GetInt32(), Purse = new(), Attributes = AttributeSet.From(key => attributes.GetProperty(key).GetInt32()),
            Gear = new() { Equipment = equipment, Items = [.. carried, .. worn.EnumerateObject().Select(slot => slot.Value.GetString()!).Distinct()] },
        };
        return new(Text(form, "name"u8), sheet, new()
        {
            BaseArmor = form.TryGetProperty("baseArmor"u8, out var armor) ? armor.GetDouble() : null,
            NaturalWeapon = Text(form, "naturalWeapon"u8),
            AttackElement = Text(form, "attackElement"u8),
            Resistances = form.TryGetProperty("resistances"u8, out var own) ? own.EnumerateObject().ToDictionary(one => one.Name, one => one.Value.GetDouble()) : new Dictionary<string, double>(),
            MaxHpPercent = Number("maxHpPercent"u8), MaxManaPercent = Number("maxManaPercent"u8), TurnStartManaPercent = Number("turnStartManaPercent"u8),
        }, form.TryGetProperty("casts"u8, out var casts) && casts.GetBoolean());
    }
}
