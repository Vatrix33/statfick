using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Magic;

namespace Statventure.Game.Tests;

/// <summary>A spell's text as its caster reads it (<see cref="SpellText"/>; GM7 step A7): its places filled from the caster's numbers.</summary>
public class SpellTextTests
{
    /// <summary>
    /// The seven kept from the old game read as they did there, for everybody its numbers are known of outside a battle (magic-numbers.json): [X] rounded down. The one that names
    /// its Mana (Thunderbolt of Talos) names it "before modifiers", whatever its caster pays.
    /// </summary>
    [Fact]
    public void TheSevenReadAsInTheOldGame()
    {
        var spells = SpellDataTests.Committed().Spells;
        var cases = OldGameReference.Load("magic-numbers").Cases;
        var ids = cases[0].Output.EnumerateArray().Select(id => id.GetString()!).ToList();
        var (texts, others) = (0, 0);
        foreach (var (scene, output) in cases.Skip(1).Where(one => one.Input.TryGetProperty("outside", out _) && !one.Input.GetProperty("party")[0].TryGetProperty("classes", out _)))
        {
            var sheet = OldScenes.Sheet(scene.GetProperty("party")[0]);
            var caster = SpellCaster.Of(sheet, OldScenes.Rules.Sheets, OldScenes.Rules.Items);
            foreach (var id in OldSpells.Kept)
            {
                // A Dryad's Nature spells are stronger now.
                if (sheet.Race == "dryad" && spells[id].Element == "nature")
                    continue;
                double Old(string of) => OldGameReference.Number(output.GetProperty(of)[ids.IndexOf(id)]);
                var text = OldSpells.All[id].GetProperty("description").GetString()!.Replace("[X]", JsValues.ToJsString(Math.Floor(Old("power"))));
                var numbers = SpellNumbers.Of(spells[id], caster);
                Assert.Equal(text, SpellText.Of(numbers));
                if (id == "thunderbolt-of-talos-lightning-unique" && numbers.Mana != 32)
                    others++;
                Assert.DoesNotContain("{", text);
                texts++;
            }
        }
        // 64 of them pay another Mana for the Thunderbolt than its text says.
        Assert.Equal((501, 64), (texts, others));
    }

    static string Read(Spell spell, params (string Word, int Ranks)[] ranks) => SpellText.Of(SpellNumbers.Of(
        spell with { Name = "Try", Element = "fire", Augments = Spell.AllAugments, Power = new() { Base = 100 } }, new() { Attributes = new(0, 0, 0, 0, 0, 0, 0, 57) },
        new() { Ranks = ranks.ToDictionary(one => one.Word, one => one.Ranks) }));

    [Fact]
    public void ATextShowsWhatTheRanksRaised()
    {
        var bolt = new Spell
        {
            Mana = 40, ActionPoints = 2, Description = "{power} damage past {penetration} points, a {chance} chance to burn for {share} of it over {turns} turns; {mana} Mana, {actionPoints} AP.",
            Parts = [new SpellPart.Damage { To = SpellPart.Target, Percent = 100, Penetration = 20 }, new SpellPart.PutStatus { To = SpellPart.Target, Status = "burning", Chance = 30, SharePercent = 15, Turns = 2 }],
        };
        Assert.Equal("100 damage past 20 points, a 30% chance to burn for 15% of it over 2 turns; 40 Mana, 2 AP.", Read(bolt));
        Assert.Equal("112 damage past 40 points, a 42% chance to burn for 18% of it over 4 turns; 36 Mana, 2 AP.",
            Read(bolt, (Spell.AugmentPower, 2), (Spell.AugmentPenetration, 2), (Spell.AugmentChance, 2), (Spell.AugmentStrength, 2), (Spell.AugmentDuration, 2), (Spell.AugmentMana, 2)));
        // A status said to be twice as strong takes twice its share.
        Assert.Equal("30%", Read(new() { Description = "{share}", Parts = [new SpellPart.PutStatus { Status = "burning", SharePercent = 15, Strength = 2 }] }));
        Assert.Equal("3.3% 22% 2", Read(new() { Description = "{maxHp} {percent} {stacks}", Parts = [new SpellPart.PutStatus { Status = "burning", Percent = 20, MaxHpPercent = 3, Stacks = 2 }] }, (Spell.AugmentStrength, 1)));
        // Sudden Heart Attack: a tenth of 57 Luck, and three ranks more.
        var sudden = new Spell { Description = "a {perThousand} in 1000 chance", Parts = [new SpellPart.Defeat { To = SpellPart.Target, PerThousand = 0, LuckPercent = 10 }] };
        Assert.Equal(("a 6 in 1000 chance", "a 9 in 1000 chance"), (Read(sudden), Read(sudden, (Spell.AugmentChance, 3))));
        // What the words say isn't said again by a sign.
        Assert.Equal("costs 33% less", Read(new() { Description = "costs {1.mana} less", Parts = [new SpellPart.NextSpell { To = SpellPart.Self, ManaPercent = -30 }] }, (Spell.AugmentStrength, 1)));
    }

    [Fact]
    public void ATurnAndMoreTurnsAreCalledSo()
    {
        Spell For(int turns, string text) => new() { Description = text, Parts = [new SpellPart.PutStatus { Status = "burning", Turns = turns }] };
        Assert.Equal(("for 1 turn.", "for 2 turns."), (Read(For(1, "for {turns} turns.")), Read(For(1, "for {turns} turn."), (Spell.AugmentDuration, 1))));
        Assert.Equal("for 1 turn", Read(For(1, "for {turns} turn")));
        // Only the word right behind the number, and only that word.
        Assert.Equal("1 of its turns, 1 turnstiles", Read(For(1, "{turns} of its turns, {turns} turnstiles")));
    }

    /// <summary>40 of the first 92 spells have "a" or "an" before a chance, and a rank takes many of them to 84 % or past it (Cinder Flood, Minor Firewall).</summary>
    [Fact]
    public void AnArticleGoesByTheNumberBehindIt()
    {
        Spell Chance(double chance, string text) => new() { Description = text, Parts = [new SpellPart.PutStatus { Status = "burning", Chance = chance }] };
        Assert.Equal(("a 70% chance", "an 84% chance"), (Read(Chance(70, "a {chance} chance")), Read(Chance(70, "a {chance} chance"), (Spell.AugmentChance, 1))));
        Assert.Equal(("an 80% chance", "a 96% chance"), (Read(Chance(80, "an {chance} chance")), Read(Chance(80, "an {chance} chance"), (Spell.AugmentChance, 1))));
        Assert.Equal("An 8% chance", Read(Chance(8, "A {chance} chance")));
        Spell Power(int power) => new() { Description = "a {1.power} an {1.power}", Parts = [new SpellPart.NextSpell { PowerPercent = power }] };
        foreach (var an in (int[])[8, 11, 18, 81, 800, 8000, 11000, 18500, 80000])
            Assert.Equal($"an {an}% an {an}%", Read(Power(an)));
        foreach (var a in (int[])[1, 7, 10, 12, 17, 19, 28, 98, 100, 110, 118, 180, 1100, 1800, 110000])
            Assert.Equal($"a {a}% a {a}%", Read(Power(a)));
        // Only the article right before the number, and only a word of its own.
        Assert.Equal("a plan 80% a", Read(Chance(80, "a plan {chance} a")));
        Assert.Equal("Alpha 80%", Read(Chance(80, "Alpha {chance}")));
    }
}
