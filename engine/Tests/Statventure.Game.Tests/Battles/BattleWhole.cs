using System.Collections;
using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Magic;

namespace Statventure.Game.Tests;

/// <summary>
/// Everything a battle, a fighter or an event holds, by reflection (GM5 step A11): written out to compare two of them field by field,
/// and filled with a value of its own in every field. So a field somebody adds later is in both without a word here.
/// </summary>
static class BattleWhole
{
    /// <summary>What a battle holds that a save doesn't: each with why it can go.</summary>
    public static readonly IReadOnlyDictionary<string, string> Passing = new Dictionary<string, string>
    {
        ["Battle.Rules"] = "the game's data, handed in as it is opened",
        ["Battle._random"] = "the draws are fresh after every opening (GM1-5)",
        ["Battle._events"] = "what the last action did: told already",
        ["Battle._starting"] = "holds only while a turn starts",
        ["Battle._foretelling"] = "only a copy foretells",
        ["Battle._copied"] = "one that is opened again is no copy: it pays",
        ["Battle._ways"] = "only a copy tries an action's ways",
        ["Battle._seen"] = "the numbers of a copy that is looked at",
        ["Battle._firstStrike"] = "holds only within an action",
        ["Battle._acting"] = "holds only within an action",
        ["Battle._letGo"] = "holds only within an action",
        ["Battle._forNext"] = "holds only within an action",
        ["Battle._struckWith"] = "holds only within an action",
        ["Battle._sharing"] = "holds only within an action",
        ["Battle._reflecting"] = "holds only within an action",
        ["Battle._pastBarriersOf"] = "holds only while a hit lands",
        ["Battle._reacting"] = "holds only within an action",
        ["Battle._playing"] = "holds only within an action",
        ["Battle._discharged"] = "holds only within an action",
        ["Battle._borne"] = "holds only within an action",
        ["Battle._arrived"] = "holds only within an action",
        ["Battle._heldCounts"] = "false only while somebody's maxima are fixed",
        ["Battle._casting"] = "holds only while a spell plays",
        ["Battle._landing"] = "holds only while a hit lands",
        ["Battle._with"] = "holds only while a barrier is given",
        ["Battle._air"] = "worked out of the weather's kind as it comes",
        ["Fighter._timed"] = "worked out of its effects when asked",
    };

    static readonly ConcurrentDictionary<Type, (string Name, FieldInfo Field)[]> Known = [];

    /// <summary>The instance fields of a type and what it derives from, by the names of their properties; not those that pass.</summary>
    static (string Name, FieldInfo Field)[] FieldsOf(Type type) => Known.GetOrAdd(type, one =>
    {
        var fields = new List<(string, FieldInfo)>();
        for (var at = one; at is not null && at != typeof(object); at = at.BaseType!)
            foreach (var field in at.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                // A property's own field, or a primary constructor's parameter.
                var name = field.Name.StartsWith('<') ? field.Name[1..field.Name.IndexOf('>')] : field.Name;
                if (!Passing.ContainsKey($"{at.Name}.{name}"))
                    fields.Add((name, field));
            }
        return [.. fields.OrderBy(field => field.Item1, StringComparer.Ordinal)];
    });

    /// <summary>The names of all fields that don't pass, for a look at what is covered.</summary>
    public static IEnumerable<string> NamesOf(Type type) => FieldsOf(type).Select(field => field.Name);

    /// <summary>The values of those fields.</summary>
    public static IEnumerable<object?> PartsOf(object value) => FieldsOf(value.GetType()).Select(field => field.Field.GetValue(value));

    /// <summary>Whether there is a field of a name as <see cref="Passing"/> gives them.</summary>
    public static bool Has(string name) => name.Split('.') is [var type, var field] && (type == nameof(Battle) ? typeof(Battle) : type == nameof(Fighter) ? typeof(Fighter) : null) is { } holder
        && holder.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Any(one => one.Name == field || one.Name.StartsWith($"<{field}>", StringComparison.Ordinal));

    // ---------- Written out ----------

    // What is the same object on both sides is written once.
    static readonly ConditionalWeakTable<object, string> Shared = [];

    /// <summary>All of it as text, a line for each field.</summary>
    public static string Of(object? value)
    {
        var text = new StringBuilder();
        Write(text, value, 0);
        return text.ToString();
    }

    static void Write(StringBuilder text, object? value, int depth)
    {
        switch (value)
        {
            case null:
                text.Append("none");
                return;
            case string or bool or Enum:
                text.Append(value);
                return;
            case ClassKit or BattleStatus:
                text.Append(Shared.GetValue(value, _ =>
                {
                    var own = new StringBuilder();
                    WriteFields(own, value, 0);
                    return own.ToString();
                }));
                return;
            case IFormattable number when value.GetType().IsPrimitive:
                text.Append(number.ToString(null, CultureInfo.InvariantCulture));
                return;
            case IDictionary map:
                foreach (var key in map.Keys.Cast<object>().OrderBy(key => key.ToString(), StringComparer.Ordinal))
                {
                    Line(text, depth).Append('[').Append(key).Append("] ");
                    Write(text, map[key], depth + 1);
                }
                return;
            case IEnumerable list:
                foreach (var item in list)
                {
                    Line(text, depth).Append("- ");
                    Write(text, item, depth + 1);
                }
                return;
            case Delegate:
                throw new InvalidOperationException($"a function where only values are: {value.GetType()}");
            default:
                WriteFields(text, value, depth);
                return;
        }
    }

    static void WriteFields(StringBuilder text, object value, int depth)
    {
        text.Append(value.GetType().Name);
        foreach (var (name, field) in FieldsOf(value.GetType()))
        {
            Line(text, depth).Append(name).Append(": ");
            Write(text, field.GetValue(value), depth + 1);
        }
    }

    static StringBuilder Line(StringBuilder text, int depth) => text.Append('\n').Append(' ', depth * 2);

    /// <summary>The first lines that differ, with what they are in; none: the two are the same.</summary>
    public static string? Difference(object? expected, object? actual) => Difference(Of(expected), Of(actual));

    public static string? Difference(string expected, string actual)
    {
        if (expected == actual)
            return null;
        var (one, other) = (expected.Split('\n'), actual.Split('\n'));
        var at = Enumerable.Range(0, Math.Max(one.Length, other.Length)).First(i => i >= one.Length || i >= other.Length || one[i] != other[i]);
        // The lines it hangs under.
        var above = new List<string>();
        for (var (i, depth) = (at - 1, Depth(at < one.Length ? one[at] : other[at])); i >= 0 && depth > 0; i--)
            if (Depth(one[i]) < depth)
            {
                above.Insert(0, one[i].Trim());
                depth = Depth(one[i]);
            }
        return $"{string.Join(" / ", above)}: expected \"{(at < one.Length ? one[at].Trim() : "the end")}\", found \"{(at < other.Length ? other[at].Trim() : "the end")}\"";

        static int Depth(string line) => line.Length - line.TrimStart().Length;
    }

    // ---------- Filled ----------

    /// <summary>A value of a type with something in each of its fields, none twice the same and none what a new one has.</summary>
    public static object Filled(Type type) => new Filler().Make(type);

    /// <summary>Makes such values, each of its numbers and texts another.</summary>
    public sealed class Filler
    {
        int _next;

        /// <summary>What is put where a value of a type belongs, instead of one made here.</summary>
        public Dictionary<Type, object> Given { get; } = [];

        public object Make(Type type)
        {
            type = Nullable.GetUnderlyingType(type) ?? type;
            if (Given.TryGetValue(type, out var given))
                return given;
            if (type == typeof(string))
                return $"text {++_next}";
            if (type == typeof(bool))
                return true;
            if (type == typeof(int))
                return 100 + ++_next;
            if (type == typeof(double))
                return 100.25 + ++_next;
            if (type.IsEnum)
                return Enum.GetValues(type).Cast<object>().Last();
            if (Items(type) is { } item)
            {
                var array = Array.CreateInstance(item, 2);
                array.SetValue(Make(item), 0);
                array.SetValue(Make(item), 1);
                return array;
            }
            if (type.IsGenericType && type.GetGenericArguments() is [var key, var held] && type.IsAssignableFrom(typeof(Dictionary<,>).MakeGenericType(key, held)))
            {
                var map = (IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(key, held))!;
                foreach (var one in key.IsEnum ? Enum.GetValues(key).Cast<object>() : [Make(key), Make(key)])
                    map.Add(one, Make(held));
                return map;
            }
            // What the battle's lasting effects are is another test's.
            if (type == typeof(BattleEffect))
                return Make(typeof(BattleEffect.Poison));
            if (type == typeof(Effect))
                return new IncomingAttackDamagePercent { Amount = 100.25 + ++_next, AttackKinds = ["melee"] };
            // So are the parts of the spells.
            if (type == typeof(SpellPart))
                return new SpellPart.Damage { To = $"text {++_next}", Percent = 100.25 + ++_next };
            if (type.IsAbstract)
                throw new InvalidOperationException($"the test doesn't know what to put where a {type} belongs");
            var made = RuntimeHelpers.GetUninitializedObject(type);
            Fill(made);
            return made;
        }

        static Type? Items(Type type) => type.IsArray ? type.GetElementType()
            : type.IsGenericType && type.GetGenericArguments() is [var item] && type.IsAssignableFrom(item.MakeArrayType()) ? item : null;

        /// <summary>Puts a value of its own into every field of <paramref name="value"/> that doesn't pass.</summary>
        public void Fill(object value)
        {
            foreach (var (_, field) in FieldsOf(value.GetType()))
                // One that can't be replaced: a list or a map the battle keeps.
                if (field.GetValue(value) is IList { IsFixedSize: false } list && field.FieldType.IsGenericType && field.FieldType.GetGenericTypeDefinition() == typeof(List<>))
                {
                    if (list.Count == 0)
                        list.Add(Make(field.FieldType.GetGenericArguments()[0]));
                }
                else
                    field.SetValue(value, Make(field.FieldType));
        }
    }
}
