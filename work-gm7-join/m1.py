import sys; sys.path.insert(0,'/tmp/claude-0/s/554588943032/scratchpad/work-gm7-join')
from res import *
B='Game/Statventure.Game.Data/Battles/'
solve(B+'Battle.Applied.cs',lambda o,b,h:o.replace("        // The turn that ends it and the hits, attacks or times that use it up; none: neither does.","        // The turn that ends it and the hits, attacks or times that use it up; none: neither does.")
  .replace("            BattleEffect.Charge charge => charge.Left,\n","            BattleEffect.Charge charge => charge.Left,\n            BattleEffect.Images images => images.Left,\n"))
solve(B+'Battle.ClassHits.cs',
"        // What a skill has put on it for so many hits is a hit nearer its end. What a charge adds to a hit is none, and one for so many spells counts casts (IsOver).\n",
"        bool IsStruck(TimedEffect timed) => !hit.Charged && IsWardFor(timed, hit) && !(IsForSpells(timed) && IsOf(_casting, hit));\n")
solve(B+'Battle.ClassTriggers.cs',ours)
solve(B+'Battle.Health.cs',"            AtMoment(fighter, SpellPart.Trigger.Hurt, amount: lost + diverted);\n        }\n        PassOn(fighter, lost + diverted, moved, elements, by);\n")
solve(B+'Battle.Reactions.cs',lambda o,b,h:o.replace("""    /// Not what a spell left waiting: an answer to a blow and a toll set off no reaction, and nothing that waits for a hit answers them (GM7-P9). What somebody wears or has laid against spells does what it does
    /// against an answer as well, for that is a hit; a toll is none (<see cref="Hit.Toll"/>).""","""    /// Not what a spell left waiting nor what a guard sends back: an answer to a blow, a toll and a spell turned back set off no reaction, and nothing that waits for a hit answers them (GM7-P9). What somebody
    /// wears or has laid against spells does what it does against an answer as well, for that is a hit; a toll is none (<see cref="Hit.Toll"/>)."""))
solve(B+'Battle.Skills.cs',"""        // One that strikes an image is made all the same, and nobody answers it.
        var image = !sweep && IsCaught(user, target, weapon, cause);
        var landed = !image && Strike(user, target, weapon, false, FocusOf(user) * Math.Max(0, 1 + percent / 100), LetGo(user), strike.HitPercent);
        if (!landed && !image)
            Missed(user, target, weapon);
        if (!sweep)
            AttackMade(user);
""")
solve(B+'Battle.SpellTargets.cs',"""            // Any of them, whom an earlier strike missed too. Nobody aims what strikes one drawn, so it takes one in a Shadow Step as well (GM7-94).
            SpellPart.RandomEnemy => Found(cast, part, Drawn([.. WithinReachOf(caster).Where(foe => IsReached(cast, foe))])),
            SpellPart.AnotherEnemy => Found(cast, part, Drawn([.. Foes().Where(foe => foe != picked && !cast.Struck.Contains(foe))])),
""")
solve(B+'BattleEffect.cs',lambda o,b,h:''.join(l+'\n' for l in sorted((o+h).splitlines(),key=lambda l:int(re.search(r'\((\d+)',l).group(1)))))
solve(B+'Mind/Judgement.cs',"""        or BattleEffect.SpellPowerPercent or BattleEffect.SpellCostPercent or BattleEffect.SpellDamagePercent or BattleEffect.Trigger or BattleEffect.NextSpell
        or BattleEffect.SpellGuard or BattleEffect.HitGuard or BattleEffect.DebuffGuard or BattleEffect.DeathGuard or BattleEffect.Images or BattleEffect.DrawSpells or BattleEffect.Link);
""")
solve(B+'State/FighterState.cs',both)
solve('Game/Statventure.Game.Data/Magic/LaterSteps.cs','',"""        // As a barrier ends: until A11's second half. As a status or a hold does: the part around it waits for A13.
        SpellPart.Trigger { At: SpellPart.Trigger.Ends } => "A11",
        // What one who was called does as it falls is played.
        SpellPart.Trigger { At: SpellPart.Trigger.EnemyFalls } or SpellPart.Trigger { At: SpellPart.Trigger.Falls, To: not SpellPart.Summoned } => "A12",
        SpellPart.Summon { FromFallen: true } => "A12",
        // What waits for a step of its own is named by that alone.
        SpellPart.Summon { While: { } held } when held.Any(one => Of(one) is null && !Battle.CanHold(one)) => "GM9",
""")
solve('Game/Statventure.Game/Screens/Battle/BattleTexts.cs',
"""    /// <summary>An effect as the card and the icons name it: "Barkskin Tonic · 3 turns", "Arcane Infusion · 2 attacks", "Ice Mirror · 2 images · 3 turns", "Spring Trap · Armed", "Guard" (GM5-14; the old "3 turn(s)").</summary>
""",
"""        : (effect.Effect switch
            {
                BattleEffect.Charge { Left: { } left } => $"{effect.Name} · {(left == 1 ? "1 attack" : $"{left} attacks")}",
                BattleEffect.Images { Left: var left } => $"{effect.Name} · {(left == 1 ? "1 image" : $"{left} images")}",
                _ => effect.Name,
            })
            + (effect.Effect is not BattleEffect.Stanced && TurnsLeft(effect, bearer, acting) is { } turns ? $" · {(turns == 1 ? "1 turn" : $"{turns} turns")}" : "");
""")
