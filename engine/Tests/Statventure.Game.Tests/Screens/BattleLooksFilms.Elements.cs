using System.Globalization;
using Statventure.Game.Data.Battles;
using Statventure.Game.Figures;
using Statventure.Game.Screens.Battle;
using Statventure.Imaging;

namespace Statventure.Game.Tests;

// The statuses and the reactions of the elements (GM5 steps D3 and D4): each as a film, several statuses at once, the icons as a set.
public partial class BattleLooksFilms
{
    static TimedEffect Bears(string id, int stacks = 1) =>
        new($"status:{id}", BattleElementsRecordTests.Game.Statuses[id].Name, new BattleEffect.Status(id, BattleElementsRecordTests.Game.Statuses[id], stacks, 1, 0, []));

    /// <summary>"chilled+exposed*3": Chilled, and Exposed three times.</summary>
    static TimedEffect[] All(string which) => [.. which.Split('+', StringSplitOptions.RemoveEmptyEntries).Select(one => one.Split('*') is [var id, var stacks] ? Bears(id, int.Parse(stacks, CultureInfo.InvariantCulture)) : Bears(one))];

    /// <summary>A status takes hold of the enemy.</summary>
    static void Begin(StagedBattle b, TimedEffect status)
    {
        var enemy = b.S.Battle.Find("enemy-1")!;
        enemy.Effects = [.. enemy.Effects.Where(other => other.Key != status.Key), status];
        Report(b, new EffectBegan("enemy-1", status));
    }

    static void Bear(StagedBattle b, string which)
    {
        b.S.Battle.Find("enemy-1")!.Effects = All(which);
        Report(b);
    }

    /// <summary>A turn's start: what the status takes, gives or costs, and that it is over if it goes with that.</summary>
    static void Act(StagedBattle b, string id)
    {
        var (enemy, cause) = (b.S.Battle.Find("enemy-1")!, new Cause(CauseKind.Effect, $"status:{id}", id));
        switch (id)
        {
            case "bleeding":
                Lose(b, 9);
                Report(b, new HpLost("enemy-1", 9, 0, "blood", cause, "player"));
                break;
            case "blessed":
                Lose(b, -22);
                Report(b, new HpRestored("enemy-1", 22, cause, null));
                break;
            case "shocked" or "frozen":
                var over = enemy.Effects.Single(effect => effect.Key == cause.Id);
                enemy.Effects = [];
                Report(b, new EffectEnded("enemy-1", over), id == "shocked" ? new ActionPointsLost("enemy-1", 1, ActionPointLoss.Shock) : new TurnLost("enemy-1"));
                break;
        }
    }

    /// <summary>A spell of the hero's sets a reaction off: what it does to the enemy, what it ends and what it leaves.</summary>
    static void React(StagedBattle b, string id, double damage, string leaves)
    {
        var (enemy, reaction) = (b.S.Battle.Find("enemy-1")!, BattleElementsRecordTests.Game.Reactions[id]);
        var (cause, there) = (new Cause(CauseKind.Reaction, id, reaction.Name), enemy.Effects.ToList());
        var ended = there.Where(effect => reaction.Ends && effect.Effect is BattleEffect.Status status && reaction.Statuses.Contains(status.Id)).ToList();
        Lose(b, damage);
        enemy.Effects = [.. there.Except(ended), .. All(leaves)];
        Report(b, [new ElementsReacted("player", "enemy-1", cause, reaction.Statuses, reaction.DamagePercent), new HpLost("enemy-1", damage, 0, reaction.Element, new Cause(CauseKind.Item, "spell", "Spell"), "player"),
            .. ended.Select(effect => new EffectCured("enemy-1", effect, cause)), .. All(leaves).Select(effect => new EffectBegan("enemy-1", effect))]);
    }

    [Fact]
    public void Elements()
    {
        if (Environment.GetEnvironmentVariable("STATVENTURE_BATTLE_LOOKS") is not { Length: > 0 } folder || Environment.GetEnvironmentVariable("STATVENTURE_BATTLE_LOOKS_ONLY") is null or "costs")
            return;
        using var studio = new Studio(gpu.Device, folder);
        var elements = BattleElementsRecordTests.Game;
        var one = new Cut(430, 134, 330, 350);
        var two = new Cut(200, 116, 560, 390);

        // Each status: it takes hold, its further stacks come, it acts.
        foreach (var (id, kind) in elements.Statuses)
        {
            List<(double, Action<StagedBattle>)> happens = [(.2, b => Begin(b, Bears(id)))];
            for (var stack = 2; stack <= kind.MostStacks; stack++)
            {
                var stacks = stack;
                happens.Add((.2 + (stack - 1) * 1.1, b => Begin(b, Bears(id, stacks))));
            }
            if (id is "bleeding" or "blessed" or "shocked" or "frozen")
                happens.Add((2, b => Act(b, id)));
            studio.Sample($"s-{id}", .1, 3.2, 3, kind.MostStacks > 1 ? 2.8 : id == "shocked" ? .75 : 1.2, one, b => Lose(b, id == "blessed" ? 40 : 0), [.. happens]);
        }

        // Each reaction, from the spell to the end.
        foreach (var (id, before, damage, leaves) in new[]
        {
            ("resonance", "burning+cracked+rooted", 58, ""), ("melt", "chilled*2", 74, ""), ("steam", "burning", 52, ""), ("topple", "off-balance", 66, ""), ("wildfire", "burning", 48, ""), ("electrocute", "soaked", 55, "shocked"),
            ("flash-freeze", "soaked", 44, "chilled*2"), ("purify", "hexed*2", 63, ""), ("devour", "exposed*3", 71, ""), ("overgrowth", "cracked*2", 46, "rooted"), ("exsanguinate", "bleeding", 82, ""), ("blood-harvest", "withered", 57, ""),
        })
            studio.Sample($"r-{id}", .3, 2.5, 3, .3, two, b => Bear(b, before),
                (.1, b => b.Figures.Of("player")!.Moves.Play(BattleMove.Cast)),
                (.65, b => React(b, id, damage, leaves)));

        // Several on one fighter, who strikes: they stay with the body. (Whoever is frozen can't: they are struck.)
        foreach (var (name, which) in Several)
            studio.Sample($"c-{name}", .1, 3, 3, .1, two, b => Bear(b, which), (.5, b =>
            {
                if (which.Contains("frozen", StringComparison.Ordinal))
                    Hurt(b, 46, false);
                else
                    Report(b, new AttackBegan("enemy-1", "player", 3), new StrikeMissed("enemy-1", "player", Longsword, false));
            }));

        // Several statuses on several fighters, the hero first, by day and by night: four frames a fifth of a second apart.
        foreach (var (name, companions, enemies, which) in Walls.Concat(Walls.Select(wall => wall with { Name = wall.Name + "-night" })))
            if (studio.Wants($"w-{name}"))
            {
                using var b = studio.Stage(1, (1440, 950));
                b.Fight(companions, enemies);
                var (fighters, lists) = (b.S.Battle.Fighters.ToList(), which.Split(','));
                for (var i = 0; i < fighters.Count; i++)
                    fighters[i].Effects = All(lists[i % lists.Length]);
                Report(b);
                Rest(b);
                if (name.EndsWith("-night", StringComparison.Ordinal))
                    Night(b);
                b.H.Wait(1.5);
                using var camera = new Camera(b, 1440, 950);
                camera.Take(new(0, 0, 1440, 950), 3);
                for (var i = 0; i < 4; i++)
                {
                    b.H.Wait(.2);
                    ImageFile.SavePng(Path.Combine(studio.Folder, $"w-{name}-{i}.png"), camera.Take(new(40, 80, 1360, 560)));
                }
            }

        // The icons over a fighter who bears them all, at two of the interface's scales.
        foreach (var scale in new[] { 1, 1.65f })
            if (studio.Wants("icons"))
                for (var row = 0; row < 3; row++)
                {
                    using var b = studio.Stage(scale);
                    b.Fight(0, 1);
                    b.S.Battle.Find("enemy-1")!.Effects = [.. elements.Statuses.Keys.Skip(row * 5).Take(5).Select(id => Bears(id))];
                    Report(b);
                    Rest(b);
                    b.H.Wait(.5);
                    using var camera = new Camera(b, (int)(Window.Width * scale), (int)(Window.Height * scale));
                    var icons = b.H.Document.QuerySelectorAll("[data-combat-target=\"enemy-1\"] .battle-status").Select(icon => icon.GetBoundingClientRect()).ToList();
                    var (left, top, right, bottom) = (icons.Min(at => at.X) - 4, icons.Min(at => at.Y) - 5, icons.Max(at => at.X + at.Width) + 4, icons.Max(at => at.Y + at.Height) + 7);
                    ImageFile.SavePng(Path.Combine(studio.Folder, string.Create(CultureInfo.InvariantCulture, $"icons-{row}-{scale}.png")),
                        camera.Take(new((int)(left * scale), (int)(top * scale), (int)((right - left) * scale), (int)((bottom - top) * scale)), 4));
                }
    }

    static readonly (string Name, string Which)[] Several =
    [
        ("fire-blood-crack", "burning+bleeding+cracked*2"), ("wet-cold-open", "soaked+chilled*2+exposed*2"), ("dark-dying", "hexed*2+withered+bleeding"), ("wind-shock-wet", "off-balance+shocked+soaked"),
        ("held-crack-fire", "rooted+cracked*3+burning"), ("ice-crack-open", "frozen+cracked*2+exposed*3"), ("good-and-bad", "blessed+burning+hexed"),
    ];

    static readonly (string Name, int Companions, int Enemies, string Which)[] Walls =
    [
        ("a", 2, 3, "exposed,soaked,cracked,off-balance,shocked,chilled"),
        ("b", 2, 3, "frozen,blessed,hexed,rooted,withered,bleeding"),
        ("c", 2, 3, "burning,exposed*3,cracked*3,chilled*2,hexed*3,bleeding"),
        ("mixed", 2, 3, "burning+cracked*2,soaked+chilled*2+exposed,hexed*2+withered+bleeding,rooted+cracked*3+burning,off-balance+shocked+soaked,blessed+burning+hexed"),
        ("crowd", 7, 8, "burning+cracked*2,soaked+chilled*2+exposed,hexed*2+withered+bleeding,rooted+cracked*3+burning,off-balance+shocked+soaked,blessed+burning+hexed,frozen,exposed*3"),
    ];
}
