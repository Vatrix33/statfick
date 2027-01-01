using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;
using Statventure.Game.Figures;
using Statventure.Game.Screens.Battle;

namespace Statventure.Game.Tests;

// What else a battle shows (GM5 step D2): blows by weapon, shots and flasks, stances, a flight, traps, masterworks, a Sparkling enemy.
public partial class BattleLooksFilms
{
    const string Sword30 = BattleScenes.Sword;

    /// <summary>The battle anew: the hero with <paramref name="weapon"/> (none: bare hands) and <paramref name="armor"/>, against an enemy.</summary>
    static void Arm(StagedBattle b, string? weapon = Sword30, string? armor = null, string? enemy = null, FighterTraits? traits = null, int companions = 0, int enemies = 1)
    {
        b.S.Session.LeaveBattle();
        b.S.Session.Change(save =>
        {
            var hero = b.S.Hero(weapon: weapon ?? Sword30);
            var gear = hero.Gear!;
            string body = armor ?? BattleScenes.Plate;
            return save with { Hero = hero with { Gear = gear with { Items = [.. gear.Items, body], Equipment = gear.Equipment with { PrimaryHand = weapon, Armor = body } } } };
        });
        var allies = new[] { b.S.Mira(), b.S.Torvald };
        var foes = enemy is null ? Enumerable.Range(1, enemies).Select(i => BattleScenes.Enemy(i, i == 1 ? "Bandit Captain" : $"Bandit {i}", 15, 47, 44, 34, traits)).ToArray()
            : [.. TestEnemies.Fighters(TestEnemies.All.Single(one => one.Name == enemy), 1, b.S.Rules.Items, new Random.GameRandom(1).Next)];
        b.S.Fight([.. allies.Take(companions), .. foes]);
    }

    static Weapon Held(StagedBattle b, string fighter) => b.S.Battle.LoadoutOf(b.S.Battle.Find(fighter)!).Primary;

    /// <summary>A blow with what is in the hand, and what comes of it.</summary>
    static BattleEvent[] Struck(StagedBattle b, string by, string whom, double amount, bool critical = false, bool guarded = false, params BattleEvent[] then)
    {
        var weapon = Held(b, by);
        ElementScenes.Hurt(b.S.Battle.Find(whom)!, b.S.Battle.Find(whom)!.Sheet.Hp - amount);
        return [new AttackBegan(by, whom, 3), new StrikeLanded(by, whom, weapon, false, critical) { Guarded = guarded }, new HpLost(whom, amount, 0, null, CauseOf(weapon), by), .. then];
    }

    static Cause CauseOf(Weapon weapon) => weapon.Item is { } item ? new(CauseKind.Item, item.Id, item.Name) : new(CauseKind.Nature, "x", "Fists");

    static BattleEvent[] Missed(StagedBattle b, string by, string whom) => [new AttackBegan(by, whom, 3), new StrikeMissed(by, whom, Held(b, by), false)];

    static HpLost Hurts(StagedBattle b, string whom, double amount, Cause cause, string by, string? element = null)
    {
        ElementScenes.Hurt(b.S.Battle.Find(whom)!, b.S.Battle.Find(whom)!.Sheet.Hp - amount);
        return new(whom, amount, 0, element, cause, by);
    }

    static TimedEffect Laid(TrapKind kind) => new($"trap:{kind}", kind.ToString(), new BattleEffect.Trap(kind, 1));

    /// <summary>The hero lays a trap.</summary>
    static void Lay(StagedBattle b, TrapKind kind)
    {
        b.S.Battle.Find("player")!.Effects = [Laid(kind)];
        Report(b, new ItemUsed("player", null, new(CauseKind.Item, "consumable-trap", kind.ToString()), 3), new EffectBegan("player", Laid(kind)));
    }

    /// <summary>The enemy sets it off, and what the rules report then (Battle.Traps.cs).</summary>
    static void SetOff(StagedBattle b, TrapKind kind)
    {
        var (hero, foe, laid) = (b.S.Battle.Find("player")!, b.S.Battle.Find("enemy-1")!, Laid(kind));
        var cause = new Cause(CauseKind.Effect, laid.Key, laid.Name);
        hero.Effects = [];
        var sprung = new TrapSprung("player", "enemy-1", kind, cause);
        TimedEffect On(string key, BattleEffect effect) => new($"trap:player:{key}", kind.ToString(), effect) { By = "player" };
        BattleEvent[] then = kind switch
        {
            TrapKind.Spring or TrapKind.Sentry => [sprung, Hurts(b, "enemy-1", 38, cause, "player")],
            TrapKind.Tripwire => [sprung, new LossAwaits("enemy-1", 2, ActionPointLoss.Traps, cause)],
            TrapKind.WeightedNet => [sprung, new EffectBegan("enemy-1", On("net-stun", new BattleEffect.Stun()))],
            TrapKind.Smoke => [sprung, .. b.S.Battle.Fighters.Where(one => one.Side == BattleSide.Party).Select(one => new EffectBegan(one.Id, On("smoke", new BattleEffect.DefensePercent("evasion", 20))))],
            TrapKind.GravityWell => [sprung, .. b.S.Battle.Fighters.Where(one => one.Side == BattleSide.Enemies).Select(one => new LossAwaits(one.Id, 1, ActionPointLoss.Traps, cause))],
            _ => [],
        };
        if (kind == TrapKind.WeightedNet)
            foe.Effects = [On("net-stun", new BattleEffect.Stun())];
        if (kind is TrapKind.SpellRune or TrapKind.FrostGlyph)
        {
            // An enemy's spell strikes the hero (spells come with GM7: no beat of their own yet).
            var spell = new Cause(CauseKind.Item, "spell", "Spell");
            Report(b, kind == TrapKind.SpellRune ? [sprung, new DamageSoftened("player", 30, cause), Hurts(b, "enemy-1", 30, cause, "player"), Hurts(b, "player", 24, spell, "enemy-1")]
                : [Hurts(b, "player", 24, spell, "enemy-1"), sprung, new EffectBegan("enemy-1", On("frost-glyph", new BattleEffect.AttributePercent("speed", -30)))]);
            return;
        }
        Report(b, Struck(b, "enemy-1", "player", 24, then: then));
    }

    static readonly (string Name, string? Weapon)[] Arms =
    [
        ("sword", Sword30), ("rapier", "weapon-forged-rapier-1-abbla-rtiro-rtoak-s0"), ("mace", "weapon-forged-mace-1-dwiro-dwste-rtoak-s0"), ("fist", null),
        ("bow", "weapon-forged-longbow-1-bboak-elste-hmelv-s0"), ("crossbow", "weapon-forged-crossbow-1-bbpin-rtiro-rtwoo-s0"),
    ];

    static readonly (string Name, string Weapon, Func<StagedBattle, BattleEvent[]>? Then)[] Masters =
    [
        ("anvil-hammer", "weapon-masterwork-anvil-hammer-1-hfmyt-bbmyt-hmmyt-s0", b => [Hurts(b, "enemy-1", 12, CauseOf(Held(b, "player")), "player")]),
        ("giantslayer", "weapon-masterwork-giantslayer-1-rtmyt-hfdws-hmque-s0", null),
        ("stunted-sword", "weapon-masterwork-stunted-sword-1-olmyt-bbque-dwmyt-s0", null),
        ("keening", "weapon-masterwork-keening-1-elmyt-abbla-hfrei-s0", b => [Hurts(b, "enemy-2", 18, CauseOf(Held(b, "player")), "player"), Hurts(b, "enemy-3", 18, CauseOf(Held(b, "player")), "player")]),
        ("sunder", "weapon-masterwork-sunder-1-hfmyt-abrei-hfque-s0", b => [new ManaLost("enemy-1", 9, CauseOf(Held(b, "player")), "player"), new ManaRestored("player", 9, CauseOf(Held(b, "player")))]),
        ("jackhammer", "weapon-masterwork-jackhammer-1-elmyt-abbla-abfou-s0", b => [Hurts(b, "enemy-2", 5, CauseOf(Held(b, "player")), "player"), Hurts(b, "enemy-3", 5, CauseOf(Held(b, "player")), "player")]),
        ("heartless-enricher", "weapon-masterwork-heartless-enricher-1-abmyt-abnul-elque-s0", null),
        ("bloody-mary", "weapon-masterwork-bloody-mary-1-bbmyt-abrei-rtrei-s0", null),
        ("golden-apex", "weapon-masterwork-golden-apex-1-imdia3-ctlif-imwht", null),
        ("claw-of-beowulf", "weapon-masterwork-claw-of-beowulf-1-bbmyt-bbste-hmmyt-s0", b => [new EffectBegan("enemy-1", new($"equipment:{Held(b, "player").Item!.Id}:mark", "Beowulf's Mark", new BattleEffect.WeaponDamageTakenPercent(20)) { By = "player" })]),
        ("others", "weapon-masterwork-winged-hussar-1-rtexi-bbste-hfque-s0", null),
    ];

    [Fact]
    public void Acts()
    {
        if (Environment.GetEnvironmentVariable("STATVENTURE_BATTLE_LOOKS") is not { Length: > 0 } folder || Environment.GetEnvironmentVariable("STATVENTURE_BATTLE_LOOKS_ONLY") is null or "costs")
            return;
        using var studio = new Studio(gpu.Device, folder);
        var two = new Cut(215, 130, 540, 380);
        var left = new Cut(115, 110, 640, 420);
        var all = new Cut(150, 100, 700, 450);

        foreach (var (name, weapon) in Arms)
        {
            var shot = name is "bow" or "crossbow";
            void Is(StagedBattle b) => Arm(b, weapon);
            studio.Sample($"h-{name}", .1, shot ? 1.9 : 1.7, 3, .1, two, Is, (.1, b => Report(b, Struck(b, "player", "enemy-1", 46))));
            studio.Sample($"k-{name}", .1, shot ? 2.1 : 1.9, 3, .12, two, Is, (.1, b => Report(b, Struck(b, "player", "enemy-1", 118, critical: true))));
            studio.Sample($"m-{name}", .1, shot ? 1.9 : 1.7, 3, .08, two, Is, (.1, b => Report(b, Missed(b, "player", "enemy-1"))));
        }
        void Wolf(StagedBattle b) => Arm(b, enemy: "Adult Wolf");
        studio.Sample("h-claws", .1, 1.7, 3, .1, left, Wolf, (.1, b => Report(b, Struck(b, "enemy-1", "player", 33))));
        studio.Sample("k-claws", .1, 1.9, 3, .12, left, Wolf, (.1, b => Report(b, Struck(b, "enemy-1", "player", 71, critical: true))));

        // A flask at one, and one for everybody.
        void Throw(StagedBattle b, string item, string? target)
        {
            var hit = target is null ? b.S.Battle.Fighters.Where(one => one.Side == BattleSide.Enemies).Select(one => one.Id).ToList() : [target];
            var poison = new TimedEffect($"item:{item}", "Poison", new BattleEffect.Poison(0, 4)) { By = "player" };
            Report(b, [new ItemUsed("player", target, new(CauseKind.Item, item, "Flask"), 3), .. hit.Select(one => new EffectBegan(one, poison))]);
        }
        studio.Sample("f-flask", .1, 2, 3, .2, two, b => Arm(b), (.1, b => Throw(b, BattleScenes.Viper, "enemy-1")));
        studio.Sample("f-bomb", .1, 2, 3, .2, all, b => Arm(b, enemies: 3), (.1, b => Throw(b, "consumable-plague-bomb", null)));

        var net = new TimedEffect("trap:player:net-stun", "Weighted Net", new BattleEffect.Stun()) { By = "player" };
        // Stances, meditation, a flight.
        void Take(StagedBattle b, string who, Stance stance)
        {
            b.S.Battle.Find(who)!.Effects = [new("stance", stance.ToString(), new BattleEffect.Stanced(stance)) { Ends = 9 }];
            Report(b, new StanceTaken(who, stance, 1));
        }
        studio.Sample("a-guard", .1, 1.6, 3, .1, left, b => Arm(b), (.1, b => Take(b, "player", Stance.Guard)));
        studio.Sample("a-guarded", .1, 1.9, 3, .1, two, b => { Arm(b); Take(b, "enemy-1", Stance.Guard); }, (.1, b => Report(b, Struck(b, "player", "enemy-1", 14, guarded: true))));
        studio.Sample("a-evade", .1, 1.6, 3, -.1, left, b => Arm(b), (.1, b => Take(b, "player", Stance.Evade)));
        studio.Sample("a-evaded", .1, 1.9, 3, .1, two, b => { Arm(b); Take(b, "enemy-1", Stance.Evade); }, (.1, b => Report(b, Missed(b, "player", "enemy-1"))));
        studio.Sample("a-evader-hit", .1, 1.9, 3, .1, two, b => { Arm(b); Take(b, "enemy-1", Stance.Evade); }, (.1, b => Report(b, Struck(b, "player", "enemy-1", 46))));
        studio.Sample("a-meditate", .1, 1.9, 3, -.1, left, b => Arm(b), (.1, b => Report(b, new Meditated("player", 0), new ManaRestored("player", 34, new(CauseKind.Nature, "player", "Meditation")))));
        studio.Sample("a-flees", .1, 1.5, 3, -.3, new Cut(20, 100, 700, 450), b => Arm(b, companions: 2), (.1, b => Report(b, new EscapeTried("player", 60, true, 0))));
        // An evade, a flight and a guard right after a blow of one's own (GM5-195, GM5-197), an evade after a critical hit, also of one who evaded before: all begin once they are back, or
        // over it. Whoever is stunned runs with the others (GM5-196), and in their own turn they evade as ever and are dazed after it (GM5-200).
        studio.Sample("a-evade-after-blow", .7, 2, 3, -.1, new Cut(20, 130, 735, 380), b => Arm(b), (.1, b => { Report(b, Struck(b, "player", "enemy-1", 46)); Take(b, "player", Stance.Evade); }));
        studio.Sample("a-guard-after-blow", .7, 2.1, 3, -.1, two, b => Arm(b), (.1, b => { Report(b, Struck(b, "player", "enemy-1", 46)); Take(b, "player", Stance.Guard); }));
        studio.Sample("a-evade-after-critical", .7, 2.1, 3, -.1, left, b => Arm(b), (.1, b => { Report(b, [.. Struck(b, "enemy-1", "player", 24, critical: true), new TurnBegan("player", 5)]); Take(b, "player", Stance.Evade); }));
        studio.Sample("a-evade-again-after-critical", .7, 2.6, 3, -.1, new Cut(20, 130, 735, 380), b => { Arm(b); Take(b, "player", Stance.Evade); }, (.1, b => { Report(b, [.. Struck(b, "enemy-1", "player", 24, critical: true), new TurnBegan("player", 5)]); Take(b, "player", Stance.Evade); }));
        studio.Sample("a-net-in-ones-turn", .5, 2.9, 3, -.1, new Cut(20, 130, 735, 380), b => Arm(b), (.1, b =>
        {
            Report(b, Struck(b, "player", "enemy-1", 46, then: [new EffectBegan("player", new("trap:enemy-1:net-stun", "Weighted Net", new BattleEffect.Stun()) { By = "enemy-1" })]));
            Take(b, "player", Stance.Evade);
            Report(b, new TurnEnded("player"), new TurnBegan("enemy-1", 5), new Meditated("enemy-1", 0));
        }));
        studio.Sample("a-flees-after-blow", .7, 2.4, 3, -.3, new Cut(20, 100, 700, 450), b => Arm(b, companions: 1), (.1, b => Report(b, [.. Struck(b, "player", "enemy-1", 46), new EscapeTried("player", 60, true, 0)])));
        foreach (var (name, stuns) in new[] { ("net", net), ("frozen", new("status:frozen", "Frozen", new BattleEffect.Status("frozen", BattleElementsRecordTests.Game.Statuses["frozen"], 1, 1, 0, [new BattleEffect.Stun()]))) })
            studio.Sample($"a-flees-{name}", .1, 1.5, 3, -.3, new Cut(20, 100, 700, 450), b =>
            {
                Arm(b, companions: 2);
                b.S.Battle.Fighters.First(one => one.Side == BattleSide.Party && one.Id != "player").Effects = [stuns with { Ends = 99 }];
                Report(b);
            }, (.1, b =>
            {
                // (Over, a battle takes everything off everybody.)
                foreach (var one in b.S.Battle.Fighters)
                    one.Effects = [];
                Report(b, new EscapeTried("player", 60, true, 0));
            }));
        studio.Sample("a-stumbles", .1, 1.4, 3, 0, left, b => Arm(b), (.1, b => Report(b, new EscapeTried("player", 60, false, 0))));

        foreach (var kind in Enum.GetValues<TrapKind>())
        {
            var many = kind is TrapKind.Smoke or TrapKind.GravityWell;
            studio.Sample($"t-{kind}".ToLowerInvariant(), .3, 4.4, 3, .25, many ? all : left, b => Arm(b, companions: many ? 1 : 0, enemies: many ? 3 : 1), (.1, b => Lay(b, kind)), (1.7, b => SetOff(b, kind)));
        }

        foreach (var (name, weapon, then) in Masters)
            studio.Sample($"w-{name}", .1, 1.9, 3, .18, name is "keening" or "jackhammer" ? all : two, b => Arm(b, weapon, enemies: name is "keening" or "jackhammer" ? 3 : 1),
                (.1, b => Report(b, Struck(b, "player", "enemy-1", 46, then: then?.Invoke(b) ?? []))));
        const string Trident = "weapon-masterwork-royal-trident-1-hmmyt-ababy-dwman-s0", Rebuke = "weapon-masterwork-hellish-rebuke-1-hmrub3-dwsta-hmred",
            Cycle = "armor-masterwork-seventh-cycle-1-hmmyt-abmyt-dwwyv-s0", Godforged = "armor-masterwork-godforged-plate-1-hfmyt-absth-ctmyt-s0";
        studio.Sample("w-royal-trident", .1, 2.1, 3, .3, left, b => Arm(b, Trident), (.1, b => Report(b, Struck(b, "enemy-1", "player", 24, then: new EffectBegan("player", new($"equipment:{Trident}:damage-buff", "Royal Trident", new BattleEffect.AttributePercent(null, 5)) { By = "player" })))));
        studio.Sample("w-hellish-rebuke", .1, 2.1, 3, .25, left, b => Arm(b, Rebuke), (.1, b =>
        {
            var cause = new Cause(CauseKind.Item, Rebuke, "Hellish Rebuke");
            Report(b, Struck(b, "enemy-1", "player", 24, then: [new Reacted(new("player", "enemy-1", cause, 24, 5, "fire", 50)), new ManaLost("player", 50, cause, "player"), Hurts(b, "enemy-1", 31, cause, "player", "fire")]));
        }));
        studio.Sample("w-seventh-cycle", .1, 3.6, 3, .2, left, b => Arm(b, armor: Cycle), (.1, b => Report(b, Struck(b, "enemy-1", "player", 24, then: new Charged("player", 7, 7, new(CauseKind.Item, Cycle, "Seventh Cycle"))))),
            (1.7, b => Report(b, [new AttackBegan("player", "enemy-1", 3), new PowerReleased("player", 200, new(CauseKind.Item, Cycle, "Seventh Cycle")), .. Struck(b, "player", "enemy-1", 96)[1..]])));
        studio.Sample("w-godforged-plate", .1, 1.9, 3, .12, left, b => Arm(b, armor: Godforged), (.1, b => Report(b, Struck(b, "enemy-1", "player", 24))));

        // A Sparkling enemy: alone, with statuses, struck, by night.
        var one = new Cut(430, 134, 330, 350);
        void Golden(StagedBattle b) => Arm(b, traits: new() { Sparkling = true });
        studio.Sample("g-sparkling", .1, 3, 3, .5, one, Golden, (.1, _ => { }));
        studio.Sample("g-struck", .1, 1.9, 3, .1, two, Golden, (.1, b => Report(b, Struck(b, "player", "enemy-1", 46))));
        studio.Sample("g-plain", .1, .4, 3, .1, one, b => Arm(b), (.1, _ => { }));
        studio.Sample("g-burning", .1, 3, 3, .5, one, b => { Golden(b); b.S.Battle.Find("enemy-1")!.Effects = [new("status:burning", "Burning", new BattleEffect.Status("burning", BattleElementsRecordTests.Game.Statuses["burning"], 1, 1, 0, []))]; Report(b); }, (.1, _ => { }));
        studio.Sample("g-night", .1, 1, 3, .5, one, b => { Golden(b); Night(b); }, (.1, _ => { }));

        // Together with a status, on one body: the net over somebody Frozen, gold round somebody Blessed or Frozen, a guard while it burns.
        void Both(StagedBattle b, string status, params TimedEffect[] besides)
        {
            b.S.Battle.Find("enemy-1")!.Effects = [.. All(status), .. besides];
            Report(b);
        }
        studio.Sample("x-net-frozen", .1, 1.3, 3, .5, one, b => { Arm(b); Both(b, "frozen", net); }, (.1, _ => { }));
        studio.Sample("x-sparkling-blessed", .1, 1.3, 3, .5, one, b => { Golden(b); Both(b, "blessed"); }, (.1, _ => { }));
        studio.Sample("x-sparkling-frozen", .1, 1.3, 3, .5, one, b => { Golden(b); Both(b, "frozen"); }, (.1, _ => { }));
        studio.Sample("x-guard-burning", .1, 3.2, 3, .1, two, b => { Arm(b); Both(b, "burning"); }, (.1, b =>
        {
            var guard = new TimedEffect("stance", "Guard", new BattleEffect.Stanced(Stance.Guard)) { Ends = 9 };
            b.S.Battle.Find("enemy-1")!.Effects = [.. All("burning"), guard];
            Report(b, new StanceTaken("enemy-1", Stance.Guard, 1));
        }), (1.3, b => Report(b, Struck(b, "player", "enemy-1", 14, guarded: true))));
    }
}
