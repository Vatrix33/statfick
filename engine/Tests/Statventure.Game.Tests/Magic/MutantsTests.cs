using System.Reflection;

namespace Statventure.Game.Tests;

public class MutantsTests
{
    [Fact]
    public void All()
    {
        string[] labels = ["unbroken", "no guard is asked of a spell at several", "the one aimed at isn't asked", "somebody no part is for is asked", "a caster who fell by it goes on", "a rod gives no Mana back", "what comes back is all parts for the target", "what comes back asks no condition", "a ward against spells is never used up", "a ward for two spells ends with one", "a ward for spells counts none down", "a ward against every attack counts whole spells", "each hit of a spell counts for a ward", "a spell's hit from elsewhere never uses a ward up", "one's own side's spell meets the guard", "what comes back meets a guard", "a guard is asked anew each time", "a guard isn't used up", "a swallowed spell is told as turned back", "a guard gives no Mana", "an image stands in for one of several", "no image stands in for a spell", "the miss is drawn all the same", "others' parts are lost with a swallowed one", "a swallowed spell strikes all the same", "one it does nothing to loses the guard", "a drawn strike asks no guard", "what a drawn strike brings doesn't come back", "all strikes come back with one", "a swallowed spell comes back", "it comes back at its whole power", "a weapon comes back too", "what comes back may miss", "a coat sends on what comes back", "what comes back uses no ward up", "what comes back sets off reactions", "nothing sets off reactions", "an image takes a friend's", "an image catches everything", "only what strikes one uses an image up", "one image takes all", "one image more", "an image isn't told", "an attack strikes past the images", "the off hand strikes past an image", "a skill at one strikes past the images", "a sweep strikes images", "a spell that is for no enemy is drawn", "a drawn strike's spell isn't drawn", "the picked rod isn't first", "a rod says it of its own", "a rod isn't told", "the target stays", "a second target stays", "a rod draws every element", "a rod for every spell draws none", "the others are struck too", "a drawn strike finds others", "a drawn strike of a spell for one asks no guard", "a rod takes the whole of it", "a rod weakens every hit", "a friend's hit meets the guard", "a hit of nothing uses the guard up", "the barrier isn't counted", "the barrier counts for what passes it", "the Balancer isn't counted", "as much is enough", "every hit is great enough", "a great hit's share isn't exact", "what a spell raised of a hero's HP stays", "what waits for a step is laid with a barrier", "the hit's guard stays", "a stopped hit hurts", "nothing is washed away", "only statuses are washed away", "what no cure takes is washed away", "the ward against debuffs stays", "what is washed away isn't told", "nothing keeps a defeat off", "the guard against defeat stays", "it heals nothing", "the healing is its bearer's", "no share is moved", "a moved share is moved on", "a share is moved to the fallen", "more is moved than there is", "what is moved is taken all the same", "a share goes further", "a share of what a barrier took is passed on", "a bond also deals its share", "a share meets no resistance", "a share has the caster's bonuses again", "a blow's share meets no Armor", "a spell's share meets Armor", "the weather counts for a share again", "a share's second element has no part", "the fallen take a share", "the linked aren't asked", "one link is any other", "a brand on the party burns its caster's side", "a brand strikes who took it", "a link is for every element", "a weapon's second element isn't told apart", "a share is rounded up", "a guard gives no Mana back at all", "a rod for no element draws none", "a link onto one it missed", "a link onto its bearer", "several aren't linked", "one alone is linked", "a lesser barrier brings its company", "a barrier's company stands by itself", "nothing goes with a barrier", "a barrier's company is for its bearer alone", "a barrier's status has no turns", "a barrier's company has no turns of its", "what comes later goes with the barrier", "a used up barrier's company stays", "a struck barrier's company goes", "a barrier's company outlasts its time", "a barrier ends its bearer's alone", "all that goes with a barrier ends", "a dispel takes a barrier's company", "nothing keeps Speed", "an attribute's loss lowers Speed", "a ward against statuses is none", "of two images the longer stay", "a link onto somebody harms", "two links have one place", "images for nothing stay", "the company of a barrier that is gone stays", "a barrier's end is no step's", "a swallowed spell reads as one turned back", "a status ward is told as before", "a spell on an image reads as a blow", "no guard says what it waits for", "a ward for two spells reads as for one", "a guard says no share", "the linked are told one by one", "a bond reads as a link", "a brand on the party reads as on a foe", "a share reads as any damage", "a share of a link that is gone isn't known", "a link that comes isn't known", "images aren't counted", "one image is images"];
        var lines = new List<string>();
        var only = File.Exists("/tmp/claude-0/s/554588943032/scratchpad/work-gm7-a11/only.txt") ? File.ReadAllText("/tmp/claude-0/s/554588943032/scratchpad/work-gm7-a11/only.txt").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToHashSet() : [];
        for (var on = 0; on < labels.Length; on++)
        {
            if (on > 0 && only.Count > 0 && !only.Contains(on))
                continue;
            Statventure.Game.Data.Mutant.On = on;
            var noticed = new List<string>();
            foreach (var type in new[] { typeof(BattleSpellGuardsTests), typeof(BattleSpellEffectsTests), typeof(BattleStoryTests), typeof(BattleStateCorrectedTests), typeof(GameSpellsCastTests), typeof(BattleTextsTests), typeof(SpellKindsTests), typeof(BattleSpellPartsTests), typeof(BattleSpellHitsTests), typeof(BattleSpellHelpTests), typeof(BattleCastingTests), typeof(OldCastingTests), typeof(JudgementTests), typeof(BattleStateTests), typeof(BattleStatusesTests), typeof(BattleReactionsTests), typeof(BattleClassTriggersTests), typeof(BattleSkillsTests) })
            {
                // One that notices it is enough.
                if (on > 0 && noticed.Count >= 1)
                    break;
                foreach (var method in type.GetMethods().Where(method => method.GetCustomAttributes<FactAttribute>().Any()))
                {
                    if (on > 0 && noticed.Count >= 1)
                        break;
                    if (type == typeof(BattleTextsTests) && method.Name != "ImagesSayHowManyThereAre")
                        continue;
                    foreach (var values in method.GetCustomAttributes<InlineDataAttribute>().Select(data => (object?[]?)data.GetData(method).Single()).DefaultIfEmpty(null))
                    {
                        if (method.GetParameters().Length > 0 && values is null)
                            continue;
                        try
                        {
                            method.Invoke(Activator.CreateInstance(type), values);
                        }
                        catch (TargetInvocationException wrong)
                        {
                            if (!noticed.Any(one => one.StartsWith(method.Name)))
                                noticed.Add(on == 0 ? method.Name + ": " + wrong.InnerException : method.Name + " (" + wrong.InnerException!.GetType().Name + ")");
                        }
                    }
                }
            }
            lines.Add(on + " " + labels[on] + " -> " + (noticed.Count == 0 ? "NOBODY" : string.Join(", ", noticed)));
            File.WriteAllLines("/tmp/claude-0/s/554588943032/scratchpad/work-gm7-a11/mutants.txt", lines);
        }
        Statventure.Game.Data.Mutant.On = 0;
    }
}
