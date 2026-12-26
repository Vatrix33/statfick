using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Statventure.Game.Data.Magic;
using Statventure.Packs;
using Statventure.Records;
using Statventure.Tests.Infrastructure;

namespace Statventure.Game.Tests;

/// <summary>
/// The 549 spells made anew are what the user approved (GM7 step A4; Docs/Game/Magic.md, "How it works", step A4): what <c>Tools/Spells/</c> wrote is held to the 24
/// drafts, read here by code of its own (<see cref="SpellDrafts"/>), spell by spell and number by number, and the 904 values of [X] to the drafts' formula. A spell that
/// has no parts yet is not among the game's.
/// </summary>
public partial class SpellDraftTests
{
    static readonly IReadOnlyDictionary<string, (string Id, Spell Spell)> ByName = SpellDrafts.Made.ToDictionary(made => made.Value.Name, made => (made.Key, made.Value));

    static readonly Dictionary<string, string> Short = new() { ["strength"] = "Str", ["vitality"] = "Vit", ["mind"] = "Mind", ["intelligence"] = "Int", ["wisdom"] = "Wis", ["speed"] = "Speed" };

    static readonly (string Word, string InTheDrafts)[] Augments =
    [
        (Spell.AugmentPower, "Power"), (Spell.AugmentPenetration, "Resistance penetration"), (Spell.AugmentStrength, "Effect strength"), (Spell.AugmentDuration, "Effect duration"), (Spell.AugmentChance, "Effect chance"),
        (Spell.AugmentMana, "Mana cost"), (Spell.AugmentVitality, "Summon Vitality"), (Spell.AugmentMight, "Summon Might"), (Spell.AugmentSpeed, "Summon Speed"),
    ];

    static string Number(double value) => value.ToString("#,0.##", CultureInfo.InvariantCulture);

    /// <summary>One spell for each draft and no more; the counts are those the survey of the drafts found with other scripts ("magic-content" 4).</summary>
    [Fact]
    public void EveryDraftHasItsSpell()
    {
        Assert.Equal(549, SpellDrafts.All.Count);
        Assert.Equal(168, SpellDrafts.All.Count(draft => draft.New));
        Assert.All(SpellDrafts.All.Where(draft => draft.New).CountBy(draft => draft.Element), element => Assert.Equal(14, element.Value));
        Assert.Equal(SpellDrafts.All.Select(draft => draft.Name).Order(StringComparer.Ordinal), SpellDrafts.Made.Values.Select(spell => spell.Name).Order(StringComparer.Ordinal));
        Assert.Equal(
            "basic 30 16 1, fire 31 11 3, water 22 21 3, earth 31 11 3, wind 29 15 2, lightning 33 10 2, ice 30 14 1, holy 22 22 2, dark 30 13 3, nature 25 15 6, death 34 7 5, blood 31 14 1",
            string.Join(", ", SpellDrafts.Made.Values.GroupBy(spell => spell.Element).OrderBy(spells => Array.IndexOf(Elements, spells.Key))
                .Select(spells => $"{spells.Key} {spells.Count(spell => spell.Kind == Spell.Damage)} {spells.Count(spell => spell.Kind == Spell.Support)} {spells.Count(spell => spell.Kind == Spell.Summon)}")));
        Assert.Equal([73, 72, 73, 73, 78, 48, 48, 36, 36, 12], Enumerable.Range(1, 10).Select(tier => SpellDrafts.Made.Values.Count(spell => spell.Tier == tier)));
        Assert.Equal([0, 48, 485, 11, 5], Enumerable.Range(1, 5).Select(points => SpellDrafts.Made.Values.Count(spell => spell.ActionPoints == points)));
        Assert.Equal(452, SpellDrafts.Made.Values.Count(spell => spell.Power is not null));
    }

    static readonly string[] Elements = ["basic", "fire", "water", "earth", "wind", "lightning", "ice", "holy", "dark", "nature", "death", "blood"];

    /// <summary>
    /// The beginning of the draft's rule line, written again from the record, is that line: Action Points, Mana, a new spell's silver, the power. What the head
    /// keeps for its parts is the rest of the line, to the last letter, so that no number of it is lost on the way. With it goes what the user decided later about the
    /// spell, which overrules that rest: such a spell must not get into the game with its draft's text.
    /// </summary>
    [Fact]
    public void ItsCostAndItsPowerAreTheDrafts()
    {
        foreach (var draft in SpellDrafts.All)
        {
            var (id, spell) = ByName[draft.Name];
            var line = $"{spell.ActionPoints} AP, {Number(spell.Mana)} Mana" + (draft.New ? $", {Number(spell.PriceSilver)} silver" : "")
                + (spell.Power is { } power ? $"; power {Number(power.Base)} + {Short[power.Primary]} ×{Number(power.PrimaryRatio)} + {Short[power.Secondary]} ×{Number(power.SecondaryRatio)} (" : ". ");
            if (SpellDrafts.Heads.TryGetValue(id, out var head))
            {
                Assert.Equal(draft.Rule, line + (head.Reference is { } reference ? $"{reference}). " : "") + head.Rule);
                Assert.Equal(draft.Description, head.Description);
                Assert.Equal((draft.File, draft.Element + ".json", draft.Changed), (head.Draft, head.File, head.Changed));
            }
            else
            {
                Assert.StartsWith(line, draft.Rule);
                Assert.True(draft.Changed is null || spell.Description != draft.Description, $"{id}: a later decision overrules its draft's text");
            }
            // The table at the head of the draft says the same.
            Assert.Equal([$"{spell.Tier}", spell.Name, $"{spell.ActionPoints}", Number(spell.Mana)], [draft.Row[0], draft.Row[1], draft.Row[3], draft.Row[4]]);
        }
        Assert.Equal(["Control Weather"], SpellDrafts.All.Where(draft => draft.Changed is not null).Select(draft => draft.Name));
    }

    /// <summary>
    /// Its element, tier and kind, whom the caster picks, and that a tower teaches it. A reworked spell keeps the old game's kind and price; the drafts say neither. A new one is
    /// damage if its heading calls it offensive and names enemies as those it is for, whether it strikes at the cast or, as Ball Lightning, only later.
    /// </summary>
    [Fact]
    public void WhatItIsAndWhomItIsForAreTheDrafts()
    {
        foreach (var draft in SpellDrafts.All)
        {
            var (id, spell) = ByName[draft.Name];
            var whom = draft.Whom.Replace(" (new spell)", "", StringComparison.Ordinal);
            string kind;
            if (draft.New)
                kind = whom.StartsWith("summon", StringComparison.Ordinal) && !whom.Contains("like") ? Spell.Summon
                    : AimedAtEnemies().IsMatch(whom) && !whom.Contains("no damage") ? Spell.Damage : Spell.Support;
            else
            {
                var old = OldSpells.All[id];
                Assert.Equal((draft.Name, draft.Element, draft.Tier), (old.GetProperty("name").GetString(), old.GetProperty("element").GetString(), old.GetProperty("tier").GetInt32()));
                Assert.Equal(old.GetProperty("priceSilver").GetInt32(), spell.PriceSilver);
                kind = old.GetProperty("effects").EnumerateArray().Any(effect => effect.GetProperty("type").GetString() == "summon-friendly") ? Spell.Summon
                    : old.GetProperty("type").GetString() == "Damage" ? Spell.Damage : Spell.Support;
            }
            var target = whom switch
            {
                _ when whom.Contains("fallen or not") => Spell.AnyAlly,
                _ when whom.Contains("a fallen ally") => Spell.FallenAlly,
                _ when whom.Contains("an enemy or an ally") => Spell.EnemyOrAlly,
                _ when whom.Contains("yourself or an ally") => Spell.Ally,
                _ when whom.Contains("an ally") => Spell.OtherAlly,
                _ when whom.Contains("one target") || whom.Contains("up to three enemies") || whom.Contains("(arcing)") => Spell.Enemy,
                _ => Spell.Nobody,
            };
            Assert.Equal((id, draft.Element, draft.Tier, kind, target), (id, spell.Element, spell.Tier, spell.Kind, spell.Target));
            Assert.True(spell is { InShops: true, InCatalogue: true, Casters: null, Seasons: null }, id);
        }
    }

    [GeneratedRegex("^offensive, (one target|all enemies|random enemies)")]
    private static partial Regex AimedAtEnemies();

    /// <summary>What else it costs: a share of the caster's HP, more Mana with each cast in a row, a fallen enemy. The script reads the rule lines for it; here the texts say it.</summary>
    [Fact]
    public void WhatElseItCostsIsTheDrafts()
    {
        static double? Found(Regex pattern, string text) => pattern.Match(text) is { Success: true } found ? double.Parse(found.Groups["n"].Value, CultureInfo.InvariantCulture) : null;
        foreach (var draft in SpellDrafts.All)
        {
            var spell = ByName[draft.Name].Spell;
            Assert.Equal((draft.Name, Found(PaidInHp(), draft.Description), Found(DearerInARow(), draft.Description), draft.Description.Contains("Needs a fallen enemy, which it uses up") && spell.Kind != Spell.Summon ? 1 : null),
                (spell.Name, spell.HpPercent, spell.RepeatManaPercent, spell.UsesFallen));
        }
        Assert.Equal(["Crimson Renewal 5", "Piercing Blood 5", "Sanguine Pact 10", "Sanguine Shell 8", "Soul Bargain 15", "Vessel Covenant 15"],
            SpellDrafts.Made.Values.Where(spell => spell.HpPercent is not null).Select(spell => $"{spell.Name} {spell.HpPercent}").Order(StringComparer.Ordinal));
        Assert.Equal(["Lesser Cascade"], SpellDrafts.Made.Values.Where(spell => spell.RepeatManaPercent is not null).Select(spell => spell.Name));
        Assert.Equal(["Corpse Burst"], SpellDrafts.Made.Values.Where(spell => spell.UsesFallen is not null).Select(spell => spell.Name));
    }

    [GeneratedRegex("(you (pay|lose)|Costs) (?<n>[0-9]+)% of your maximum HP")]
    private static partial Regex PaidInHp();

    [GeneratedRegex("Each cast in a row .* costs (?<n>[0-9]+)% more Mana")]
    private static partial Regex DearerInARow();

    /// <summary>The attributes it offers are its draft's, but for the two rows of table N the user answered (GM7-8, N10): Mudslide's duration is added, Dark Slumber's chance falls away.</summary>
    [Fact]
    public void ItOffersWhatItsDraftOffers()
    {
        foreach (var draft in SpellDrafts.All)
        {
            var offered = ByName[draft.Name].Spell.Augments;
            var line = string.Join(", ", Augments.Where(one => offered.Contains(one.Word)).Select(one => one.InTheDrafts)) + ".";
            Assert.Equal(offered.Order(StringComparer.Ordinal), offered.Distinct().Order(StringComparer.Ordinal));
            Assert.Equal(Spell.AllAugments.Where(offered.Contains), offered);
            Assert.Equal((draft.Name, draft.Name switch
            {
                "Mudslide" => draft.Augments.Replace("penetration, ", "penetration, Effect duration, ", StringComparison.Ordinal),
                "Dark Slumber" => draft.Augments.Replace("Effect chance, ", "", StringComparison.Ordinal),
                _ => draft.Augments,
            }), (draft.Name, line));
        }
        Assert.Equal([Spell.AugmentPower, Spell.AugmentPenetration, Spell.AugmentDuration, Spell.AugmentChance, Spell.AugmentMana], ByName["Mudslide"].Spell.Augments);
        Assert.DoesNotContain(Spell.AugmentChance, ByName["Dark Slumber"].Spell.Augments);
    }

    /// <summary>
    /// The 23 Dragonbreaths are marked, and 21 of them name what they weaken: what and by how much is what the table at the head of the draft says, where the script takes it from the rule line. The table has
    /// "15% stun" for "a 15% chance to stun", "all stats" for "all basic stats", and most of its lines leave out for how long.
    /// </summary>
    [Fact]
    public void ADragonbreathNamesWhatItWeakens()
    {
        foreach (var draft in SpellDrafts.All)
        {
            var (id, spell) = ByName[draft.Name];
            Assert.Equal((id, draft.Whom.Contains("Dragonbreath")), (id, spell.Dragonbreath));
            var named = KeptByTheDragonkin().Match(draft.Row[5]);
            if (!SpellDrafts.Heads.TryGetValue(id, out var head))
                continue;
            Assert.Equal((id, named.Success), (id, head.Weakening is not null));
            if (head.Weakening is { } weakening)
            {
                Assert.Contains($"Its weakening effect stays ({weakening}", draft.Rule);
                var what = named.Groups["what"].Value;
                what = what.EndsWith("% stun", StringComparison.Ordinal) ? $"a {what.Replace(" stun", "", StringComparison.Ordinal)} chance to stun" : what.Replace("all stats", "all basic stats", StringComparison.Ordinal);
                Assert.StartsWith(what, weakening, StringComparison.Ordinal);
                Assert.Matches("^( each)?( for [0-9] turns?)?( on every enemy)?$", weakening[what.Length..]);
                Assert.Matches("for [0-9] turns?", weakening);
            }
        }
        Assert.Equal(23, SpellDrafts.Made.Values.Count(spell => spell.Dragonbreath));
        Assert.Equal(["Dragonbreath - Crimson Deluge", "Dragonbreath - Dawnfire"],
            SpellDrafts.All.Where(draft => draft.Whom.Contains("Dragonbreath") && !KeptByTheDragonkin().IsMatch(draft.Row[5])).Select(draft => draft.Name).Order(StringComparer.Ordinal));
    }

    [GeneratedRegex(@"^(?<what>.*[0-9]%.*) kept \(Dragonbreath\)")]
    private static partial Regex KeptByTheDragonkin();

    /// <summary>
    /// The 904 values of [X] in the approved tables, by the drafts' formula alone: the base and a share of two attributes of the drafts' caster, at the level its tier is learned at and at Level 100. A half goes
    /// to the even number: 28 values lie just half-way, and rounding halves up would miss 14 of them.
    /// </summary>
    [Fact]
    public void TheApprovedValuesFollowFromThePower()
    {
        var (values, halves, missed) = (0, 0, 0);
        foreach (var draft in SpellDrafts.All)
        {
            var spell = ByName[draft.Name].Spell;
            Assert.Equal((draft.Name, draft.Values is not null), (draft.Name, spell.Power is not null));
            if (spell.Power is not { } power)
                continue;
            var levels = ValueAtLevel().Matches(draft.Values!);
            Assert.Equal([Math.Max(1, (spell.Tier - 1) * 10), 100], levels.Select(value => int.Parse(value.Groups["level"].Value)));
            foreach (Match value in levels)
            {
                var caster = SpellDrafts.Caster(spell, int.Parse(value.Groups["level"].Value));
                var exact = (decimal)power.Base + (decimal)power.PrimaryRatio * caster[power.Primary] + (decimal)power.SecondaryRatio * caster[power.Secondary];
                var approved = int.Parse(value.Groups["value"].Value, NumberStyles.AllowThousands, CultureInfo.InvariantCulture);
                Assert.Equal((draft.Name, value.Value, (decimal)approved), (draft.Name, value.Value, Math.Round(exact, MidpointRounding.ToEven)));
                values++;
                halves += exact % 1 == .5m ? 1 : 0;
                missed += Math.Round(exact, MidpointRounding.AwayFromZero) != approved ? 1 : 0;
            }
        }
        Assert.Equal((904, 28, 14), (values, halves, missed));
    }

    // "Level 1: 13 → 9" of a reworked spell, "Level 1: 9" of a new one.
    [GeneratedRegex(@"Level (?<level>\d+): (\S+ → )?(?<value>[\d,]*\d)")]
    private static partial Regex ValueAtLevel();

    /// <summary>
    /// A reworked spell keeps the old game's id (GM7-P2), a new one is named like them: the name, the element, the kind. In the order the new ones come after the last old one of their element and
    /// tier, in their draft's order, so all of one element and tier stand together as they did.
    /// </summary>
    [Fact]
    public void IdsAndPlacesGoOnWithTheOldGames()
    {
        var places = OldSpells.All.Keys.Select((id, i) => (id, i)).ToDictionary(old => old.id, old => (old.i + 1) * 10);
        foreach (var draft in SpellDrafts.All)
        {
            var (id, spell) = ByName[draft.Name];
            Assert.Equal((draft.Name, !draft.New), (draft.Name, places.ContainsKey(id)));
            if (!draft.New)
                Assert.Equal((id, places[id]), (id, spell.Order));
            else
                Assert.Equal($"{Between().Replace(draft.Name.Replace("'", "").ToLowerInvariant(), "-")}-{draft.Element}-{spell.Kind}", id);
        }
        // The seven aside, every old spell is there.
        Assert.Equal(places.Keys.Except(OldSpells.Kept).Order(StringComparer.Ordinal), SpellDrafts.Made.Keys.Where(places.ContainsKey).Order(StringComparer.Ordinal));
        foreach (var together in SpellDrafts.All.GroupBy(draft => (draft.Element, draft.Tier)))
        {
            var last = together.Where(draft => !draft.New).Max(draft => ByName[draft.Name].Spell.Order);
            Assert.Equal(together.Where(draft => draft.New).Select((_, i) => last + 1 + i), together.Where(draft => draft.New).Select(draft => ByName[draft.Name].Spell.Order));
        }
        Assert.Equal(556, SpellDrafts.Made.Values.Select(spell => spell.Order).Concat(OldSpells.Records.Values.Select(spell => spell.Order)).Distinct().Count());
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex Between();

    /// <summary>
    /// A spell without its parts is in a place where the game never looks. In the game's folder it would be refused: it does nothing. So every spell the game has is whole, and
    /// each of the 549 is either there or waits.
    /// </summary>
    [Fact]
    public void NoneIsAmongTheGamesWithoutItsParts()
    {
        var game = SpellDataTests.Committed().Spells;
        Assert.Empty(SpellDrafts.Heads.Keys.Intersect(game.Keys));
        Assert.Equal(549 + OldSpells.Kept.Count, SpellDrafts.Heads.Count + game.Count);
        Assert.All(game, spell => Assert.True(spell.Value.PartLists.Any(list => list.Parts.Count > 0) && spell.Value.Description.Length > 0, spell.Key));
        Assert.All(SpellDrafts.Heads, head => Assert.Equal(["it does nothing: give it a part (at $.parts)"], RecordChecks.Check(head.Value.Spell).Select(problem => problem.ToString()).Where(problem => problem.Contains("does nothing"))));

        // One without its parts put among them all the same (any of the 549, waiting or not): the strict reader stops there, the other leaves it out.
        var (id, one) = SpellDrafts.Made.First();
        using var folder = new ScratchFolder();
        Directory.CreateDirectory(folder["data/spells"]);
        File.WriteAllText(folder[$"data/spells/{id}.json"], RecordSerializer.ToJson(one with { Parts = [] }));
        using var data = new VirtualFileSystem([Mount.Folder(Path.Combine(RaceOracle.Engine, "Assets", "Data")), Mount.Folder(folder[""])]);
        Assert.Contains("it does nothing: give it a part", Assert.Throws<DataFileException>(() => SpellCatalogue.Load(data)).Message);
        Assert.Equal(game.Keys.Where(other => other != id), SpellCatalogue.Read(data).Spells.Keys);
    }

    /// <summary>A head's record is as the engine writes it, but for the two fields it waits for, so with them it is the game's file; and its file has them in the game's order.</summary>
    [Fact]
    public void AHeadIsAsTheEngineWritesIt()
    {
        foreach (var (id, head) in SpellDrafts.Heads)
        {
            var written = JsonNode.Parse(RecordSerializer.ToJson(head.Spell))!.AsObject();
            Assert.True(written.Remove("parts") && written.Remove("description"), id);
            Assert.Equal(written.ToJsonString(), head.Json.ToJsonString());
        }
        foreach (var file in SpellDrafts.Heads.Values.GroupBy(head => head.File))
            Assert.Equal(file.Select(head => head.Spell.Order).Order(), file.Select(head => head.Spell.Order));
    }
}
