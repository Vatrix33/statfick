using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;
using Statventure.Game.Data.Magic;
using Statventure.Game.Session;

namespace Statventure.Game.Screens.Battle;

using Battle = Data.Battles.Battle;

/// <summary>A line of the log, and the event it is told with: once that is shown, the line is.</summary>
readonly record struct StoryLine(BattleEvent With, LineKind Kind, string Text);

/// <summary>
/// The battle in sentences (GM5 step C3; Docs/Game/Combat.md, "How it works"): what the rules reported of one action, told as the
/// old log told it (<c>old-game/scripts/combat.js</c>, every <c>log(</c>) in correct English (GM5-14): "You attack Bandit Captain", "for 1 turn".
/// Several events may be one sentence (a strike and its damage), and what a player sees elsewhere has none. Which event it is
/// decides everything, the line's colour too; no text is read back.
/// <para>As in the old log what an enemy strikes with, what it drank and which spell it casts stay unsaid.</para>
/// </summary>
sealed class BattleStory
{
    readonly Battle _battle;
    readonly IReadOnlyList<BattleEvent> _events;
    // The events another one's sentence has told already.
    readonly HashSet<int> _told = [];
    // A strike's sentence stands where its damage came, after what made that smaller.
    readonly Dictionary<int, string> _blows = [];
    int _at;
    StrikeLanded? _strike;

    BattleStory(Battle battle, IReadOnlyList<BattleEvent> events) => (_battle, _events) = (battle, events);

    /// <summary>The lines of one action's events, in their order.</summary>
    public static IReadOnlyList<StoryLine> Tell(Battle battle, IReadOnlyList<BattleEvent> events) => [.. new BattleStory(battle, events).Lines()];

    IEnumerable<StoryLine> Lines()
    {
        for (_at = 0; _at < _events.Count; _at++)
            if (_blows.TryGetValue(_at, out var blow))
                yield return new(_events[_at], LineKind.Hit, Closed(blow));
            else if (!_told.Contains(_at) && Line(_events[_at]) is { } line)
                yield return new(_events[_at], line.Kind, Closed(line.Text));
    }

    // ---------- Who ----------

    /// <summary>
    /// Somebody in a sentence, or several. The hero is "You" (GM5-47); everybody else, enemies and whoever was summoned too, has the name that
    /// stands on their plate, in the turn list and in the window (GM5-97), without an article, as a name has none.
    /// </summary>
    sealed record Who(string Name, bool You = false, bool Many = false)
    {
        /// <summary>At a sentence's start.</summary>
        public string Subject => Capital(Name);
        public string Whose => You ? "Your" : Capital(Theirs);

        /// <summary>Within one.</summary>
        public string Them => Name;
        public string Theirs => You ? "your" : Name + "'s";

        /// <summary>For one already named.</summary>
        public string Their => You ? "your" : "their";

        /// <summary>"attack" for the hero and for several, "attacks" for anybody else.</summary>
        public string Does(string verb) => You || Many ? verb : verb switch
        {
            [.., 's', 's' or 'h'] => verb + "es",
            [.., not ('a' or 'e' or 'o' or 'u'), 'y'] => verb[..^1] + "ies",
            _ => verb + "s",
        };
        public string Is => You || Many ? "are" : "is";
        public string Has => You || Many ? "have" : "has";
    }

    Fighter? Of(string? id) => id is null ? null : _battle.Find(id);

    Who Named(string id)
    {
        if (id == GameSession.HeroInBattle)
            return new("you", You: true);
        var name = Of(id)?.Name ?? id;
        return new(name.Contains(", ", StringComparison.Ordinal) ? name + Aside : name);
    }

    /// <summary>"you, Mira Fenwick and Torvald".</summary>
    Who Named(IReadOnlyList<string> ids) => ids.Count == 1 ? Named(ids[0]) : new(All([.. ids.Select(id => Named(id).Name)]), Many: true);

    // Stands behind a name with a comma in it until its sentence is done: "Gaian, Avatar of the Land, attacks you", but "You attack Gaian, Avatar
    // of the Land: 5 damage."
    const char Aside = '\uE000';

    // The comma that closes it comes before a word; a stop, a colon, a bracket or the possessive closes it by itself.
    static string Closed(string sentence)
    {
        for (var at = sentence.IndexOf(Aside); at >= 0; at = sentence.IndexOf(Aside))
            sentence = sentence[..at] + (sentence[(at + 1)..] is [' ', not '(', ..] ? "," : "") + sentence[(at + 1)..];
        return sentence;
    }

    bool OfParty(string id) => Of(id) is { Side: BattleSide.Party };

    // ---------- Words ----------

    static string Number(double value) => BattleTexts.Number(value);

    /// <summary>"a 20 HP barrier", "an 80 HP barrier".</summary>
    static string A(double value, string what)
    {
        var number = Number(value);
        var digits = number.Split('.')[0].Length;
        return (number[0] == '8' || digits % 3 == 2 && (number.StartsWith("11", StringComparison.Ordinal) || number.StartsWith("18", StringComparison.Ordinal)) ? "an " : "a ") + number + " " + what;
    }

    static string Count(double value, string one, string? several = null) => $"{Number(value)} {(value == 1 ? one : several ?? one + "s")}";

    static string Turns(int? turns) => turns is { } count ? " for " + Count(count, "turn") : "";

    /// <summary>"Bandit 1", "Bandit 1 and Bandit 2", "you, Mira Fenwick and Torvald".</summary>
    internal static string All(IReadOnlyList<string> names) => names.Count < 2 ? string.Concat(names) : string.Join(", ", names.SkipLast(1)) + " and " + names[^1];

    static string Signed(double value) => (value < 0 ? "−" : "+") + Number(Math.Abs(value));

    /// <summary>One of a kind with its article, "the Hourglass of Haste", but "Warden's Bell".</summary>
    static string The(string name) => name.Contains("'s ", StringComparison.Ordinal) || name.StartsWith("The ", StringComparison.Ordinal) ? name : "the " + name;

    /// <summary>"12 damage", "5 Holy damage", with what else there is to say of it in brackets, what a barrier kept off too.</summary>
    static string Damage(HpLost? lost, bool named = false, string kind = "", string? note = null)
    {
        var element = named && lost?.Element is { } of and not "physical" ? BattleTexts.Element(of) + " " : "";
        return $"{Number(lost?.Amount ?? 0)} {kind}{element}damage" + Notes(note, lost);
    }

    static string Notes(string? note, HpLost? lost)
    {
        string[] notes = [.. new[] { note, lost is { Absorbed: > 0 } ? $"{Number(lost.Absorbed)} absorbed" : null }.OfType<string>()];
        return notes.Length > 0 ? $" ({string.Join(", ", notes)})" : "";
    }

    static string Hp(double amount) => $"{Number(amount)} HP";

    static string Mana(double amount) => $"{Number(amount)} Mana";

    // ---------- What belongs together ----------

    // The next event of a kind that belongs to the sentence being told, up to where another action begins; it is told with it.
    T? Next<T>(Func<T, bool> belongs) where T : BattleEvent
    {
        for (var i = _at + 1; i < _events.Count && !Begins(_events[i]); i++)
            if (_events[i] is T one && !_told.Contains(i) && belongs(one))
            {
                _told.Add(i);
                return one;
            }
        return null;
    }

    IReadOnlyList<T> Rest<T>(Func<T, bool> belongs) where T : BattleEvent
    {
        var all = new List<T>();
        while (Next(belongs) is { } one)
            all.Add(one);
        return all;
    }

    // Where what one strike, one action or one turn's start did is over.
    static bool Begins(BattleEvent one) => one is AttackBegan or StrikeLanded or StrikeMissed or StruckAgain or TurnEnded or TurnBegan or TurnLost;

    // A strike's own damage. Its line comes with that; without any, at once.
    string? Blow(string attacker, string target, Weapon weapon, Func<HpLost?, string> line)
    {
        for (var i = _at + 1; i < _events.Count && !Begins(_events[i]); i++)
            if (_events[i] is HpLost lost && lost.Fighter == target && lost.By == attacker && lost.Cause.Name == weapon.Name)
            {
                _blows[i] = line(lost);
                return null;
            }
        return line(null);
    }

    /// <summary>What an item does by itself, an effect of a kind; none: it has none.</summary>
    T? Has<T>(Cause cause) where T : Effect => cause.Kind == CauseKind.Item ? ItemOf(cause)?.Effects.OfType<T>().FirstOrDefault() : null;

    GameItem? ItemOf(Cause cause) => _battle.Rules.Items.Get(cause.Id);

    /// <summary>Whether what happened is of an effect of a kind that a class of the fighter's gives.</summary>
    bool HasByClass<T>(string? id, Cause cause) where T : Effect => Of(id)?.Classes.Kit is { } kit
        && (kit.Passives.FirstOrDefault(passive => passive.Id == cause.Id)?.Effects ?? kit.Skill(cause.Id)?.Effects ?? []).Any(standing => standing.Effect is T);

    ClassSkill? SkillOf(string? id, Cause cause) => Of(id)?.Classes.Kit.Skill(cause.Id);

    /// <summary>The worn artifact of a fighter's that does something of a kind, whose name isn't in what it did.</summary>
    GameItem? Worn<T>(string? id) where T : Effect => Of(id) is { } fighter ? _battle.Rules.Items.WornArtifacts(fighter.Sheet).FirstOrDefault(item => item.Effects.OfType<T>().Any()) : null;

    // ---------- The sentences ----------

    static (LineKind Kind, string Text)? Note(string text) => (LineKind.Note, text);
    static (LineKind Kind, string Text)? Hit(string text) => (LineKind.Hit, text);
    static (LineKind Kind, string Text)? Heal(string text) => (LineKind.Heal, text);

    (LineKind Kind, string Text)? Line(BattleEvent one) => one switch
    {
        BattleBegan => Note($"Combat begins against {Roster()}."),
        TurnBegan(var id, var points) => (LineKind.Turn, $"{Named(id).Whose} turn — {Number(points)} AP."),
        TurnEnded(var id) => Note($"{Named(id).Subject} {Named(id).Does("end")} {Named(id).Their} turn."),
        TurnLost(var id) { How: SpellPart.Hold.Asleep } => Note($"{Named(id).Subject} {Named(id).Does("sleep")} through {Named(id).Their} turn."),
        TurnLost(var id) { How: var how } => Note($"{Named(id).Subject} {Named(id).Is} {Hold(how)} and {Named(id).Does("lose")} {Named(id).Their} turn."),
        TurnForfeited(var id, var points, var cause) => Note($"{cause.Name} fails: {Named(id).Them} {Named(id).Does("lose")} the {Number(points)} AP left of {Named(id).Their} turn."),
        WentHome(var id) => (LineKind.Fall, $"{Named(id).Subject} {Named(id).Does("return")} to where it was summoned from."),
        BattleEnded => (LineKind.Result, BattleTexts.Result(_battle, _events.OfType<EscapeTried>().LastOrDefault()?.Chance)),

        StrikeLanded landed => Struck(landed),
        StrikeMissed(var id, var target, var weapon, var offHand) => (LineKind.Miss, $"{Named(id).Subject} {Named(id).Does("miss")} {Named(target).Them}{With(id, weapon, offHand)}."),
        StruckAgain(var id, var target, var weapon) => Blow(id, target, weapon, lost => $"{weapon.Name} strikes {Named(target).Them} again: {Damage(lost)}.") is { } nothing ? Hit(nothing) : null,
        LightSplit(_, _, var parts) => Note($"{Capital(The(_strike?.Weapon.Name ?? "Golden Apex"))} splits the blow into light: {string.Join(", ", parts.Select(part => $"{Number(part.Amount)} {BattleTexts.Element(part.Element)}"))}."),
        SteppedIn stepped => Note(SteppedIn(stepped)),
        PowerReleased released => Hit(Released(released)),
        AttackReadied(var id, var percent, var cause) => Note($"{cause.Name}: {Named(id).Theirs} next weapon attack deals +{Number(percent)}% damage."),

        HpLost lost => Lost(lost),
        Fell(var id, _) => (LineKind.Fall, Of(id) is { CalledAs: Battle.StandardId, SummonedBy: { } bearer } standard ? $"{Named(bearer).Whose} {standard.Name} collapses." : $"{Named(id).Subject} {Named(id).Does("fall")}."),
        Saved(var id, var hp, var cause) { Chance: var chance } => Note(cause.Kind switch
        {
            CauseKind.Race => $"{Named(id).Subject} {Named(id).Does("defy")} death ({Number(chance ?? 0)}% chance).",
            CauseKind.Item => $"{cause.Name}: {Named(id).Them} {Named(id).Does("cling")} on at {Number(hp)} HP.",
            _ => $"{cause.Name}: {Named(id).Them} will not fall and {Named(id).Does("hold")} on at {Number(hp)} HP.",
        }),
        RoseAgain(var id, var hp, var cause) => Note($"{cause.Name}: {Named(id).Them} {(cause.Kind == CauseKind.Item ? "" : $"{Named(id).Does("fall")}, and ")}{Named(id).Does("rise")} again at {Number(hp)} HP."),
        PlumeKindled(var id, _, var cause) => Note($"{cause.Name} smoulders for {Named(id).Them}."),
        DamageSoftened(var id, _, var cause) => Note($"{cause.Name} softens the first blow against {Named(id).Them}."),
        BurdenShared shared => (shared.Healing ? LineKind.Heal : LineKind.Hit, Burden(shared)),
        KillCredited(var id, _, KillsTold) => (LineKind.Fall, $"{Named(id).Subject} {Named(id).Has} defeated at least {KillsTold} enemies in one combat."),

        HpRestored restored => Heal(Restored(restored)),
        ManaRestored(var id, var amount, var cause) => Heal($"{Named(id).Subject} {Named(id).Does("restore")} {Mana(amount)}{By(id, cause)}."),
        Meditated(var id, _) => Heal($"{Named(id).Subject} {Named(id).Does("meditate")} and {Named(id).Does("restore")} "
            + $"{Mana(Next<ManaRestored>(mana => mana.Fighter == id && mana.Cause.Kind == CauseKind.Nature)?.Amount ?? 0)}."),
        KiRestored(var id, _, var left, _) => Heal($"{Named(id).Subject} {Named(id).Does("restore")} Ki ({Number(left)}/{Number(Of(id) is { } monk ? _battle.KiMaximumOf(monk) : left)})."),
        BloodSuppliesChanged(var id, var amount, var left, _) => Note($"{Named(id).Subject} {Named(id).Does(amount > 0 ? "gain" : "use")} {Count(Math.Abs(amount), "Blood Supply", "Blood Supplies")} ({left} left)."),
        ManaLost lost => Note(LostMana(lost)),

        BarrierRaised(var id, var barrier, var cause) => Note(Has<AllyLowHpBarrier>(cause) is null ? $"{cause.Name} wraps {Named(id).Them} in {A(barrier, "HP barrier")}."
            : $"{cause.Name} rings: {Named(id).Them} {Named(id).Does("gain")} {A(barrier, "HP barrier")}."),
        BannerRaised(_, var side, var damage, var armor, var cause) => Note($"{cause.Name} rises over {(side == BattleSide.Party ? "your" : "the enemies'")} side: {Signed(damage)}% damage and {Signed(armor)}% Armor for the battle."),
        EffectBegan began => Begun(began),
        EffectCured cured => Cured(cured),
        EffectDispelled dispelled => Note(Unravelled(dispelled)),
        NothingToDispel(var id, var cause) => Note($"{cause.Name} finds no buff to end on {Named(id).Them}."),
        EffectRefused refused => Note(Refused(refused)),
        NothingToCure(var id, var cause) => Note($"{cause.Name} finds {(cause.Kind == CauseKind.Item ? "nothing to cure on" : "no debuff to remove from")} {Named(id).Them}."),

        LossAwaits(var id, var amount, var loss, var cause) => Note($"{cause.Name} {(loss == ActionPointLoss.Roots ? "roots" : "staggers")} {Named(id).Them}: {LostNextTurn(id, amount)}."),
        LossRefused(var id, var loss, var cause) => Note(loss == ActionPointLoss.Roots ? $"{Named(id).Subject} {Named(id).Does("resist")} {cause.Name}'s binding." : $"{Named(id).Subject} {Named(id).Does("shrug")} off {cause.Name}."),
        LossesLifted(var id, _, var cause) => Note($"{cause.Name} frees {Named(id).Them}: no AP lost on {Named(id).Their} next turn."),
        ActionPointsLost(var id, var amount, var loss) => Note($"{Named(id).Subject} {loss switch
        {
            ActionPointLoss.Roots => $"{Named(id).Does("struggle")} against the binding roots",
            ActionPointLoss.Stagger => Named(id).Does("reel"),
            ActionPointLoss.Traps => $"{Named(id).Is} caught in the traps",
            ActionPointLoss.Spell => $"still {Named(id).Does("reel")} from a spell",
            _ => $"{Named(id).Is} shocked",
        }} and {Named(id).Does("lose")} {Number(amount)} AP."),
        ActionPointsGained(var id, var amount, var cause) => Note(cause.Kind == CauseKind.Item ? $"{Named(id).Subject} {Named(id).Does("gain")} {Number(amount)} AP from {The(cause.Name)}."
            : $"{Named(id).Subject} {Named(id).Does("recover")} {Number(amount)} AP with {cause.Name}."),
        FootingKept(var id) => Note($"{Named(id).Subject} {Named(id).Does("keep")} {Named(id).Their} footing: no AP lost."),
        MeterPushed(var id, var amount, var cause) => Note($"{cause.Name} brings {Named(id).Theirs} next turn {(amount > 0 ? "closer" : "further away")}."),
        PushRefused(var id, var cause) => Note($"{Named(id).Subject} {Named(id).Does("shrug")} off {cause.Name}."),

        ReactionDeclined({ Fighter: var id, Item: var item }) => Note($"{Named(id).Subject} {Named(id).Does("decline")} {item.Name}."),
        Reacted({ Fighter: var id } answer) => Hit(Answered(Named(id), answer)),
        ItemUsed used => Used(used),
        TrapSprung sprung => Sprung(sprung),
        ElementsReacted(var id, var target, var reaction, var statuses, var percent) => (LineKind.Spell, $"{Named(id).Subject} {Named(id).Does("set")} off {reaction.Name} on {Named(target).Them} "
            + $"({All([.. statuses.Select(status => _battle.Rules.Elements.Statuses.GetValueOrDefault(status)?.Name ?? status)])}){(percent > 0 ? $": +{Number(percent)}% damage" : "")}."),
        StanceTaken(var id, var stance, _) => Note($"{Named(id).Subject} {Named(id).Does("use")} {stance} until {Named(id).Their} next turn."),
        SeasonTurned(var id, _, { Kind: CauseKind.Spell } spell) => Note($"{Named(id).Subject} {Named(id).Does("turn")} {The(spell.Name)}!"),
        SeasonTurned(var id, var season, var cause) => Note($"{Named(id).Whose} {cause.Name} turns to {season}."),
        WeatherSet(var id, var weather, var cause) => Note($"{Named(id).Subject} {Named(id).Does("change")} the weather to {weather.Name} with {cause.Name}."),
        // Its end is told (GM5-155), unless the place's own is the same: then nothing has changed.
        WeatherOver(var weather, var now) => weather.Id == now?.Id ? null : Note($"{Capital(weather.Called ?? The(weather.Name))} passes."),
        FieldLaid(_, var field, var turns) => Note($"{field.Name} covers the whole battle{Turns(turns)}."),
        FieldOver(var field) => Note($"{field.Name} no longer covers the battle."),
        Summoned(var id, var summoner, var cause) => (LineKind.Spell, Called(id, Named(summoner), cause)),
        // Who got away is told as the battle's result.
        EscapeTried(var id, var chance, false, _) => (LineKind.Miss, $"{Named(id).Subject} {Named(id).Does("fail")} to escape ({Number(chance)}% chance)."),

        SpellCast cast => (LineKind.Spell, Spoken(cast)),
        SpellMissed(_, var target, var spell) => (LineKind.Miss, $"{spell.Name} misses {Named(target).Them}."),
        SpellStopped(var id, var caster, var spell, var back, var by) => (LineKind.Miss, back ? $"{by.Name} turns {spell.Name} back on {Named(caster).Them}." : $"{by.Name} swallows {spell.Name}: it does nothing to {Named(id).Them}."),
        SpellDrawn(var id, _, var caster, var spell, var by) => Note($"{by.Name} draws {Named(caster).Theirs} {spell.Name} to {Named(id).Them}."),
        ImageStruck(var id, var attacker, var attack, var by) => (LineKind.Miss, attack.Kind == CauseKind.Spell ? $"{attack.Name} strikes {by.Name} instead of {Named(id).Them}."
            : $"{Named(attacker).Subject} {Named(attacker).Does("strike")} {by.Name} instead of {Named(id).Them}."),
        HitStopped(var id, _, var by) => Note($"{by.Name} turns the hit on {Named(id).Them} aside: nothing of it takes hold."),
        SpellResisted(var id, var spell) => Note($"{Named(id).Subject} {Named(id).Does("resist")} {spell.Name}."),
        HoldWaits(var id, var how, _) => Note($"{Named(id).Subject} can't be {(how == SpellPart.Hold.Stone ? "turned to stone" : Hold(how))} again yet."),
        DamageKeptOff(var id, var by) => Note($"{by.Name} keeps all damage off {Named(id).Them}."),
        EffectBroken(var id, _) => Note($"The blow wakes {Named(id).Them}."),
        SpellCarried(_, var target, var spell, var by) => (LineKind.Spell, $"{by.Name} carries {spell.Name} to {Named(target).Them}."),
        SpellRepeated(_, _, var spell, var by) => (LineKind.Spell, $"{by.Name} casts {spell.Name} a second time."),

        // One that needs luck is told with its roll.
        SkillUsed used => _events.Skip(_at).OfType<DieRolled>().Any(rolled => rolled.Skill == used.Skill) ? null : Note(Activated(used)),
        DieRolled(var id, var roll, var sides, var skill) => Note($"{Named(id).Subject} {Named(id).Does("use")} {skill.Name} and {Named(id).Does("roll")} {roll}."
            + (roll < sides ? " The skill remains ready." : SkillOf(id, skill) is { Attacks: 1 } sure && sure.Effects.Any(standing => standing.Effect is WeaponCritAlways) ? $" {(Named(id).You ? "Your" : "Their")} next attack is a guaranteed critical hit." : "")),
        SkillStopped(var id, var skill) => Note($"{Named(id).Subject} {Named(id).Does("stop")} {skill.Name}."),
        SkillsRefreshed(var id, var cause) => Note(_events.Take(_at).OfType<SkillUsed>().Any(used => used.Skill.Id == cause.Id) ? $"{cause.Name}: {Named(id).Theirs} other skills are ready again."
            : $"{cause.Name} refreshes{(_events.Take(_at).OfType<Fell>().LastOrDefault() is { } fell ? $" after {Named(fell.Fighter).Them} {(Named(fell.Fighter).You ? "are" : "is")} defeated" : "")}."),
        WeaponStolen(var id, var from, var item, _) => Note($"{Named(id).Subject} {Named(id).Does("steal")} {_battle.Rules.Items.Get(item)?.Name ?? "a weapon"} from {Named(from).Them}."),
        ForetellingTold told => Note(Foretold(told)),
        IntentRead read => Note($"{Named(read.Reader).Subject} {Named(read.Reader).Does("read")} {Named(read.Fighter).Theirs} intent: {Intent(read)} is most likely right now."),

        Paid(var id, var experience, var silver) => Note($"{Named(id).Subject} {Named(id).Does("grant")} {Number(experience)} EXP and {ShopRules.FormatPrice(silver)}."),
        WonAlone(var id) => Note($"{Named(id).Subject} {Named(id).Does("earn")} a victory with no living ally remaining."),
        WonUnhurt(var id) => Note($"{Named(id).Subject} {Named(id).Does("finish")} combat without taking damage."),

        // An attack's strikes tell it; the icon over a fighter goes with its effect; the window asks a question; the card counts charges.
        _ => null,
    };

    /// <summary>The old log's one word on a hero's kills in a battle, at the third.</summary>
    const int KillsTold = 3;

    static string Capital(string text) => char.ToUpperInvariant(text[0]) + text[1..];

    /// <summary>"Bandit Captain, Highway Bandit ×2": the enemies by name, several of one name together, without their numbers.</summary>
    string Roster() => string.Join(", ", _battle.Fighters.Where(fighter => fighter is { Side: BattleSide.Enemies, SummonedBy: null }).GroupBy(fighter => fighter.PlainName)
        .Select(kind => kind.Count() > 1 ? $"{kind.Key} ×{kind.Count()}" : kind.Key));

    string With(string id, Weapon weapon, bool offHand) => OfParty(id) ? $" with {weapon.Name}{(offHand ? " (off-hand)" : "")}" : "";

    (LineKind, string)? Struck(StrikeLanded landed)
    {
        _strike = landed;
        var (id, target, weapon, offHand, critical) = landed;
        return Blow(id, target, weapon, lost => $"{Named(id).Subject} {Named(id).Does("attack")} {Named(target).Them}{With(id, weapon, offHand)}: {Damage(lost, note: critical ? "critical" : null)}.") is { } nothing ? Hit(nothing) : null;
    }

    string SteppedIn(SteppedIn stepped)
    {
        var (who, meant, cause) = (Named(stepped.Fighter), Named(stepped.Meant), stepped.Cause);
        return cause.Id.EndsWith(":ward", StringComparison.Ordinal) ? $"{who.Subject} {who.Does("block")} the attack meant for {meant.Them} with {cause.Name}."
            : HasByClass<InterceptAllyAttackChance>(stepped.Fighter, cause) ? $"{who.Subject} {who.Does("intercept")} the attack meant for {meant.Them}."
            : $"{who.Subject} {who.Does("draw")} {Named(stepped.Attacker).Theirs} attention.";
    }

    string Released(PowerReleased released)
    {
        var (id, percent, cause) = released;
        var damage = $"+{Number(percent)}% damage";
        if (Has<DamageCharge>(cause) is { } charge)
            return $"{Named(id).Subject} {Named(id).Does("release")} {cause.Name}: {damage} ({Count(percent == charge.FullBonusPercent ? charge.Maximum : Math.Round(percent / charge.Amount), "charge")}).";
        return Has<CriticalChainDamagePercent>(cause) is not null ? $"{cause.Name} releases its gathered light: {damage}."
            : Has<FifthAttackBoost>(cause) is not null ? $"{cause.Name}'s fifth attack pays out: {damage}."
            : $"{cause.Name} strengthens {Named(id).Theirs} blow: {damage}.";
    }

    // Everything that hurts but a strike's own damage.
    (LineKind, string)? Lost(HpLost lost)
    {
        var (who, cause) = (Named(lost.Fighter), lost.Cause);
        var by = lost.By is { } id ? Named(id) : null;
        return cause.Kind switch
        {
            CauseKind.Effect => Hit(Suffered(lost, who)),
            CauseKind.Class when lost.By == lost.Fighter => Hit(Given(lost, who)),
            CauseKind.Class when lost.By is null => Hit($"{who.Subject} {who.Does("lose")} {Hp(lost.Amount)} to {cause.Name}{Notes(null, lost)}."),
            CauseKind.Class when HasByClass<Riposte>(lost.By, cause) => Hit($"{by!.Subject} {by.Does("riposte")} for {Damage(lost)}."),
            CauseKind.Class when HasByClass<EchoWeaponHit>(lost.By, cause) => Hit($"{by!.Whose} spectral echo deals {Damage(lost)}."),
            // The line of the burden says what each ally gets.
            CauseKind.Item when Has<SharedBurden>(cause) is not null => null,
            CauseKind.Item when Has<TurnStartStar>(cause) is not null => Hit($"{cause.Name}: a falling star deals {Damage(lost, named: true)} to {who.Them}."),
            CauseKind.Item when by is not null && ItemOf(cause) is { Thorns: > 0 } => Hit($"{who.Subject} {who.Does("take")} {Damage(lost)} from {by.Theirs} spiked armor."),
            CauseKind.Item when by is not null && Has<MeleeThornsPercent>(cause) is not null => Hit($"{who.Subject} {who.Does("take")} {Damage(lost)} from {by.Theirs} {cause.Name}."),
            CauseKind.Item when _strike is { } strike && strike.Weapon.Name == cause.Name && strike.Fighter == lost.By => Hit(More(lost, strike, who)),
            // What a class adds to a strike.
            CauseKind.Class when _strike is { } strike && strike.Fighter == lost.By && strike.Target == lost.Fighter => Hit($"{cause.Name} deals {Damage(lost, named: true, kind: "additional ")} to {who.Them}."),
            // What a spell has charged a weapon with. (A spell that attacks with the weapon in the same events has its own words.)
            CauseKind.Spell when _strike is { } strike && strike.Fighter == lost.By && strike.Target == lost.Fighter && !_events.OfType<SpellCast>().Any(cast => cast.Spell == cause)
                => Hit($"{cause.Name} deals {Damage(lost, named: true, kind: "additional ")} to {who.Them}."),
            _ => Hit($"{cause.Name} deals {Damage(lost, named: true)} to {who.Them}."),
        };
    }

    // What a weapon does beside its strike: more to the one struck, or a part to the others.
    string More(HpLost lost, StrikeLanded strike, Who who) => lost.Fighter == strike.Target
        ? Has<BonusDamageFromArmorPercent>(lost.Cause) is null ? $"{lost.Cause.Name} deals {Damage(lost, named: true, kind: "additional ")} to {who.Them}."
            : $"{lost.Cause.Name} deals {Damage(lost, kind: "additional ")} from Armor."
        : $"{lost.Cause.Name} " + (Has<UnreducibleCleavePercent>(lost.Cause) is not null ? $"echoes {Damage(lost, kind: "unreducible ")}" : $"{(Has<FifthAttackBoost>(lost.Cause) is null ? "splashes" : "echoes")} {Damage(lost)}") + $" to {who.Them}.";

    // HP somebody gives of their own: for Mana, for another's HP, or as a skill's price.
    string Given(HpLost lost, Who who)
    {
        var (hp, cause) = (Hp(lost.Amount), lost.Cause);
        return Next<ManaRestored>(mana => mana.Fighter == lost.Fighter && mana.Cause == cause) is { } mana ? $"{who.Subject} {who.Does("exchange")} {hp} for {Mana(mana.Amount)} with {cause.Name}."
            : Next<HpRestored>(healed => healed.Fighter != lost.Fighter && healed.Cause == cause) is { } healed ? $"{who.Subject} {who.Does("give")} {hp} to heal {Named(healed.Fighter).Them} by {Number(healed.Amount)}."
            : $"{who.Subject} {who.Does("give")} {hp} for {cause.Name}.";
    }

    // HP lost to what lasts on somebody.
    string Suffered(HpLost lost, Who who)
    {
        var (id, cause) = (lost.Fighter, lost.Cause);
        // It is on them, or something in these events took it away.
        var effect = Of(id)?.Effects.Concat(_events.Select(one => one is EffectEnded ended ? ended.Effect : one is EffectCured cured ? cured.Effect : null).OfType<TimedEffect>()).FirstOrDefault(timed => timed.Key == cause.Id && timed.Effect is BattleEffect.Poison or BattleEffect.Status or BattleEffect.DelayedLoss or BattleEffect.Held { Effect: MaxHpPercent { Amount: > 0 } })?.Effect;
        return effect switch
        {
            _ when lost.Shared => $"{cause.Name} passes {Damage(lost, named: true)} on to {who.Them}.",
            BattleEffect.Poison => $"{who.Subject} {who.Does("suffer")} {Damage(lost, kind: "poison ")}.",
            BattleEffect.Status => $"{who.Subject} {who.Does("suffer")} {Damage(lost, named: true)} from {cause.Name}.",
            BattleEffect.DelayedLoss or BattleEffect.Held => $"{who.Subject} {who.Does("lose")} {Hp(lost.Amount)} as {cause.Name} ends{Notes(null, lost)}.",
            _ when lost.By is { } by && by != id && Of(by)?.Effects.Any(timed => timed.Key == cause.Id && timed.Effect is BattleEffect.MeleeRetaliation) == true => $"{cause.Name} turns {Damage(lost, named: true)} back on {who.Them}.",
            _ => $"{who.Subject} {who.Does("lose")} {Hp(lost.Amount)} to {cause.Name}{Notes(null, lost)}.",
        };
    }

    string Burden(BurdenShared shared)
    {
        var (id, amount, _, allies, healing, cause) = shared;
        var what = $"{Number(amount)} {(healing ? "healing" : "damage")}";
        return allies > 0 ? $"{cause.Name} spreads {what} from {Named(id).Them} over {Count(allies, "ally", "allies")}." : $"{cause.Name} takes {what} off {Named(id).Them}; no ally shares it.";
    }

    // Where HP and then Mana come from one thing they are one sentence.
    string Restored(HpRestored restored)
    {
        var (id, amount, cause, _) = restored;
        var (who, hp) = (Named(id), Hp(amount));
        if (Has<DamageLifestealPercent>(cause) is not null)
            return $"{who.Subject} {who.Does("drink")} {hp} through {The(cause.Name)}.";
        if (ItemOf(cause) is { Lifesteal: > 0 })
            return $"{who.Subject} {who.Does("drink")} {hp} through {cause.Name}.";
        if (Has<WeaponLifestealPercent>(cause) is not null)
            return $"{who.Subject} {who.Does("drain")} {hp} through {cause.Name}.";
        if (_events.Take(_at).OfType<EffectEnded>().Any(ended => ended.Fighter == id && ended.Effect.Key == cause.Id && ended.Effect.Effect is BattleEffect.Undying))
            return $"{cause.Name} ends: {who.Them} {who.Does("recover")} {hp}.";
        var mana = _at + 1 < _events.Count && _events[_at + 1] is ManaRestored next && next.Fighter == id && next.Cause == cause ? next : null;
        if (mana is not null)
            _told.Add(_at + 1);
        var all = hp + (mana is null ? "" : " and " + Mana(mana.Amount));
        return Has<KillRestorePercent>(cause) is not null ? $"{cause.Name}: {who.Them} {who.Does("restore")} {all}."
            : $"{who.Subject} {who.Does(Has<LowHpTurnStartHealPercent>(cause) is not null ? "recover" : Has<TurningSeasons>(cause) is not null ? "regain" : "restore")} {all}{By(id, cause)}.";
    }

    // What gave HP or Mana back. Not what the fighter is by itself, nor what an enemy drank, which the old log kept to itself.
    string By(string id, Cause cause) =>
        cause.Kind == CauseKind.Nature || !OfParty(id) && ItemOf(cause) is { Consumable: not null } ? "" : $" with {cause.Name}";

    string LostMana(ManaLost lost)
    {
        var (id, amount, cause, by) = lost;
        var who = Named(id);
        if (HasByClass<LichManaBarrier>(id, cause))
            return $"{who.Whose} {cause.Name} absorbs {Number(amount)} damage with Mana.";
        if (Has<PartyManaDrainOnHitPercent>(cause) is not null)
        {
            Rest<ManaRestored>(mana => mana.Cause == cause);
            return $"{cause.Name} drains {Number(amount)} Mana from {who.Them} and shares it among {(by is null || OfParty(by) ? "the party" : "the enemies")}.";
        }
        // A spell hands the caster's own on, or takes somebody else's for its caster.
        if (by != id && cause.Kind == CauseKind.Spell && Next<ManaRestored>(mana => (by is null ? mana.Fighter != id : mana.Fighter == by) && mana.Cause == cause) is { } gained)
        {
            var to = Named(gained.Fighter);
            return by is null ? $"{who.Subject} {who.Does("give")} {Mana(amount)} to {to.Them}, who {to.Does("gain")} {Number(gained.Amount)}."
                : $"{cause.Name} siphons {Number(amount)} Mana from {who.Them}{(gained.Amount == amount ? "" : $", of which {to.Them} {to.Does("gain")} {Number(gained.Amount)}")}.";
        }
        return by is null || by == id ? $"{who.Subject} {who.Does("lose")} {Mana(amount)} to {cause.Name}." : $"{cause.Name} burns {Number(amount)} Mana from {who.Them}.";
    }

    string LostNextTurn(string id, double amount) => $"{Number(amount)} AP lost on {Named(id).Their} next turn";

    // ---------- What lasts ----------

    (LineKind, string)? Begun(EffectBegan began)
    {
        // Several effects of one source on one fighter are one sentence, the one that says most.
        EffectBegan[] together = [began, .. Rest<EffectBegan>(other => other.Fighter == began.Fighter && other.Effect.Key == began.Effect.Key)];
        var (id, timed) = together.FirstOrDefault(one => one.Effect.Effect is BattleEffect.Poison) ?? together.FirstOrDefault(one => one.Effect.Effect is BattleEffect.TimedBarrier) ?? began;
        var (who, by, key, name) = (Named(id), Named(timed.By ?? id), timed.Key, timed.Name);
        var turns = Turns(together.Max(one => one.Turns));
        var source = key.Split(':');
        switch (source)
        {
            case ["artifact-burn", ..]:
                return Note($"{name} sets {who.Them} burning.");
            case ["artifact-slow", ..]:
                return Note($"{name} slows {who.Them}.");
            case ["artifact-poison", ..]:
                return Note($"{name} poisons {who.Them}.");
            case ["artifact-shred", ..] when timed.Effect is BattleEffect.DefensePercent shred:
                var each = Worn<OnHitArmorShred>(timed.By)?.Effects.OfType<OnHitArmorShred>().First().Amount;
                return Note($"{name} cracks {who.Theirs} Armor{(each is null or 0 ? "" : $" ({Number(Math.Round(Math.Abs(shred.Amount / each.Value)))}×)")}.");
            case ["artifact", .., "warcry"] when timed.Effect is BattleEffect.WeaponDamagePercent power:
                return Note($"{name}: {who.Theirs} weapon power is {Signed(power.Amount)}%{turns}.");
            case ["artifact", .., "rally"] when timed.Effect is BattleEffect.AttributePercent all:
                Rest<EffectBegan>(other => other.Effect.Key == key);
                return Note($"{name}: {by.Them} and every ally gain {Signed(all.Amount)}% to all attributes{turns}.");
            case ["equipment", var item, ..]:
                return Forged(id, timed, _battle.Rules.Items.Get(item)?.Name ?? name, turns);
            // Told by the stance, the season, the trap, the foretelling and the blow that brought it.
            case ["stance" or "wearer-season" or "wraithguard" or "foretelling" or "poison", ..] or ["trap", .., "smoke"]:
                return null;
        }
        return timed.Effect switch
        {
            BattleEffect.Status status => Note($"{who.Subject} {who.Is} {name}{(status.Stacks > 1 ? $" ({status.Stacks}×)" : "")}{turns}."),
            BattleEffect.Held { Effect: HealingDisabled } => Note($"{who.Subject} can't be healed{turns}."),
            BattleEffect.Held { Effect: FleeDisabled } => Note($"{who.Subject} can't flee{turns}."),
            BattleEffect.Held { Effect: SpellcastingDisabled } => Note($"{who.Subject} can't cast spells{turns}."),
            BattleEffect.Held { Effect: DamageImmune } => Note($"No damage reaches {who.Them}{turns}{(together.Any(one => one.Effect.Effect is BattleEffect.Held { Effect: DebuffsWait }) ? $", and {who.Their} debuffs wait" : "")}."),
            BattleEffect.Held { Effect: DebuffsWait } => Note($"{who.Whose} debuffs wait{turns}."),
            BattleEffect.Held { Effect: Untargetable } => Note($"No single-target attack or spell can reach {who.Them}{turns}."),
            BattleEffect.StatusWard { LostTurnsDontCount: true } => Note($"{who.Subject} {who.Is} {name}{turns}."),
            _ when Awaited(timed, who) is { } what => Note($"{name} guards {who.Them} against {what}{(turns.Length == 0 ? "" : " within" + turns[4..])}."),
            BattleEffect.DrawSpells draws => Note($"{name} draws enemy {(draws.Elements is { } its ? $"{All([.. its.Select(BattleTexts.Element)])} " : "")}spells to {who.Them}{turns}."),
            BattleEffect.Link link => Linked(began, link, turns),
            _ when source is [.. var worn, "aftermath"] => Note($"{string.Join(":", worn)} fades and takes its toll on {who.Them}."),
            BattleEffect.Trap => Note($"{by.Subject} {by.Does("place")} {name}{(by == who ? "" : $" around {who.Them}")}."),
            BattleEffect.Poison => Note($"{name} poisons {who.Them}{turns}."),
            BattleEffect.TimedBarrier barrier => Note($"{name} wraps {who.Them} in {A(barrier.Amount, "HP barrier")}."),
            BattleEffect.Charge charge => Note($"{name} charges {who.Theirs} weapon{(charge.Left is { } left ? $" for {Count(left, "attack", "attacks")}{(turns.Length > 0 ? " within" + turns[4..] : "")}" : turns)}."),
            BattleEffect.NextSpell => Note($"{name} waits for {who.Theirs} next spell."),
            BattleEffect.Trigger { Harms: true } => Note($"{name} takes hold of {who.Them}{turns}."),
            BattleEffect.Stun { As: { } how } => Note(how switch
            {
                SpellPart.Hold.Stone => $"{name} turns {who.Them} to stone{turns}.",
                SpellPart.Hold.Ice => $"{name} encloses {who.Them} in ice{turns}.",
                SpellPart.Hold.Asleep => $"{name} puts {who.Them} to sleep{turns}.",
                _ => $"{name} holds {who.Them} fast{turns}.",
            }),
            BattleEffect.Cowering => Note($"{who.Subject} {who.Does("cower")}{turns} and can't attack or cast spells."),
            // Told by the hold it came with.
            BattleEffect.Rest => null,
            BattleEffect.Stun => Note(FromClass(timed) is { } stunner ? $"{who.Subject} {who.Is} stunned by {stunner.Name}." : $"{StunnedBy(timed)} stuns {who.Them}."),
            BattleEffect.Duel => Duel(timed, who),
            BattleEffect.Guarded => Note($"{by.Subject} {by.Does("guard")} {who.Them} with {name}."),
            BattleEffect.Mark => Note($"{by.Subject} {by.Does("mark")} {who.Them} with {name}."),
            BattleEffect.Foretold foretold => Note($"{by.Subject} {by.Does("foretell")} that {who.Them} will {Action(foretold.Action).Will}."),
            _ when FromClass(timed) is not null => OfClass(began, turns),
            _ => Note($"{who.Subject} {who.Does("gain")} {name}{turns}."),
        };
    }

    // What a guard waits for, which ends it as its turns do; none: it is no such guard.
    static string? Awaited(TimedEffect timed, Who who) => timed.Effect switch
    {
        BattleEffect.SpellGuard => "the next enemy spell",
        BattleEffect.Held { Hits: var spells, Effect: IncomingAttackDamagePercent { Amount: < 0, AttackKinds: ["spell"] } } when spells is { } count => count == 1 ? "the next enemy spell" : $"the next {count} enemy spells",
        BattleEffect.HitGuard { OverMaxHpPercent: var share } => share > 0 ? $"the next hit of more than {Number(share)}% of {who.Their} maximum HP" : "the next hit",
        BattleEffect.DebuffGuard => "the next debuff",
        BattleEffect.DeathGuard => "the next defeat",
        BattleEffect.Images images => images.Left == 1 ? "the next attack or spell aimed at " + (who.You ? "you" : "them") : $"the next {images.Left} attacks or spells aimed at " + (who.You ? "you" : "them"),
        _ => null,
    };

    // A link says who shares what. Several who are linked with each other are one sentence.
    (LineKind, string)? Linked(EffectBegan began, BattleEffect.Link link, string turns)
    {
        var (who, name) = (Named(began.Fighter), began.Effect.Name);
        var what = $"{Number(link.Percent)}% of the {(link.Elements is { } its ? $"{All([.. its.Select(BattleTexts.Element)])} " : "")}damage";
        if (link.Linked)
        {
            var all = Named([began.Fighter, .. Rest<EffectBegan>(other => other.Effect.Key == began.Effect.Key && other.Effect.Effect is BattleEffect.Link).Select(other => other.Fighter)]);
            return Note($"{name} links {all.Them}{turns}: {what} one of them takes is dealt to the others too.");
        }
        return Note($"{name} {(link.Moves ? "moves" : "passes")} {what} {who.Them} {who.Does("take")} {(link.Moves ? "" : "on ")}to {(link.Onto is { } id ? Named(id).Them : OfParty(began.Fighter) ? "every ally" : "every other enemy")}{turns}.");
    }

    // What a passive gives comes with every blow, or stands from the beginning: its icon says it. A skill's effect is one sentence for all
    // whom it reaches.
    (LineKind, string)? OfClass(EffectBegan began, string turns)
    {
        if (FromClass(began.Effect) is not { Skill: true })
            return null;
        var reached = Named([.. Rest<EffectBegan>(other => other.Effect.Key == began.Effect.Key && other.Turns == began.Turns).Select(other => other.Fighter).Prepend(began.Fighter).Distinct()]);
        return Note($"{reached.Subject} {reached.Does("gain")} {began.Effect.Name}{turns}.");
    }

    /// <summary>The skill or passive of whoever put it there that an effect comes from; none: it is of something else.</summary>
    (string Name, bool Skill)? FromClass(TimedEffect timed)
    {
        bool IsOf(string source) => timed.Key == source || timed.Key.StartsWith(source + ":", StringComparison.Ordinal);
        // A skill's id may begin with its passive's: the class's own.
        return Of(timed.By)?.Classes.Kit is not { } kit ? null
            : kit.Skills.FirstOrDefault(skill => IsOf(skill.Id)) is { } skill ? (skill.Name, true)
            : kit.Passives.FirstOrDefault(passive => IsOf(passive.Id)) is { } passive ? (passive.Name, false) : null;
    }

    // What a weapon or a piece of armour put on somebody.
    (LineKind, string)? Forged(string id, TimedEffect timed, string item, string turns)
    {
        var who = Named(id);
        switch (timed.Effect)
        {
            case BattleEffect.Stun:
                return Note($"{item} stuns {who.Them}.");
            case BattleEffect.DefensePercent broken:
                return Note($"{item} breaks {Number(Math.Abs(broken.Amount))}% of {who.Theirs} Armor{(_strike is { Critical: true } ? " (critical)" : "")}{turns}.");
            case BattleEffect.WeaponDamageTakenPercent:
                return Note($"{who.Subject} {who.Is} marked by {item}{turns}.");
            case BattleEffect.SpellCostPercent cost:
                string[] marked = [id, .. Rest<EffectBegan>(other => other.Effect.Key == timed.Key).Select(other => other.Fighter)];
                return Note($"{item} marks {Named(marked).Them}: spells cost {Number(Math.Abs(cost.Amount))}% more Mana.");
            case BattleEffect.AttributePercent slowed when timed.Key.EndsWith(":avalanche", StringComparison.Ordinal):
                Rest<EffectBegan>(other => other.Effect.Key == timed.Key);
                return Note($"{item} comes down: {Everybody(id, "lose")} {Number(Math.Abs(slowed.Amount))}% Speed{turns}.");
            // What it gives its bearer shows on them.
            default:
                return null;
        }
    }

    /// <summary>"every enemy loses", or "you and every ally lose": the whole side of one of them.</summary>
    string Everybody(string one, string verb) => OfParty(one) ? $"you and every ally {verb}" : $"every enemy {verb}s";

    // The way somebody is held who can't act.
    static string Hold(string? how) => how switch
    {
        SpellPart.Hold.Stone => "stone",
        SpellPart.Hold.Ice => "enclosed in ice",
        SpellPart.Hold.Asleep => "asleep",
        SpellPart.Hold.Held => "held fast",
        SpellPart.Hold.Cowering => "frightened",
        _ => "stunned",
    };

    // What stuns, whose effect is only called "Stunned".
    string StunnedBy(TimedEffect timed) => timed.Key.Split(':') switch
    {
        ["item", var item, ..] => _battle.Rules.Items.Get(item)?.Name,
        ["artifact-stun", ..] => Worn<OnHitStunChance>(timed.By)?.Name,
        _ => null,
    } ?? timed.Name;

    // A duel is on both: one sentence.
    (LineKind, string)? Duel(TimedEffect timed, Who who)
    {
        Rest<EffectBegan>(other => other.Effect.Key == timed.Key);
        var partner = Named(((BattleEffect.Duel)timed.Effect).Partner);
        return Note($"{who.Subject} {who.Does("challenge")} {partner.Them} to a protected duel.");
    }

    (LineKind, string)? Cured(EffectCured cured)
    {
        // What a reaction ends is in its own line.
        if (cured.Cause.Kind == CauseKind.Reaction)
            return null;
        TimedEffect[] all = [cured.Effect, .. Rest<EffectCured>(other => other.Fighter == cured.Fighter && other.Cause == cured.Cause).Select(other => other.Effect)];
        return Note($"{cured.Cause.Name} {(Has<TurnStartCleanseChance>(cured.Cause) is null ? "removes" : "washes")} {All([.. all.Select(effect => effect.Name).Distinct()])} from {Named(cured.Fighter).Them}.");
    }

    string Refused(EffectRefused refused)
    {
        var (id, effect, cause) = refused;
        Rest<EffectRefused>(other => other.Fighter == id && other.Cause == cause && other.Effect.Key == effect.Key);
        var who = Named(id);
        return effect.Effect switch
        {
            BattleEffect.Stun { As: not null } => $"{who.Subject} {who.Does("resist")} {cause.Name}.",
            BattleEffect.Stun => $"{who.Subject} {who.Does("resist")} the stun from {cause.Name}.",
            BattleEffect.Status => $"{who.Subject} can't be {effect.Name}.",
            _ => $"{who.Subject} {who.Does("shrug")} off {cause.Name}.",
        };
    }

    // ---------- What is used ----------

    // A throw has a line; what an item does tells the rest. One that did nothing says so.
    (LineKind, string)? Used(ItemUsed used)
    {
        var (who, item) = (Named(used.Fighter), used.Item);
        if (ItemOf(item)?.Consumable?.Use == ItemConsumable.Poison)
            return Note($"{who.Subject} {who.Does("throw")} {item.Name} {(used.Target is { } target ? $"at {Named(target).Them}" : "among the enemies")}.");
        return _events.Skip(_at + 1).Any(one => !Begins(one)) ? null : Note($"{who.Subject} {who.Does("use")} {item.Name} to no effect.");
    }

    string Answered(Who who, Reaction answer)
    {
        Next<ManaLost>(mana => mana.Fighter == answer.Fighter && mana.Cause == answer.Item);
        var lost = Next<HpLost>(lost => lost.Fighter == answer.Attacker && lost.Cause == answer.Item) ?? new(answer.Attacker, 0, 0, answer.Element, answer.Item, answer.Fighter);
        return $"{who.Subject} {who.Does("spend")} {Number(answer.ManaCost)} Mana on {answer.Item.Name}, returning {Damage(lost, named: true)} to {Named(answer.Attacker).Them}.";
    }

    (LineKind, string)? Sprung(TrapSprung sprung)
    {
        var (id, attacker, kind, cause) = sprung;
        var (owner, struck) = (Named(id), Named(attacker));
        string Bite() => $"deals {Damage(Next<HpLost>(lost => lost.Fighter == attacker && lost.Cause == cause))}";
        // Whether what the trap puts on the attacker took hold.
        EffectBegan? Holds() => Next<EffectBegan>(began => began.Fighter == attacker && began.Effect.Key.StartsWith("trap:", StringComparison.Ordinal));
        bool Refuses() => Next<EffectRefused>(refused => refused.Fighter == attacker && refused.Cause == cause) is not null;
        switch (kind)
        {
            case TrapKind.Spring or TrapKind.Sentry:
                return Hit($"{cause.Name} triggers against {struck.Them} and {Bite()}.");
            case TrapKind.SpellRune:
                return Hit($"{cause.Name} prevents {Number(Next<DamageSoftened>(softened => softened.Cause == cause)?.Amount ?? 0)} damage and {Bite()} to {struck.Them}.");
            case TrapKind.Tripwire:
                return Next<LossAwaits>(loss => loss.Cause == cause) is { } trip ? Note($"{cause.Name} trips {struck.Them}: {LostNextTurn(attacker, trip.Amount)}.") : null;
            case TrapKind.WeightedNet:
                return Note(Refuses() ? $"{struck.Subject} {struck.Does("tear")} free of {cause.Name}." : $"{cause.Name} entangles {struck.Them}{(Holds() is { } net ? $": stunned{Turns(net.Turns)}" : "")}.");
            case TrapKind.FrostGlyph:
                return Note(!Refuses() && Holds() is { Effect.Effect: BattleEffect.AttributePercent slowed } frost ? $"{cause.Name} freezes {struck.Them}: Speed {Signed(slowed.Amount)}%{Turns(frost.Turns)}."
                    : $"{struck.Subject} {struck.Does("shrug")} off {cause.Name}.");
            case TrapKind.Smoke:
                var covered = Rest<EffectBegan>(began => began.Effect.Key == $"trap:{id}:smoke");
                var inside = Named([.. covered.Select(one => one.Fighter)]);
                return Note($"{cause.Name} bursts around {owner.Them}: {inside.Them} {inside.Does("gain")} "
                    + $"{Signed(covered.Select(one => one.Effect.Effect).OfType<BattleEffect.DefensePercent>().FirstOrDefault()?.Amount ?? 0)}% Evasion until {owner.Theirs} next turn.");
            default:
                var losses = Rest<LossAwaits>(loss => loss.Cause == cause);
                return Note($"{cause.Name} collapses: {Everybody(attacker, "lose")} {Number(losses.FirstOrDefault()?.Amount ?? 0)} AP on their next turn.");
        }
    }

    string Called(string id, Who summoner, Cause cause)
    {
        var called = Of(id);
        return called?.CalledAs == Battle.StandardId ? $"{summoner.Subject} {summoner.Does("raise")} a vulnerable {called.Name} ({Number(called.MaxHp ?? 0)} HP)."
            : $"{summoner.Subject} {summoner.Does("summon")} {Named(id).Them}{Turns(called?.Traits.StaysTurns)} with {cause.Name}.";
    }

    string Activated(SkillUsed used)
    {
        var (id, _, skill, _) = used;
        double? mana = Next<ManaLost>(lost => lost.Fighter == id && lost.By == id && lost.Cause == skill)?.Amount, points = SkillOf(id, skill)?.ActionPoints;
        string[] price = [.. new[] { mana is { } spent ? $"{Number(spent)} Mana" : null, points is { } paid ? $"{Number(paid)} AP" : null }.OfType<string>()];
        return $"{Named(id).Subject} {Named(id).Does("activate")} {skill.Name}{(price.Length > 0 ? $" ({string.Join(", ", price)})" : "")}.";
    }

    // Its price is told with it; an enemy's only as far as anybody sees.
    string Spoken(SpellCast cast)
    {
        var (id, spell, who) = (cast.Fighter, cast.Spell, Named(cast.Fighter));
        var (mana, hp) = (Next<ManaLost>(lost => lost.Fighter == id && lost.By == id && lost.Cause == spell), Next<HpLost>(lost => lost.Fighter == id && lost.By == id && lost.Cause == spell && lost.Element is null));
        if (!OfParty(id))
            return $"{who.Subject} {who.Does("cast")} a spell.";
        string[] price = [.. new[] { mana is null ? null : Mana(mana.Amount), hp is null ? null : Hp(hp.Amount), $"{Number(cast.Cost)} AP" }.OfType<string>()];
        return $"{who.Subject} {who.Does("cast")} {spell.Name} ({string.Join(", ", price)}).";
    }

    // Whoever struck or used a skill last did it; a helpful effect that goes without either goes by what took it.
    string Unravelled(EffectDispelled dispelled)
    {
        var (id, effect, cause) = dispelled;
        if (Gained(dispelled) is { Count: > 0 } gained)
        {
            var (thief, turns) = (Named(dispelled.StolenBy!), Turns(gained.Max(began => began.Turns)));
            return $"{cause.Name} steals {Named(id).Theirs} {effect.Name}: {thief.Them} {thief.Has} it{(turns.Length == 0 ? " now" : turns)}.";
        }
        var by = _events.Take(_at).Select(one => one is StrikeLanded strike ? strike.Fighter : one is SkillUsed used ? used.Fighter : null).LastOrDefault(one => one is not null);
        return $"{(by is null ? $"{cause.Name} unravels" : $"{Named(by).Subject} {Named(by).Does("unravel")}")} {Named(id).Theirs} {effect.Name}.";
    }

    // What a thief has of what was taken: each began for them right after it ended. Several effects of one source that somebody loses are one sentence.
    List<EffectBegan> Gained(EffectDispelled dispelled)
    {
        var gained = new List<EffectBegan>();
        for (var i = _at + 1; i < _events.Count; i++)
        {
            if (_events[i] is EffectBegan began && began.Fighter == dispelled.StolenBy && began.Effect.Key == dispelled.Effect.Key)
                gained.Add(began);
            else if (_events[i] is not EffectDispelled other || other.Fighter != dispelled.Fighter || other.StolenBy != dispelled.StolenBy || other.Effect.Key != dispelled.Effect.Key)
                break;
            _told.Add(i);
        }
        return gained;
    }

    // ---------- What is foreseen ----------

    // What one can do in a turn: what they "will" do, and what it is called.
    static (string Will, string It) Action(string action) => action switch
    {
        ActionRestriction.Attack => ("attack", "attack"),
        ActionRestriction.Spell => ("cast a spell", "spell"),
        ActionRestriction.Skill => ("use a skill", "skill"),
        ActionRestriction.Item => ("use an item", "item"),
        ActionRestriction.Meditate => ("meditate", "meditation"),
        ActionRestriction.Guard or ActionRestriction.Evade or Battle.Defend => ("defend", "defense"),
        _ => (action, action),
    };

    string Foretold(ForetellingTold told)
    {
        var (teller, id, action, right, cause) = told;
        var who = Named(teller);
        var defense = Rest<EffectBegan>(began => began.Fighter == teller && began.Effect.Key == "foretelling").Select(began => began.Effect.Effect).OfType<BattleEffect.DefensePercent>().FirstOrDefault()?.Amount ?? 0;
        var gain = defense == 0 ? "" : $" and {who.Does(defense > 0 ? "gain" : "lose")} {Number(Math.Abs(defense))}% Armor and Evasion";
        return right ? $"{who.Subject} correctly foretold {Named(id).Theirs} {Action(action).It}{gain}." : $"{who.Subject} incorrectly foretold what {Named(id).Them} would do{gain}.";
    }

    string Intent(IntentRead read)
    {
        var at = read.Target is { } target ? target == read.Fighter ? "" : $" on {Named(target).Them}" : "";
        return read.Kind switch
        {
            ChoiceKind.Attack => "an attack" + at,
            ChoiceKind.Item => (read.Name is { } item ? _battle.Rules.Items.Get(item)?.Name : null) is { } used ? used + at : "an item" + at,
            ChoiceKind.Skill => (read.Name is { } skill ? Of(read.Fighter)?.Classes.Kit.Skill(skill)?.Name : null) is { } known ? known + at : "a skill" + at,
            ChoiceKind.Spell => "a spell" + at,
            ChoiceKind.Meditate => "Meditate",
            ChoiceKind.Stance => read.Name ?? "a stance",
            _ => $"the end of {Named(read.Fighter).Their} turn",
        };
    }
}
