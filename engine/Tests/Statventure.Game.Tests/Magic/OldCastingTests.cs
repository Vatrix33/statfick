using System.Text.Json;
using System.Text.Json.Nodes;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Magic;
using Statventure.Records;

namespace Statventure.Game.Tests;

/// <summary>
/// Casting (GM7 step A8) against the old battle in Node: scenes with the old game's spells (Reference/old-game/magic-casting.json;
/// Tools/OldGameOracle/modules/magic-casting.cjs), step by step with the draws the old game took: refusals, prices, misses, damage, healing, cures, what lasts,
/// the streak, Lament and the log's lines. The old spells are made into records of the port's here (<see cref="Converted"/>), whatever became of them since, so that
/// the rules are held and not the numbers. What needs a later step's rule stops a scene at that place, and what the port mends on purpose too: each scene that isn't
/// followed to its end is in <see cref="Known"/> by its name.
/// </summary>
public class OldCastingTests
{
    /// <summary>
    /// The scenes the port parts from, by why: the step that brings the rule, what is mended, or what no spell does any more. Each with the step of its own at which it
    /// parts, if it is begun; <c>*</c>: the two scenes of an old spell, by the hero and by an enemy, at the cast.
    /// </summary>
    static readonly (string Why, string Scenes)[] Known =
    [
        ("A12 instant-death-per-thousand", "silence-at-the-end-death-damage* sudden-heart-attack-death-damage* death-drawn/0 r-13-death-is-drawn-for-one-the-spell-has-killed/0 "
            + "death-an-undead-saves-itself/0"),
        ("A15: worn magic", "damage-one-element-taken-up impshield-a-dark-touch-is-enough damage-siren/0 gear-transformer/0 gear-golden-apex/0 lament-the-second-one-falls-first/0 "
            + "echo-bell-rings/0 impshield-drinks/0 impshield-from-an-area/0 impshield-full-of-mana/0 impshield-on-the-second-of-two/0 r-7-mana-nobody-paid/0 fork-to-another/0 "
            + "fork-after-an-area-spell-that-missed-one/0"),
        ("A16: the Mind casts", "r-21-undead-with-spells/1"),
        ("A20: classes", "refused-in-a-rage damage-the-element-it-resists-least cure-what-it-can-take-away fork-with-two-elements archived-used-and-kept archived-by-a-companion-and-an-enemy "
            + "mark-of-a-general"),
        ("A21 weather-control", "control-weather-wind-support* r-1-the-thunderstorm/0 weather-torrential-rain/0 weather-blizzard/0 weather-drought/0 weather-sunny-day/0 "
            + "weather-thunderstorm/0 weather-the-window-that-asks/1 weather-one-after-another/0 r-24-the-weather-is-over-and-still-noted/0 weather-newcomers-stand-outside/0"),
        ("B4: use outside a battle", "outside-every-spell r-4-a-heal-that-heals-nobody outside-without-the-mana outside-with-a-skill-that-waits-for-any-spell "
            + "outside-with-a-skill-that-waits-for-a-fire-spell outside-with-two-skills outside-with-a-skill-and-too-little-mana"),
        ("C2: the spell book's button", "refused-from-the-book-on-anothers-turn/1 r-5-nobody-is-asked/0"),
        ("GM9: an enemy's file", "r-8-an-instant-death-on-a-boss r-8-an-instant-death-at-a-phases-floor"),
        ("mended: a caster who falls does nothing more (GM5-7, R 30)", "r-30-the-caster-falls-and-is-healed/0"),
        ("mended: less healing received is less from a drain too (GM5-6)", "drain-weakened-undead-and-an-enemys/0"),
        ("mended: a hit that is for nobody doesn't strike its caster (R 17)", "r-17-damage-without-a-recipient/0"),
        ("mended: a shorter stun ends no longer one (GM5-8, R 16)", "r-16-a-short-stun-ends-a-long-one/0 r-16-a-knock-ends-a-longer-stun-too/1"),
        ("mended: no miss goes by the element (R 1)", "r-1-an-area-spell-forgets-its-element r-1-and-misses-of-one-element-never-count"),
        ("mended: what a row of casts adds is the hit's, and not rounded with the power (GM7-P8)", "cost-a-cascade/7"),
        ("mended: what is laid on another lasts whole turns of theirs, so the slowed are slow for longer (GM5-16)", "kind-curse-of-frailty-dark-damage-by-the-hero/9 "
            + "kind-curse-of-frailty-dark-damage-by-an-enemy/10 kind-worldseed-miracle-nature-support-by-the-hero/9 kind-event-horizon-dark-damage-by-the-hero/9 "
            + "kind-event-horizon-dark-damage-by-an-enemy/10 kind-electrocute-lightning-damage-by-the-hero/8 kind-electrocute-lightning-damage-by-an-enemy/9"),
        ("mended: whom a spell misses gets nothing of it, whoever else it is for (R 2)", "r-2-an-area-spell-that-misses-still-weakens/0"),
        ("never: an archived item (GM8 makes scrolls)", "echo-bell-has-nothing-to-save/2 impshield-not-an-archived-ones-mana/0 archived-used-up/0 archived-counts-in-the-streak/1 "
            + "archived-by-the-undead/0 archived-another-creatures/0"),
        ("never: defense-flat", "icebound-aegis-ice-support* consecrated-ward-holy-support* arcane-intercept-basic-support* mountain-shelter-earth-support* stone-bastion-earth-support* "
            + "whiteout-veil-ice-support*"),
        ("never: defense-percent of the power", "cyclone-guard-wind-support*"),
        ("never: incoming-ranged-armor-percent", "ice-shield-ice-support*"),
        ("never: incoming-spell-damage-from-target-percent", "contempt-holy-damage*"),
        ("never: no-such-effect", "r-18-one-wrong-effect/1"),
        ("never: remove-random-debuff for random-ally", "soothing-rain-water-support* cure-drawn/4"),
    ];

    /// <summary>The same by the scene.</summary>
    static readonly IReadOnlyDictionary<string, string> WhyParted = Known.SelectMany(one => one.Scenes.Split(' ').SelectMany(Both).Select(scene => (scene, one.Why))).ToDictionary(one => one.scene, one => one.Why);

    static string[] Both(string scene) => scene is [.. var spell, '*'] ? [$"kind-{spell}-by-the-hero/0", $"kind-{spell}-by-an-enemy/1"] : [scene];

    [Fact]
    public void SpellsAreCastAsInTheOldGame()
    {
        var wrong = new List<string>();
        var parted = new Dictionary<string, string>();
        var tally = new Tally();
        foreach (var (scene, output) in OldGameReference.Load("magic-casting").Cases)
        {
            var input = WithMissesOnTheStruck(scene);
            var before = wrong.Count;
            var name = input.GetProperty("name").GetString()!;
            tally.Step = -1;
            if (Follow(name, input, output, wrong, tally) is { } reason)
                parted.Add(tally.Step < 0 ? name : $"{name}/{tally.Step}", reason);
            else if (wrong.Count == before)
                tally.Whole++;
            if (wrong.Count > before + 3)
                wrong.RemoveRange(before + 3, wrong.Count - before - 3);
        }
        var told = $"{tally.Whole} scenes to their end, {tally.Steps} steps, {tally.Cast} spells cast, {tally.Refused} refused, {tally.Numbers} looks at the numbers, {tally.Longer} effects a turn longer (GM5-16)";
        Assert.True(wrong.Count == 0, $"{wrong.Count} differ; {told}\n" + string.Join("\n", wrong.Take(60)));
        static IEnumerable<string> Lines(IReadOnlyDictionary<string, string> scenes) => scenes.Select(one => $"{one.Value}: {one.Key}").Order(StringComparer.Ordinal);
        Assert.Equal(Lines(WhyParted), Lines(parted));
        // What was held to the old game: were the play to change, this says what it no longer tries.
        Assert.Equal("154 scenes to their end, 1074 steps, 446 spells cast, 33 refused, 85 looks at the numbers, 49 effects a turn longer (GM5-16)", told);
    }

    internal sealed class Tally
    {
        public int Whole, Steps, Cast, Refused, Numbers, Longer;

        /// <summary>The step a scene is at; -1: before its first.</summary>
        public int Step;
    }

    // ---------- The old spells ----------

    /// <summary>
    /// An old spell as a record of the port's with the old game's own rounding, and what of it no rule does yet, by the step that brings it; none: it is whole.
    /// </summary>
    static (Spell Spell, string? Waits) Converted(JsonElement old)
    {
        var id = old.GetProperty("id").GetString()!;
        string? waits = null;
        var parts = new List<SpellPart>();
        foreach (var effect in Listed(old, "effects"))
        {
            var (part, step) = PartOf(id, effect);
            if (part is not null)
                parts.AddRange([part, .. TakenBy(effect)]);
            waits ??= step ?? (part is null ? null : LaterSteps.Of(part) is { } later ? $"{later} {effect.GetProperty("type").GetString()}" : null);
        }
        double Of(string name) => old.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : 0;
        string At(string name) => old.TryGetProperty(name, out var share) && share.ValueKind == JsonValueKind.Object ? share.GetProperty("stat").GetString()! : "";
        double By(string name) => old.TryGetProperty(name, out var share) && share.ValueKind == JsonValueKind.Object ? share.GetProperty("multiplier").GetDouble() : 0;
        var damage = parts.OfType<SpellPart.Damage>().FirstOrDefault();
        return (new()
        {
            Name = old.GetProperty("name").GetString()!, Element = old.GetProperty("element").GetString()!, Tier = (int)Of("tier"),
            Kind = parts.Any(part => part is SpellPart.Summon) ? Spell.Summon : old.GetProperty("type").GetString() == "Damage" ? Spell.Damage : Spell.Support,
            Target = parts.Any(part => part.To == SpellPart.Target) ? Spell.Enemy : parts.Any(part => part.To == SpellPart.Ally) ? Spell.Ally : Spell.Nobody,
            ActionPoints = old.TryGetProperty("actionPoints", out var points) && points.ValueKind == JsonValueKind.Number ? points.GetInt32() : 3, Mana = (int)Of("manaCost"),
            RepeatManaPercent = Listed(old, "effects").Select(effect => Number(effect, "successiveCastManaPercent")).FirstOrDefault(more => more != 0) is not 0 and var more ? more : null,
            Power = new() { Base = Of("basePower"), Primary = At("primary"), PrimaryRatio = By("primary"), Secondary = At("secondary"), SecondaryRatio = By("secondary") },
            Parts = parts, InCatalogue = false,
            Casters = old.TryGetProperty("requiredCasterEnemyId", out var one) && one.ValueKind == JsonValueKind.String ? [one.GetString()!]
                : Listed(old, "requiredCasterEnemyIds").Select(caster => caster.GetString()!).ToList() is { Count: > 0 } several ? several : null,
        }, waits);
    }

    // What the caster takes by a hit: a share of the damage as HP, and Mana from whoever is struck.
    static IEnumerable<SpellPart> TakenBy(JsonElement effect)
    {
        if (effect.GetProperty("type").GetString() != "damage")
            yield break;
        if (Number(effect, "lifeSteal") is not 0 and var share)
            yield return new SpellPart.Drain { Percent = Math.Round(share * 100, 6) };
        if (Number(effect, "manaSiphonPercent") is not 0 and var percent)
            yield return new SpellPart.ManaBurn { To = effect.GetProperty("recipient").GetString()!, Percent = percent, Steals = true };
    }

    // What an old effect is among the parts, and why it is none yet.
    static (SpellPart? Part, string? Waits) PartOf(string id, JsonElement effect)
    {
        var type = effect.GetProperty("type").GetString()!;
        var to = effect.TryGetProperty("recipient", out var recipient) ? recipient.GetString() : null;
        to = to switch { "friendly-target" => SpellPart.Ally, "target" or "all-enemies" or "all-allies" or "self" => to, _ => null };
        if (to is null)
            return (null, type switch { "weather-control" => "A21 weather-control", _ => $"never: {type} for {recipient}" });
        double amount = Number(effect, "amount"), turns = Number(effect, "durationTurns");
        var power = effect.TryGetProperty("amount", out var given) && given.ValueKind == JsonValueKind.String;
        switch (type)
        {
            case "damage":
                var more = new List<SpellMore>();
                if (Number(effect, "successiveCastDamagePercent") is not 0 and var again)
                    more.Add(new() { Per = SpellMore.CastsInARow, Percent = again });
                if (Number(effect, "raceDamagePercent") is not 0 and var against)
                    more.Add(new() { When = new() { Races = [.. Listed(effect, "raceIds").Select(race => race.GetString()!)] }, Percent = against });
                // An Armor that is pierced never met a spell (R 9).
                return (new SpellPart.Damage { To = to, Percent = power ? 100 : amount, More = more.Count > 0 ? more : null }, null);
            case "heal":
                return (new SpellPart.Heal { To = to, Percent = power ? 100 : null, Amount = power ? null : amount, MaxHpPercent = Number(effect, "maxPercent") is not 0 and var most ? most : null }, null);
            case "restore-mana":
                return (new SpellPart.Mana { To = to, Percent = power ? 100 : amount == 0 ? null : throw new InvalidOperationException($"{id}: {effect}"), MaxManaPercent = Number(effect, "maxPercent") is not 0 and var filled ? filled : null }, null);
            case "remove-random-debuff":
                return (new SpellPart.Cure { To = to, Amount = 1 }, null);
            case "instant-death-per-thousand":
                return (null, "A12 instant-death-per-thousand");
            case "melee-retaliation":
                return (new SpellPart.Trigger { To = to, AttackKinds = ["melee"], At = SpellPart.Trigger.Struck, Turns = (int)turns, Then = [new SpellPart.Damage { To = SpellPart.Other, Percent = 100 }] }, null);
            case "next-melee-attack" or "unarmed-bonus-damage":
                // (What it pierces of the Armor is left out: Armor never met what the spell adds, and the blow didn't get it.)
                var then = new List<SpellPart>();
                if (Number(effect, "lifeSteal") is not 0 and var share)
                    then.Add(new SpellPart.Drain { Percent = Math.Round(share * 100, 6) });
                if (effect.TryGetProperty("statDebuff", out var worse) && worse.ValueKind == JsonValueKind.Object)
                    then.Add(new SpellPart.Lasting { To = SpellPart.Other, Effect = new StatPercent { Target = worse.GetProperty("target").GetString()!, Amount = Number(worse, "amount") }, Turns = (int)Number(worse, "durationTurns") });
                if (Number(effect, "stunChance") is not 0 and var chance)
                    then.Add(new SpellPart.Lasting { To = SpellPart.Other, Effect = new StunFor(), Turns = (int)Number(effect, "stunDurationTurns"), Chance = chance });
                return (type == "next-melee-attack" ? new SpellPart.Charge { To = to, Attacks = 1, WeaponType = "melee", Then = then }
                    : new SpellPart.Charge { To = to, Turns = (int)turns, WeaponType = "unarmed", Then = then }, null);
            case "weapon-charge-all-enemies":
                return (new SpellPart.WeaponAttack { To = to, WeaponPercent = amount }, null);
            case "seal-wound" or "storm-surge":
                return (null, $"GM13 {type}");
            // Armor for the spell's power is a barrier in the new spells; the last is one no game has.
            case "defense-flat" or "incoming-ranged-armor-percent" or "incoming-spell-damage-from-target-percent" or "no-such-effect":
                return (null, $"never: {type}");
            case "incoming-ranged-hit-percent":
                return (new SpellPart.Lasting { To = to, Effect = new IncomingWeaponHitPercent { Amount = amount, WeaponType = "ranged" }, Turns = (int)turns }, null);
            case "summon-friendly":
                if (turns != 0)
                    return (null, "never: a summon for some turns");
                // What its creatures have more is theirs as long as they stand.
                var (vigour, might) = (Number(effect, "summonMaxHpPercent"), Number(effect, "summonAttackDamagePercent"));
                return (new SpellPart.Summon
                {
                    Creature = effect.GetProperty("enemyId").GetString()!, Count = Math.Max(1, (int)Number(effect, "count")), MostActive = (int)Number(effect, "maxActive"), FromFallen = effect.TryGetProperty("requiresDefeatedEnemy", out _),
                    While =
                    [
                        .. vigour == 0 ? [] : new SpellPart[] { new SpellPart.Lasting { To = SpellPart.Summoned, Effect = new MaxHpPercent { Amount = vigour } } },
                        .. might == 0 ? [] : new SpellPart[] { new SpellPart.Lasting { To = SpellPart.Summoned, Effect = new OutgoingAttackDamagePercent { Amount = might, AttackKinds = ["melee", "ranged"] } } },
                    ],
                }, null);
            // For so many hits or spells: a guard of the attacks' kind (step A11).
            case "incoming-spell-damage-percent" or "incoming-weapon-damage-percent" when Number(effect, "remainingHits") is > 0 and var hits:
                return (new SpellPart.Lasting { To = to, Effect = new IncomingAttackDamagePercent { Amount = amount, AttackKinds = type == "incoming-spell-damage-percent" ? ["spell"] : ["melee", "ranged"], Hits = (int)hits }, Turns = (int)turns }, null);
            case "stun":
                return (new SpellPart.Lasting { To = to, Effect = new StunFor(), Turns = (int)turns }, null);
        }
        if (power)
            return (null, $"never: {type} of the power");
        // One element of its own; several are weather's and one old spell's.
        var lasting = OldEffects.FromOld(effect, id, ["recipient", "durationTurns", "elements", .. type == "flee-disabled" ? new[] { "amount" } : []], "type");
        if (Listed(effect, "elements").ToList() is { Count: > 0 } elements)
            lasting = lasting is SpellPowerPercent strengthens && elements.Count == 1 ? strengthens with { Element = elements[0].GetString()! } : throw new InvalidOperationException($"{id}: {effect}");
        return (new SpellPart.Lasting { To = to, Effect = lasting, Turns = (int)turns }, null);
    }

    // (Rootbark's season is OldItemsTests'.)
    const string SpellMisses = "spell-miss-chance", Season = "wearer-season";

    // A chance to miss that a caster bears is a weather's, which the port gives those it could strike (R 1): the other side has it here. One for an element stays.
    static JsonElement WithMissesOnTheStruck(JsonElement scene)
    {
        if (!scene.GetRawText().Contains($"\"{SpellMisses}\""))
            return scene;
        var input = JsonNode.Parse(scene.GetRawText())!;
        foreach (var (side, other) in new[] { ("party", "enemies"), ("enemies", "party") })
            foreach (var form in input[side]!.AsArray())
                foreach (var misses in (form!["effects"]?.AsArray() ?? []).Where(effect => (string?)effect!["type"] == SpellMisses && effect["element"] is null && effect["excludedElements"] is null).ToList())
                {
                    form["effects"]!.AsArray().Remove(misses);
                    misses!["type"] = "incoming-spell-miss-chance";
                    misses["key"] = SpellMisses;
                    foreach (var struck in input[other]!.AsArray())
                    {
                        if (struck!["effects"] is null)
                            struck["effects"] = new JsonArray();
                        struck["effects"]!.AsArray().Add(misses.DeepClone());
                    }
                }
        return JsonDocument.Parse(input.ToJsonString()).RootElement.Clone();
    }

    static double Number(JsonElement of, string name) => of.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : 0;
    static IEnumerable<JsonElement> Listed(JsonElement of, string name) => of.TryGetProperty(name, out var list) && list.ValueKind == JsonValueKind.Array ? list.EnumerateArray() : [];

    static readonly Lazy<IReadOnlyDictionary<string, (Spell Spell, string? Waits)>> LazyOld = new(() => OldSpells.All.ToDictionary(spell => spell.Key, spell => Converted(spell.Value)));

    // ---------- The scenes ----------

    // Plays a scene beside the old game's record; gives why the port parts from it, if it does.
    // The scenes of a test of its own name where they part (known), and may have classes.
    internal static string? Follow(string name, JsonElement input, JsonElement output, List<string> wrong, Tally tally, IReadOnlyDictionary<string, string>? known = null)
    {
        if (input.TryGetProperty("outside", out _))
            return "B4: use outside a battle";
        var spells = Listed(input, "spellbook").Aggregate(LazyOld.Value.ToDictionary(), (all, spell) => { all[spell.GetProperty("id").GetString()!] = Converted(spell); return all; });
        var draws = new Queue<double>();
        var ranDry = false;
        double Draw()
        {
            if (draws.Count > 0)
                return draws.Dequeue();
            ranDry = true;
            return 0.999;
        }

        void Expect(JsonElement state)
        {
            draws.Clear();
            ranDry = false;
            // Whose debuff a cure takes was drawn for one who was picked too.
            var asked = Listed(state, "asked").Select(one => one.GetString()).ToList();
            foreach (var (at, draw) in OldTurnsTests.Numbers(state.GetProperty("draws")).Index())
                if (at >= asked.Count || asked[at] != "whose debuff")
                    draws.Enqueue(draw);
        }

        var forms = Listed(input, "party").Select((form, i) => (Id: i == 0 ? "player" : $"ally-{i}", Form: form)).Concat(Listed(input, "enemies").Select((form, i) => (Id: $"enemy-{i + 1}", Form: form))).ToList();
        foreach (var (_, form) in forms)
        {
            if (form.TryGetProperty("creature", out _))
                return "GM9: an enemy's file";
            if (form.TryGetProperty("classes", out _) && known is null)
                return "A20: classes";
            foreach (var effect in Listed(form, "effects"))
                switch (effect.GetProperty("type").GetString())
                {
                    case SpellMisses:
                        return "mended: no miss goes by the element (R 1)";
                    case "next-spell-penalty":
                        return "A20: classes";
                }
            if (form.TryGetProperty("state", out var state) && state.TryGetProperty("nextSpellElement", out _))
                return "A15: worn magic";
        }
        var start = output.GetProperty("start");
        Expect(start);
        var old = new Dictionary<string, Dictionary<string, JsonElement>>();
        OldTurnsTests.Merge(old, start.GetProperty("fighters"));
        var (battle, happened) = OldScenes.Start(input, Draw, OldScenes.RulesWith(input, OldSummonsTests.Creatures, OldScenes.OldItems, new SpellCatalogue(spells.ToDictionary(one => one.Key, one => one.Value.Spell))));
        foreach (var (id, form) in forms)
        {
            var fighter = battle.Find(id)!;
            fighter.Sheet = fighter.Sheet with { Spells = [.. Listed(form, "spells").Select(spell => new KnownSpell { Id = spell.GetString()! })] };
            // (Seventh Cycle's.)
            if (form.TryGetProperty("state", out var state) && state.TryGetProperty("equipmentCharges", out var charges))
                fighter.Tally = fighter.Tally with { Charges = charges.EnumerateObject().ToDictionary(one => $"{one.Name}/damage-charge", one => one.Value.GetInt32()) };
        }
        var (actions, step) = (input.GetProperty("actions"), -1);
        var differ = new List<string>();
        var log = Log(start);
        if (!Same(start))
            return Told();
        foreach (var state in Listed(output, "steps"))
        {
            var action = actions[tally.Step = ++step];
            string? Text(string field) => action.TryGetProperty(field, out var value) ? value.GetString() : null;
            var what = Text("do")!;
            if (what == "values")
            {
                // (A ward against so many spells is a resistance to spells in the old game; here it lowers their damage beside those, GM5's way for a skill's.)
                var looked = battle.Find(Text("target")!)!;
                var bears = looked.Effects;
                looked.Effects = [.. bears.Select(timed => timed.Effect is BattleEffect.Held { Hits: not null, Effect: IncomingAttackDamagePercent { AttackKinds: ["spell"] } ward } ? timed with { Effect = new BattleEffect.SpellDamageTakenPercent(ward.Amount) } : timed)];
                FighterValuesTests.Compare($"{name} {step}", battle, looked, state.GetProperty("numbers"), differ);
                looked.Effects = bears;
                if (differ.Count > 0)
                    return Told();
                tally.Numbers++;
                continue;
            }
            if (what == "forecast")
            {
                if (Listed(state, "forecast").Select(one => one.GetString()!).ToList() is var turns && !turns.SequenceEqual(battle.Forecast(turns.Count)))
                    differ.Add($"forecast {string.Join(" ", turns)}, port {string.Join(" ", battle.Forecast(turns.Count))}");
                if (differ.Count > 0)
                    return Told();
                continue;
            }
            switch (what)
            {
                // What the window says is C3's.
                case "picker":
                    continue;
                case "ai":
                    return "A16: the Mind casts";
                case "sheet-cast":
                    return "C2: the spell book's button";
                case "item":
                    return "never: an archived item (GM8 makes scrolls)";
                case "skill":
                    return "A20: classes";
            }
            log = Log(state);
            var done = state.GetProperty("ok").GetBoolean();
            Expect(state);
            while (battle.Waiting is not null)
                battle.Answer(false);
            var actor = battle.Current!;
            var (target, second, spell) = (Text("target") is { } at ? battle.Find(at) : null, Text("extra") is { } other ? battle.Find(other) : null, Text("key"));
            if (what == "cast")
            {
                // (One who isn't in the battle can't be handed in.)
                if (Text("extra") is not null && second is null && !done)
                    continue;
                var why = battle.WhyNotCast(spell!, target, second);
                if ((done || why is null or Refusal.SpellUnfinished) && spells[spell!].Waits is { } waits)
                    return waits;
                if (done == why is not null)
                {
                    differ.Add($"{actor.Id}'s {spell} {(done ? "was cast" : "was refused")}, port {why}");
                    return Told();
                }
                if (!done)
                {
                    // The old game drew who draws the spell before it refused it (R 12).
                    var before = battle.Copy();
                    Assert.Throws<InvalidOperationException>(() => battle.Cast(spell!, target, second));
                    Assert.False(ranDry);
                    Assert.Equal((before.ActionPoints, actor.Sheet.Mana), (battle.ActionPoints, before.Find(actor.Id)!.Sheet.Mana));
                    tally.Refused++;
                    continue;
                }
            }
            try
            {
                happened = what switch
                {
                    "attack" => battle.Attack(target!), "guard" => battle.Guard(), "evade" => battle.Evade(),
                    "cast" => battle.Cast(spell!, target, second),
                    _ => Until(battle, Text("who")!, action.TryGetProperty("times", out var times) ? times.GetInt32() : 1),
                };
            }
            catch (InvalidOperationException error)
            {
                differ.Add($"{what} {spell}: {error.Message}");
                return Told();
            }
            tally.Steps++;
            if (what == "cast")
                tally.Cast++;
            OldTurnsTests.Merge(old, state.GetProperty("fighters"));
            if (!Same(state))
                return Told();
            if (state.TryGetProperty("result", out _))
                return null;
        }
        return null;

        static List<string> Log(JsonElement state) => [.. state.GetProperty("log").EnumerateArray().Select(line => line.GetString()!)];

        // What differs is wrong, unless it is known why.
        string? Told()
        {
            if ((known ?? WhyParted).TryGetValue($"{name}/{step}", out var why))
                return why;
            wrong.AddRange(differ.Select(one => $"{name} {step}: {one}   [{string.Join(" / ", log)}]"));
            return null;
        }

        bool Same(JsonElement state)
        {
            var over = state.TryGetProperty("result", out _);
            if (ranDry)
                differ.Add("the old game took fewer draws");
            if (draws.Count > 0)
                differ.Add($"{draws.Count} draws left");
            Differences(battle, old, over, differ, tally);
            if (over != battle.Outcome is not null)
                differ.Add($"over {over}, port {battle.Outcome}");
            if (!over && (state.GetProperty("current").GetString(), OldGameReference.Number(state.GetProperty("ap"))) is var turn && turn != (battle.Current?.Id, battle.ActionPoints))
                differ.Add($"turn {turn}, port {(battle.Current?.Id, battle.ActionPoints)}");
            return differ.Count == 0;
        }
    }

    // Turns end until it is somebody's, for the so many-th time.
    static List<BattleEvent> Until(Battle battle, string who, int times)
    {
        var happened = new List<BattleEvent>();
        for (var turn = 0; turn < 200 && times > 0 && battle.Outcome is null; turn++)
        {
            happened.AddRange(battle.EndTurn());
            if (battle.Current?.Id == who)
                times--;
        }
        return happened;
    }

    static void Differences(Battle battle, Dictionary<string, Dictionary<string, JsonElement>> old, bool over, List<string> differ, Tally tally)
    {
        foreach (var (id, fields) in old)
        {
            if (battle.Find(id) is not { } fighter)
            {
                differ.Add($"{id} isn't there");
                continue;
            }
            double Old(string field) => fields.TryGetValue(field, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : 0;
            void Same<T>(string what, T theirs, T ours)
            {
                if (!Equals(theirs, ours))
                    differ.Add($"{id}'s {what} {theirs}, port {ours}");
            }
            Same("HP and Mana", over ? OldScenes.After(fighter, Old("hp"), Old("mana")) : (Old("hp"), Old("mana")), (fighter.Sheet.Hp, fighter.Sheet.Mana));
            Same("turns", Old("turns"), (double)fighter.Turns);
            Same("damage taken", Old("damageTaken"), fighter.DamageSum);
            Same("hits without a critical one", Old("critMisses"), (double)fighter.Tally.HitsWithoutCrit);
            Same("last spell", fields.TryGetValue("lastSpellId", out var last) && last.ValueKind == JsonValueKind.String ? last.GetString()! : "", fighter.Tally.LastSpell ?? "");
            Same("casts in a row", Old("spellCastStreak"), (double)fighter.Tally.CastsInARow);
            if (over || !fighter.Alive)
                continue;
            Same("meter", Old("counter"), fighter.Meter);
            Same("lost turn", Old("lastStunnedTurn"), (double)fighter.LastLostTurn);
            Same("barrier", Old("barrierHp"), fighter.BarrierTotal);
            Lasts(fighter, fields, differ, tally);
        }
    }

    // What lasts on a fighter. What somebody else put on it ends a turn later here (GM5-16): as the old game's has ended, so does it.
    static void Lasts(Fighter fighter, Dictionary<string, JsonElement> fields, List<string> differ, Tally tally)
    {
        var theirs = (fields.TryGetValue("effects", out var effects) && effects.ValueKind == JsonValueKind.Array ? effects.EnumerateArray() : [])
            .Where(effect => effect.GetProperty("type").GetString() is not SpellMisses and not Season && !(effect.TryGetProperty("wearerSeason", out var season) && season.GetBoolean()))
            .Select(effect => (What: Waits(effect) ?? What(effect.GetProperty("name").GetString()!.Replace(" (Lament)", ""), OldScenes.Effect(effect)), Ends: effect.GetProperty("expiresTurn").GetDouble() is < 1e9 and var end ? (int?)end : null)).ToList();
        var left = new List<TimedEffect>();
        // (A creature's own maximum HP had what its spell adds to them in it.)
        foreach (var timed in fighter.Effects.Where(timed => timed.Effect is not BattleEffect.Held { Effect: MaxHpPercent } && timed.Key != SpellMisses && !timed.Key.StartsWith($"{Season}:", StringComparison.Ordinal)))
        {
            // (A masterwork's name says how fine it is.)
            var what = What(timed.Name.Replace("Greater Staff of the Guild", "Staff of the Guild"), timed.Effect);
            var at = theirs.FindIndex(one => one.What == what && (one.Ends == timed.Ends || one.Ends + 1 == timed.Ends && timed.By != fighter.Id));
            if (at >= 0)
                theirs.RemoveAt(at);
            else
                left.Add(timed);
        }
        if (theirs.Count == 0 && left.Count > 0 && left.All(timed => timed.Ends == fighter.Turns + 1 && timed.By != fighter.Id))
        {
            fighter.Effects = [.. fighter.Effects.Where(timed => !left.Contains(timed))];
            tally.Longer += left.Count;
        }
        else if (theirs.Count > 0 || left.Count > 0)
            differ.Add($"{fighter.Id}'s effects {string.Join(", ", theirs)}, port {string.Join(", ", left.Select(timed => $"{timed.Name} {Told(timed.Effect)} @{timed.Ends} by {timed.By}"))}");
    }

    // (A stun is told as one whatever it is called.)
    static string What(string name, BattleEffect effect) => effect switch
    {
        BattleEffect.Stun => "Stunned",
        BattleEffect.Charge charge => $"{name} charges {charge.Part.WeaponType} for {charge.Cast.Power}, {charge.Left?.ToString() ?? "any"} attacks",
        BattleEffect.Trigger waits => $"{name} answers {string.Join("+", waits.Part.AttackKinds ?? [])} with {waits.Cast.Power}",
        _ => $"{name} {Told(effect)}",
    };

    // The same of the old game's, whose amount is what the spell's power was.
    static string? Waits(JsonElement effect) => effect.GetProperty("type").GetString() switch
    {
        "next-melee-attack" => $"{effect.GetProperty("name").GetString()} charges melee for {Number(effect, "amount")}, {Number(effect, "remainingHits")} attacks",
        "unarmed-bonus-damage" => $"{effect.GetProperty("name").GetString()} charges unarmed for {Number(effect, "amount")}, any attacks",
        "melee-retaliation" => $"{effect.GetProperty("name").GetString()} answers melee with {Number(effect, "amount")}",
        _ => null,
    };

    // An effect with all its numbers, a list's entries too.
    static string Told(BattleEffect effect) => effect is BattleEffect.RaceDamageTakenPercent races ? $"Races {string.Join("+", races.Races)} {races.Amount}" : effect.ToString();
}
