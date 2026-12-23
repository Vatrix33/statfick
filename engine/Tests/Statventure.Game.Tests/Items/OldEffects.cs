using System.Collections;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Statventure.Game.Data.Effects;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>
/// The old effects as the <c>effect</c> union's subtypes and back (GM3 step 8; GM3-P44): an old effect object (the forge's
/// and the items', keyed <c>kind</c>) is the subtype its kind names, each other member the field of its JSON name, made
/// through the serializer's JSON form at the subtype's current version (a member no field has, or a value the field can't
/// hold, is the serializer's or this class's refusal, so nothing is dropped unseen). <see cref="ToOld"/> writes a subtype
/// back the same way, a field at its default left out, and <see cref="Comparable"/> leaves out the same of an old object:
/// a record can't tell an old member written with its default value (<c>turns: 2</c>, <c>amount: 0</c>) from one left out,
/// and the old rules read the two alike (Docs/Game/Arms.md, "How it works", step 8).
/// </summary>
static class OldEffects
{
    /// <summary>The subtype of an old effect object; <paramref name="skip"/> names members that aren't the effect's (an artifact's <c>ramp</c>); <paramref name="key"/> its kind's (an applied effect's <c>type</c>).</summary>
    public static Effect FromOld(JsonElement raw, string where, IReadOnlyCollection<string>? skip = null, string key = "kind")
    {
        if (raw.ValueKind != JsonValueKind.Object || !raw.TryGetProperty(key, out var kind) || kind.ValueKind != JsonValueKind.String)
            throw new InvalidDataException($"{where}: an effect without a kind");
        if (!Effect.Types.TryGetValue(kind.GetString()!, out var type))
            throw new InvalidDataException($"{where}: an effect kind the port doesn't have: {kind.GetString()}");
        var shape = RecordShape.Of(type);
        var form = new JsonObject { ["$types"] = Types(shape) };
        foreach (var member in raw.EnumerateObject())
        {
            if (member.Name == key || skip?.Contains(member.Name) == true || member.Value.ValueKind == JsonValueKind.Null)
                continue;
            if (shape.Field(member.Name) is not { } field || field.JsonName != member.Name)
                throw new InvalidDataException($"{where}: {kind.GetString()} has no field {member.Name}");
            form[member.Name] = JsonNode.Parse(member.Value.GetRawText());
        }
        try
        {
            return (Effect)RecordSerializer.FromJson(type, Encoding.UTF8.GetBytes(form.ToJsonString()));
        }
        catch (RecordFormatException e)
        {
            throw new InvalidDataException($"{where}: {kind.GetString()} can't hold {raw.GetRawText()}: {e.Message}", e);
        }
    }

    /// <summary>Whether an old applied effect's <c>durationTurns</c> are the effect's own: a Frost Glyph's, how long the enemy it catches is slowed.</summary>
    public static bool IsLaidWithTurns(JsonElement raw) => raw.GetProperty("type").GetString() == "trap-frost-glyph";

    /// <summary>An effect as its old object: <c>kind</c>, then each field under its JSON name, those at their defaults left out.</summary>
    public static JsonObject ToOld(Effect effect)
    {
        var shape = RecordShape.Of(effect.GetType());
        var form = JsonNode.Parse(RecordSerializer.ToJson(effect.GetType(), effect))!.AsObject();
        form.Remove("$types");
        Strip(form, shape);
        var old = new JsonObject { ["kind"] = effect.Type };
        foreach (var (name, value) in form.ToList())
        {
            form.Remove(name);
            old[name] = value;
        }
        return old;
    }

    /// <summary>
    /// An old effect object as <see cref="ToOld"/> writes its subtype: its members of null (the loaders' <c>target: null</c>)
    /// and at their field's default left out, and those of <paramref name="skip"/>.
    /// </summary>
    public static JsonElement Comparable(JsonElement raw, IReadOnlyCollection<string>? skip = null)
    {
        var old = JsonNode.Parse(raw.GetRawText())!.AsObject();
        foreach (var name in (skip ?? []).Concat(old.Where(p => p.Value is null).Select(p => p.Key)).ToList())
            old.Remove(name);
        var type = Effect.Types[old["kind"]!.GetValue<string>()];
        Strip(old, RecordShape.Of(type));
        return JsonDocument.Parse(old.ToJsonString()).RootElement.Clone();
    }

    /// <summary>An old consumable with each of its effects, and what follows them, as <see cref="Comparable"/> does an artifact's: the effect's members at their field's default left out.</summary>
    public static JsonElement ComparableApplied(JsonElement consumable)
    {
        static void Each(JsonArray effects)
        {
            foreach (var effect in effects.OfType<JsonObject>())
            {
                Strip(effect, RecordShape.Of(Effect.Types[effect["type"]!.GetValue<string>()]));
                if (effect["aftermath"] is JsonArray aftermath)
                    Each(aftermath);
            }
        }
        var old = JsonNode.Parse(consumable.GetRawText())!.AsObject();
        Each(old["effects"]!.AsArray());
        return JsonDocument.Parse(old.ToJsonString()).RootElement.Clone();
    }

    /// <summary>The type table of a subtype's JSON form: it and every record type its fields hold, at their current versions.</summary>
    static JsonObject Types(RecordShape shape)
    {
        var table = new JsonObject();
        void Add(RecordShape record)
        {
            if (table.ContainsKey(record.Name))
                return;
            table[record.Name] = record.Version;
            foreach (var field in record.Fields)
                if (RecordOf(field.Value) is { } held)
                    Add(held);
        }
        Add(shape);
        return table;
    }

    static RecordShape? RecordOf(ValueShape value) => value.Record ?? (value.Element is { } element ? RecordOf(element) : null);

    /// <summary>Leaves out of a record's JSON form the members of null and those at their field's default, in its records too.</summary>
    static void Strip(JsonObject form, RecordShape shape)
    {
        foreach (var field in shape.Fields)
        {
            if (!form.TryGetPropertyValue(field.JsonName, out var value))
                continue;
            if (IsDefault(value, field.Default))
            {
                form.Remove(field.JsonName);
                continue;
            }
            if (RecordOf(field.Value) is { } held)
            {
                if (value is JsonObject one)
                    Strip(one, held);
                else if (value is JsonArray many)
                    foreach (var item in many.OfType<JsonObject>())
                        Strip(item, held);
            }
        }
    }

    static bool IsDefault(JsonNode? value, object? fallback) => value is null || fallback switch
    {
        null => false,
        double number => value is JsonValue v && v.GetValueKind() == JsonValueKind.Number && v.GetValue<double>() == number,
        int number => value is JsonValue v && v.GetValueKind() == JsonValueKind.Number && v.GetValue<double>() == number,
        bool flag => value is JsonValue v && v.GetValueKind() == (flag ? JsonValueKind.True : JsonValueKind.False),
        string text => value is JsonValue v && v.GetValueKind() == JsonValueKind.String && v.GetValue<string>() == text,
        ICollection { Count: 0 } => value is JsonArray { Count: 0 } or JsonObject { Count: 0 },
        _ => false,
    };
}
