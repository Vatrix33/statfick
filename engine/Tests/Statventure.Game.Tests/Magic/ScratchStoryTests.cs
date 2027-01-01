using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Magic;
using Statventure.Game.Screens.Battle;
using static Statventure.Game.Tests.BattleSpellHitsTests;
using static Statventure.Game.Tests.CastScenes;
using static Statventure.Game.Tests.ElementScenes;
using Spell = Statventure.Game.Data.Magic.Spell;

namespace Statventure.Game.Tests;

public class ScratchStoryTests
{
    [Fact]
    public void Read()
    {
        var text = new List<string>();
        static IEnumerable<SpellPart> In(SpellPart part) => part.Parts.SelectMany(In).Prepend(part);
        foreach (var (id, spell) in SpellDataTests.Committed().Spells.OrderBy(one => one.Value.Element, StringComparer.Ordinal))
        {
            if (!spell.Parts.SelectMany(In).Any(part => part is SpellPart.SpellGuard or SpellPart.HitGuard or SpellPart.DebuffGuard or SpellPart.DeathGuard or SpellPart.Images or SpellPart.DrawSpells or SpellPart.Link or SpellPart.Barrier { While.Count: > 0 } or SpellPart.Lasting { Effect: StatusImmune or SpeedLossImmune or IncomingAttackDamagePercent { Hits: > 0 } }))
                continue;
            var random = new System.Random(7);
            Fighter hero = new("player", "Noor", BattleSide.Party, Minded(Hero(worn: new() { PrimaryHand = ClassScenes.Sword })).Sheet), friend = new("mira", "Mira Fenwick", BattleSide.Party, Minded(Friend()).Sheet),
                foe = new("foe", "Bandit Captain", BattleSide.Enemies, Foe().Sheet), other = new("other", "Highway Bandit", BattleSide.Enemies, Foe().Sheet);
            Fighter[] all = [hero, friend, foe, other];
            var rules = RulesWith(new Dictionary<string, Spell> { [id] = spell, ["bolt"] = Casts(Spell.Enemy, Strikes(SpellPart.Target), Puts(SpellPart.Target, "burning") with { SharePercent = 10 }) with { Name = "Bolt", Mana = 100, Element = spell.Element } }, unfinished: true);
            var battle = new Battle(rules, all, () => random.NextDouble() * 0.6);
            battle.Start();
            foreach (var one in all)
                one.Sheet = one.Sheet with { Hp = one.Sheet.Hp / 2, Spells = [new() { Id = id }, new() { Id = "bolt" }] };
            text.Add($"\n=== {spell.Name} ({id}): {spell.Description}");
            void Tell(IReadOnlyList<BattleEvent> happened)
            {
                foreach (var line in BattleStory.Tell(battle, happened))
                    text.Add("   " + line.Text);
            }
            var cast = false;
            for (var turn = 0; turn < 16 && battle.Outcome is null; turn++)
            {
                var who = battle.Current!;
                if (who == hero && !cast)
                {
                    while (battle.Current == hero && battle.WhyNotCast(id, spell.Target == Spell.Enemy ? foe : hero) == Refusal.TooFewActionPoints)
                        Tell(battle.EndTurn());
                    if (battle.Current != hero)
                        continue;
                    Tell(battle.Cast(id, spell.Target == Spell.Enemy ? foe : hero));
                    cast = true;
                    text.Add("   [" + string.Join("; ", hero.Effects.Concat(foe.Effects).Select(effect => BattleTexts.Effect(effect, hero, true))) + "]");
                }
                else if (cast)
                {
                    var aim = who.Side == BattleSide.Party ? foe : turn % 2 == 0 ? hero : friend;
                    if (turn % 8 < 5 && battle.WhyNotCast("bolt", aim) is null)
                        Tell(battle.Cast("bolt", aim));
                    if (battle.Current == who && battle.ActionPoints >= 3)
                        Tell(battle.Attack(who.Side == BattleSide.Party ? foe : hero));
                }
                if (battle.Current == who && battle.Outcome is null)
                    Tell(battle.EndTurn());
            }
        }
        File.WriteAllLines("/tmp/claude-0/s/554588943032/scratchpad/work-gm7-a11/story.txt", text);
    }
}
