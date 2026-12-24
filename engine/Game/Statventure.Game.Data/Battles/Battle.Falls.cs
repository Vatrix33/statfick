using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;

namespace Statventure.Game.Data.Battles;

/// <summary>One a battle can call in, as its enemy's file has it (GM9's records).</summary>
/// <param name="Id">The file's id (<c>steelguard-golem-level-35</c>).</param>
public sealed record Creature(string Id, string Name, ActorSheet Sheet, FighterTraits Traits);

// Falls (GM5 step A4, GM5-7: one rule for every death; the old tryRaceDeathSave, logFall, noteFall and risePhoenix,
// combat.js 595–628, 1920–1932 and 3467–3480), and who comes in the middle of a battle (summonFriendly, 2896–2956). What a
// fall earns is in Battle.Rewards.cs, what a class does at one in Battle.ClassTriggers.cs.
public sealed partial class Battle
{
    // A Phoenix Plume's one chance: whom it raises, at what share of their maximum HP, and whether that is still to come.
    sealed record Plume(string Fallen, double Percent, Cause Cause, bool Waits);

    /// <summary>
    /// The one rule for whoever is at 0 HP, by whatever: they may defy death by their race; else they fall, once, by the doing of
    /// <paramref name="by"/>, and what others wear for a fall acts. Nothing for one who stands.
    /// </summary>
    void Settle(Fighter fighter, IReadOnlyList<string> elements, Fighter? by)
    {
        if (fighter.Alive || Defies(fighter, elements))
            return;
        Tell(new Fell(fighter.Id, by?.Id));
        TakeAlong(fighter);
        ClassesAnswerFall(fighter, by, Credit(fighter, by));
        foreach (var wearer in FoesOf(fighter).ToList())
            foreach (var (item, sickle) in ArtifactEffects<KillRestorePercent>(wearer).ToList())
            {
                Heal(wearer, Share(MaximaOf(wearer).Hp, sickle.Amount), Of(item), wearer);
                RestoreMana(wearer, MaximaOf(wearer).Mana * (sickle.Mana ?? 0) / 100, Of(item));
            }
        Kindle(fighter);
    }

    // An Undead's gift: a chance to stand at 1 HP, smaller each time it comes true, none against some elements. A thing without
    // a will has none.
    bool Defies(Fighter fighter, IReadOnlyList<string> elements)
    {
        if (fighter.Traits.Inert || RaceEffects<DeathSaveDecay>(fighter).FirstOrDefault() is not { } gift || elements.Any(gift.ExcludedElements.Contains))
            return false;
        var chance = Math.Max(0, fighter.Tally.DefyChance ?? gift.InitialChance ?? 0);
        if (!Roll(chance))
            return false;
        SetHp(fighter, 1);
        fighter.Tally = fighter.Tally with { DefyChance = Math.Max(0, chance - Math.Max(0, gift.Reduction)) };
        Tell(new Saved(fighter.Id, 1, RaceCause(fighter)) { Chance = chance });
        return true;
    }

    // A fallen hero is claimed by the first of the heroes' Phoenix Plumes that hasn't claimed anybody, the fallen one's own too.
    void Kindle(Fighter fallen)
    {
        if (!fallen.IsHero)
            return;
        foreach (var wearer in _fighters.Where(fighter => fighter.IsHero))
            if (!_plumes.ContainsKey(wearer.Id) && ArtifactEffects<PartyRevive>(wearer).FirstOrDefault() is { Effect: { } plume } worn)
            {
                _plumes[wearer.Id] = new(fallen.Id, plume.Amount, Of(worn.Item), Waits: true);
                Tell(new PlumeKindled(fallen.Id, wearer.Id, Of(worn.Item)));
                return;
            }
    }

    /// <summary>Whether a fallen fighter's own Plume waits for its next turn, so it keeps its place in the order.</summary>
    bool RisesAtItsTurn(Fighter fighter) => !fighter.Alive && _plumes.GetValueOrDefault(fighter.Id) is { Waits: true } plume && plume.Fallen == fighter.Id;

    // The wearer's turn starts: whoever its Plume claimed rises, if nothing else has raised them.
    void RaisePlume(Fighter wearer)
    {
        if (_plumes.GetValueOrDefault(wearer.Id) is not { Waits: true } plume)
            return;
        _plumes[wearer.Id] = plume with { Waits = false };
        if (Find(plume.Fallen) is not { Alive: false } fallen)
            return;
        SetHp(fallen, Share(MaximaOf(fallen).Hp, plume.Percent));
        Tell(new RoseAgain(fallen.Id, fallen.Sheet.Hp, plume.Cause));
    }

    /// <summary>
    /// Calls a creature to a fighter's side for the rest of the battle, at a share of its HP and damage. It comes last in the
    /// order, its turn meter empty. Gives whether it came: not one nobody knows, and not into a crowd of a hundred.
    /// </summary>
    /// <param name="attributesPercent">How much higher its attributes are, with what the summoner's classes add.</param>
    bool Summon(Fighter summoner, string creature, double strengthPercent, Cause cause, double attributesPercent = 0)
    {
        if (_fighters.Count >= MostFighters || Rules.Creature(creature) is not { } called)
            return false;
        var same = _fighters.Count(fighter => fighter.Side == summoner.Side && fighter.SummonedBy is not null && fighter.CalledAs == called.Id);
        var summon = new Fighter($"summon-{++_summoned}", same > 0 ? $"{called.Name} {same + 1}" : called.Name, summoner.Side, Trained(called.Sheet, attributesPercent + ClassTotal<SummonBaseStatsPercent>(summoner, effect => effect.Amount)))
        {
            Traits = called.Traits, SummonedBy = summoner.Id, CalledAs = called.Id,
        };
        summon.Classes = ClassState.Of(Rules.Classes(summon.Sheet));
        _fighters.Add(summon);
        GrowHide(summon);
        FixMaxima(summon);
        var strength = Math.Max(1, strengthPercent) / 100;
        summon.MaxHp = Math.Max(1, Math.Floor(summon.MaxHp!.Value * strength));
        Fill(summon);
        if (strength != 1)
            summon.Effects = [new($"{cause.Id}:summon-strength", cause.Name, new BattleEffect.DamagePercent(JsNumbers.Round((strength - 1) * 1000) / 10)) { Incurable = true }];
        Tell(new Summoned(summon.Id, summoner.Id, cause));
        return true;
    }

    static ActorSheet Trained(ActorSheet sheet, double percent) =>
        percent == 0 ? sheet : sheet with { Attributes = AttributeSet.From(key => JsNumbers.ToInt(Math.Max(0, Math.Floor(sheet.Attributes[key] * (1 + percent / 100))))) };

    const int MostFighters = 100;

    Cause RaceCause(Fighter fighter) => new(CauseKind.Race, fighter.Sheet.Race!, ActorRules.RaceOf(fighter.Sheet, Rules.Sheets)?.Passive.Name ?? "");
}
