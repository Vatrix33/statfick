using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Classes;
using Statventure.Game.Data.Effects;
using Statventure.Game.Screens.Battle;
using static Statventure.Game.Tests.ClassScenes;
using Spell = Statventure.Game.Data.Magic.Spell;

namespace Statventure.Game.Tests;

/// <summary>
/// The log's sentences letter by letter (GM5 step C3): what each event is told as, of the hero and of others, with the old log's line
/// beside it. The table in Docs/Game/Combat.md is this list. (Whether everything the old log told is told: OldStoryTests.)
/// </summary>
public class BattleStoryTests
{
    const string You = "player", Mira = "mira", Foe = "enemy-1", Other = "enemy-2", Wolf = "summon-1", Standard = "summon-2", Bones = "summon-3", Boss = "summon-4", Gaian = "summon-5";

    // ---------- Who fights, and with what ----------

    static readonly ClassKit Kit = new()
    {
        Skills =
        [
            new() { Id = "hero:rally", Name = "Rally the Line", ActionPoints = 3 },
            new() { Id = "hero:luck", Name = "6-sided Luck", DieSides = 6, Attacks = 1, Effects = [new() { Effect = new WeaponCritAlways() }] },
            new() { Id = "hero:die", Name = "Loaded Die", DieSides = 6 },
        ],
        Passives =
        [
            // The passive's id begins the skills' too, as a class's own does.
            new() { Id = "hero", Name = "Hero", Effects = [new() { Effect = new Riposte() }] },
            new() { Id = "echo", Name = "Echo Strike", Effects = [new() { Effect = new EchoWeaponHit() }] },
            new() { Id = "lich", Name = "Immortal Body", Effects = [new() { Effect = new LichManaBarrier() }] },
            new() { Id = "ki", Name = "Ki", Effects = [new() { Effect = new KiPoolPercentLevel { Amount = 10 } }] },
            new() { Id = "watch", Name = "Watchful Eye", Effects = [new() { Effect = new InterceptAllyAttackChance() }] },
        ],
    };

    static Battle Field()
    {
        static Fighter One(string id, string name, BattleSide side, ActorEquipment? worn = null, string? summonedBy = null, string? calledAs = null, int? stays = null)
        {
            var made = ClassScenes.One(id, side, 50, Kit, worn);
            return new(id, name, side, made.Sheet) { Traits = made.Traits with { StaysTurns = stays }, SummonedBy = summonedBy, CalledAs = calledAs };
        }
        var worn = new ActorEquipment { PrimaryHand = Sword, Artifact1 = Artifact("thunderhead-crown"), Artifact2 = Artifact("shatter-stone") };
        var battle = new Battle(Rules,
        [
            One(You, "Noor", BattleSide.Party, worn), One(Mira, "Mira Fenwick", BattleSide.Party, new() { PrimaryHand = Sword }), One(Wolf, "Grey Wolf", BattleSide.Party, summonedBy: You, stays: 3),
            One(Standard, "Battle Standard", BattleSide.Party, summonedBy: Mira, calledAs: Battle.StandardId), One(Foe, "Bandit Captain", BattleSide.Enemies), One(Other, "Highway Bandit", BattleSide.Enemies),
            One("enemy-3", "Highway Bandit", BattleSide.Enemies), One(Bones, "Bone Servant", BattleSide.Enemies, summonedBy: Foe),
            One(Boss, "Goblin Boss", BattleSide.Enemies, summonedBy: Foe), One(Gaian, "Gaian, Avatar of the Land", BattleSide.Enemies, summonedBy: Foe),
        ], () => 0.5);
        battle.Start();
        battle.Find(Mira)!.Effects = [new("item:cloak", "Cinder Cloak", new BattleEffect.MeleeRetaliation(20, "fire"))];
        return battle;
    }

    static string Artifact(string name) => $"artifact-{name}-artifact";

    static Cause Item(string id) => new(CauseKind.Item, id, Rules.Items.Get(id)?.Name ?? throw new ArgumentException($"no item {id}"));
    static Cause Worn(string name) => Item(Artifact(name));
    static Cause Pack(string name) => Item($"consumable-{name}");
    static Cause Class(string id, string? name = null) => new(CauseKind.Class, id, name ?? Kit.Skill(id)?.Name ?? Kit.Passives.First(passive => passive.Id == id).Name);
    static Cause Cast(string id, string name) => new(CauseKind.Spell, id, name);
    static Cause Lasting(string key, string name) => new(CauseKind.Effect, key, name);

    static readonly Cause Rally = Class("hero:rally"), Beast = new(CauseKind.Race, "undead", "Undead"), Own = new(CauseKind.Nature, Foe, "Bandit Captain");
    static readonly Weapon Blade = new("Longsword", "longsword", 1, Rules.Items.Get(Sword));
    static readonly Weapon Apex = Blade with { Name = "Golden Apex" };
    static readonly Cause Moneyshot = Item("weapon-masterwork-moneyshot-40-olmyt-abrei-hmsth-s1") with { Name = "Moneyshot" }, Keening = Item("weapon-masterwork-keening-40-elmyt-abrei-hmbir-s1") with { Name = "Keening" },
        AnvilHammer = Item("weapon-masterwork-anvil-hammer-40-hfmyt-abrei-rtrei-s1") with { Name = "Anvil Hammer" }, Vampiric = Item("armor-forged-brigandine-1-vpiro-vplin-vpiro-s0"), Rootbark = Item("armor-masterwork-rootbark-100-elmyt-hmwma-elhel-s2");
    static Weapon Of(Cause weapon) => new(weapon.Name, "x", 1, Rules.Items.Get(weapon.Id));
    static readonly Cause FireBolt = new(CauseKind.Spell, "fire-bolt-fire-damage", "Fire Bolt");
    static readonly Cause Balancer = Item("armor-masterwork-connected-balancer-40-bbmyt-abslk-abbor-s1"), Sunder = Item("weapon-masterwork-sunder-40-hfmyt-abrei-rtrei-s1") with { Name = "Exalted Sunder" };
    static readonly Cause Spikes = Item("armor-forged-scale-armor-30-hmbor-abraw-abraw-s0");

    static StrikeLanded Lands(string by, string target, bool offHand = false, bool critical = false, Weapon? with = null) => new(by, target, with ?? Blade, offHand, critical);
    static HpLost Lost(string id, double amount, Cause cause, string? by = null, double absorbed = 0, string? element = null) => new(id, amount, absorbed, element, cause, by);
    static HpLost Cut(string id, double amount, string by, double absorbed = 0) => Lost(id, amount, new(CauseKind.Item, Sword, Blade.Name), by, absorbed, "physical");
    static HpRestored Healed(string id, double amount, Cause cause) => new(id, amount, cause, id);
    static EffectBegan Began(string id, string key, string name, BattleEffect effect, int? turns = null, string? by = null) => new(id, new(key, name, effect) { By = by }) { Turns = turns };

    // A good effect that a spell takes from somebody, for another if there is one, and that one having it.
    static EffectDispelled Taken(string from, string? thief, string key) => new(from, new(key, "Barkskin Tonic", new BattleEffect.DamagePercent(5)), Cast("umbral-hook", "Umbral Hook")) { StolenBy = thief };
    static EffectBegan Has(string id, string key, int? turns) => Began(id, key, "Barkskin Tonic", new BattleEffect.DamagePercent(5), turns, id);

    static EffectBegan Marked(string id) => Began(id, "equipment:x:spell-cost-mark", "Kugelblitz", new BattleEffect.SpellCostPercent(-20), 1, You);

    static readonly EffectBegan Burns = Began(Foe, "artifact-burn:player", "Burning Brand", new BattleEffect.Burn(5), 2, You);

    // The numbers of a cast that left something waiting: the story tells none of them.
    static readonly CastNumbers Waiting = new("fire", 30, 10, 0);

    // ---------- The table ----------

    internal sealed record Entry(string Old, BattleEvent[] Happened, string[] Lines);

    static Entry Says(string old, string lines, params BattleEvent[] happened) => new(old, happened, lines.Length == 0 ? [] : lines.Split(" / "));

    const string None = "—";

    /// <summary>What happens, the old log's line ("—": it had none), and the port's (several: " / " between them; "": none).</summary>
    internal static IReadOnlyList<Entry> Table { get; } =
    [
        // The battle and its turns.
        Says("Combat begins against Bandit Captain, Highway Bandit ×2.", "Combat begins against Bandit Captain, Highway Bandit ×2.", new BattleBegan()),
        Says("Your turn — 5 AP.", "Your turn — 5 AP.", new TurnBegan(You, 5)),
        Says("Enemy 1's turn — 5 AP.", "Bandit Captain's turn — 5 AP.", new TurnBegan(Foe, 5)),
        Says("You ends their turn.", "You end your turn.", new TurnEnded(You)),
        Says("Mira Fenwick ends their turn.", "Mira Fenwick ends their turn.", new TurnEnded(Mira)),
        Says("You is stunned and loses their turn.", "You are stunned and lose your turn.", new TurnLost(You)),
        Says("Enemy 1 is stunned and loses their turn.", "Bandit Captain is stunned and loses their turn.", new TurnLost(Foe)),
        Says(None, "Double Down fails: you lose the 2 AP left of your turn.", new TurnForfeited(You, 2, Class("x", "Double Down"))),
        Says("Grey Wolf returns from where it was summoned.", "Grey Wolf returns to where it was summoned from.", new WentHome(Wolf)),
        Says("You struggles against the binding roots and loses 1 AP.", "You struggle against the binding roots and lose 1 AP.", new ActionPointsLost(You, 1, ActionPointLoss.Roots)),
        Says("Enemy 1 reels and loses 2 AP.", "Bandit Captain reels and loses 2 AP.", new ActionPointsLost(Foe, 2, ActionPointLoss.Stagger)),
        Says("You is caught in the traps and loses 1 AP.", "You are caught in the traps and lose 1 AP.", new ActionPointsLost(You, 1, ActionPointLoss.Traps)),
        Says(None, "Bandit Captain is shocked and loses 2 AP.", new ActionPointsLost(Foe, 2, ActionPointLoss.Shock)),
        Says(None, "Bandit Captain still reels from a spell and loses 1 AP.", new ActionPointsLost(Foe, 1, ActionPointLoss.Spell)),
        Says(None, "You still reel from a spell and lose 2 AP.", new ActionPointsLost(You, 2, ActionPointLoss.Spell)),
        Says(None, "You recover 2 AP with Zephyr Execution.", new ActionPointsGained(You, 2, Cast("zephyr-execution", "Zephyr Execution"))),
        Says(None, "Gale Spear brings Bandit Captain's next turn further away.", new MeterPushed(Foe, -200, Cast("gale-spear", "Gale Spear"))),
        Says(None, "Bandit Captain shrugs off Gale Spear.", new PushRefused(Foe, Cast("gale-spear", "Gale Spear"))),
        Says(None, "You shrug off Gale Spear.", new PushRefused(You, Cast("gale-spear", "Gale Spear"))),
        Says("You gains 1 AP from the Hourglass of Haste.", "You gain 1 AP from the Hourglass of Haste.", new ActionPointsGained(You, 1, Worn("hourglass-of-haste"))),
        Says(None, "You gain 1 AP from Warden's Bell.", new ActionPointsGained(You, 1, new(CauseKind.Item, "x", "Warden's Bell"))),
        Says(None, "You gain 1 AP from The Last Word.", new ActionPointsGained(You, 1, new(CauseKind.Item, "x", "The Last Word"))),
        Says("Enemy 1 recovers 1 AP with Rally the Line.", "Bandit Captain recovers 1 AP with Rally the Line.", new ActionPointsGained(Foe, 1, Rally)),
        Says("You keeps their footing: no AP lost.", "You keep your footing: no AP lost.", new FootingKept(You)),
        Says(None, "Rally the Line brings your next turn closer.", new MeterPushed(You, 100, Rally)),
        Says(None, "Rally the Line brings Bandit Captain's next turn further away.", new MeterPushed(Foe, -100, Rally)),

        // Spells, with their price; of an enemy's only that it casts one.
        Says("You casts Fire Bolt (12 Mana, 3 AP).", "You cast Fire Bolt (12 Mana, 3 AP).", new SpellCast(You, Foe, FireBolt, 3, 2), new ManaLost(You, 12, FireBolt, You)),
        Says("Mira Fenwick casts Fire Bolt (12 Mana, 3 AP).", "Mira Fenwick casts Fire Bolt (12 Mana, 40 HP, 3 AP).",
            new SpellCast(Mira, Foe, FireBolt, 3, 2), new ManaLost(Mira, 12, FireBolt, Mira), Lost(Mira, 40, FireBolt, Mira)),
        Says("You casts Fire Bolt (0 Mana, 3 AP).", "You cast Fire Bolt (3 AP).", new SpellCast(You, null, FireBolt, 3, 2)),
        Says("Enemy 1 casts a spell.", "Bandit Captain casts a spell.", new SpellCast(Foe, You, FireBolt, 3, 2), new ManaLost(Foe, 12, FireBolt, Foe), Lost(Foe, 40, FireBolt, Foe)),
        Says("Fire Bolt misses Enemy 1.", "Fire Bolt misses Bandit Captain.", new SpellMissed(You, Foe, FireBolt)),
        Says("Fire Bolt misses You.", "Fire Bolt misses you.", new SpellMissed(Foe, You, FireBolt)),
        // What a spell has charged the weapon with, of its own strike on the one struck alone; and what answers a blow.
        Says("You attacks Enemy 1 with Longsword: 23 damage. / Flame Blade deals 30 additional fire damage to Enemy 1.", "You attack Bandit Captain with Longsword: 23 damage. / Flame Blade deals 30 additional Fire damage to Bandit Captain.",
            new AttackBegan(You, Foe, 3), Lands(You, Foe), Cut(Foe, 23, You), Lost(Foe, 30, Cast("flame-blade", "Flame Blade"), You, element: "fire")),
        Says(None, "You attack Bandit Captain with Longsword: 23 damage. / Thorn Dominion deals 5 Nature damage to Highway Bandit 1.",
            new AttackBegan(You, Foe, 3), Lands(You, Foe), Cut(Foe, 23, You), Lost(Other, 5, Cast("thorn-dominion", "Thorn Dominion"), You, element: "nature")),
        Says("Enemy 1 attacks You: 23 damage. / Burning Cloak retaliates for 12 fire damage.", "Bandit Captain attacks you: 23 damage. / Burning Cloak deals 12 Fire damage to Bandit Captain.",
            new AttackBegan(Foe, You, 3), Lands(Foe, You), Cut(You, 23, Foe), Lost(Foe, 12, Cast("burning-cloak", "Burning Cloak"), You, element: "fire")),
        // A spell that attacks with the weapon deals its own damage, no charge's.
        Says(None, "You cast Vulcanic Charge (12 Mana, 3 AP). / You attack Bandit Captain with Longsword: 23 damage. / Vulcanic Charge deals 30 Fire damage to Bandit Captain.",
            new SpellCast(You, null, Cast("vulcanic-charge", "Vulcanic Charge"), 3, 2), new ManaLost(You, 12, Cast("vulcanic-charge", "Vulcanic Charge"), You), Lands(You, Foe), Cut(Foe, 23, You), Lost(Foe, 30, Cast("vulcanic-charge", "Vulcanic Charge"), You, element: "fire")),
        Says("Lament carries Fire Bolt to Enemy 2.", "Lament carries Fire Bolt to Highway Bandit 1.", new SpellCarried(You, Other, FireBolt, new(CauseKind.Item, "x", "Lament"))),
        Says(None, "Recursion casts Fire Bolt a second time.", new SpellRepeated(You, Foe, FireBolt, new(CauseKind.Spell, "recursion", "Recursion"))),
        // A hit of the caster's own spell on itself is none of the price.
        Says("Fire Bolt deals 5 fire damage to You.", "You cast Fire Bolt (12 Mana, 3 AP). / Fire Bolt deals 5 Fire damage to you.",
            new SpellCast(You, null, FireBolt, 3, 2), new ManaLost(You, 12, FireBolt, You), Lost(You, 5, FireBolt, You, element: "fire")),
        Says("You turns Wheel of the Year: Bloom!", "You turn the Wheel of the Year: Bloom!", new SeasonTurned(You, "Bloom", FireBolt with { Name = "Wheel of the Year: Bloom" })),

        // Blows.
        Says("You attacks Enemy 1 with Longsword: 23 damage (critical).", "You attack Bandit Captain with Longsword: 23 damage (critical).", new AttackBegan(You, Foe, 3), Lands(You, Foe, critical: true), Cut(Foe, 23, You)),
        Says("Mira Fenwick attacks Enemy 1 with Longsword (off-hand): 9 damage.", "Mira Fenwick attacks Bandit Captain with Longsword (off-hand): 9 damage.", Lands(Mira, Foe, offHand: true), Cut(Foe, 9, Mira)),
        Says("Enemy 1 attacks You: 5 damage.", "Bandit Captain attacks you: 5 damage (8 absorbed).", Lands(Foe, You), Cut(You, 5, Foe, absorbed: 8)),
        Says("Enemy 1 attacks You: 0 damage.", "Bandit Captain attacks you: 0 damage.", Lands(Foe, You)),
        Says("You misses Enemy 1 with Longsword (off-hand).", "You miss Bandit Captain with Longsword (off-hand).", new StrikeMissed(You, Foe, Blade, true)),
        Says("Enemy 1 misses You.", "Bandit Captain misses you.", new StrikeMissed(Foe, You, Blade, false)),
        Says("Longsword strikes Enemy 1 again: 12 damage.", "You attack Bandit Captain with Longsword: 23 damage. / Longsword strikes Bandit Captain again: 12 damage.",
            Lands(You, Foe), Cut(Foe, 23, You), new StruckAgain(You, Foe, Blade), Cut(Foe, 12, You)),
        Says("Longsword splashes 6 damage to Enemy 2.", "You attack Bandit Captain with Longsword: 23 damage. / Longsword splashes 6 damage to Highway Bandit 1.", Lands(You, Foe), Cut(Foe, 23, You), Cut(Other, 6, You)),
        Says("Longsword deals 5 additional Basic damage to Enemy 1.", "You attack Bandit Captain with Longsword: 23 damage. / Longsword deals 5 additional Basic damage to Bandit Captain.",
            Lands(You, Foe), Cut(Foe, 23, You), Lost(Foe, 5, new(CauseKind.Item, Sword, Blade.Name), You, element: "basic")),
        Says("Divine Smite deals 7 additional holy damage.", "You attack Bandit Captain with Longsword: 23 damage. / Divine Smite deals 7 additional Holy damage to Bandit Captain.",
            Lands(You, Foe), Cut(Foe, 23, You), Lost(Foe, 7, Class("x", "Divine Smite"), You, element: "holy")),
        Says("The Golden Apex splits the blow into light: 6 fire, 5 ice.", "The Golden Apex splits the blow into light: 6 Fire, 5 Ice. / You attack Bandit Captain with Golden Apex: 23 damage.",
            Lands(You, Foe, with: Apex), new LightSplit(You, Foe, [new("fire", 6), new("ice", 5)]), Lost(Foe, 23, new(CauseKind.Item, "x", "Golden Apex"), You)),
        Says("You takes 4 damage from Enemy 1's spiked armor.", "You take 4 damage from Bandit Captain's spiked armor.", Lost(You, 4, Spikes, Foe)),
        Says("Enemy 1 takes 4 damage from You's Thornknot Brooch.", "Bandit Captain takes 4 damage from your Thornknot Brooch.", Lost(Foe, 4, Worn("thornknot-brooch"), You)),
        Says("Starfall Orb: a falling star deals 5 Holy damage to Enemy 1.", "Starfall Orb: a falling star deals 5 Holy damage to Bandit Captain.", Lost(Foe, 5, Worn("starfall-orb"), You, element: "holy")),
        Says("Fleeting Rootbark: Autumn turns 5 nature damage back on Enemy 1.", "Fleeting Rootbark: Autumn deals 5 Nature damage to Bandit Captain.", Lost(Foe, 5, new(CauseKind.Item, "x", "Fleeting Rootbark: Autumn"), You, element: "nature")),
        Says("You ripostes for 9 damage.", "You riposte for 9 damage.", Lost(Foe, 9, Class("hero"), You)),
        Says("Enemy 1's spectral echo deals 9 damage.", "Bandit Captain's spectral echo deals 9 damage.", Lost(You, 9, Class("echo"), Foe)),
        Says(None, "Rally the Line deals 9 Fire damage to you.", Lost(You, 9, Rally, Foe, element: "fire")),
        Says("You blocks the attack meant for Mira Fenwick with Aegis Bond.", "You block the attack meant for Mira Fenwick with Aegis Bond.", new SteppedIn(You, Mira, Foe, new(CauseKind.Effect, "hero:bond:ward", "Aegis Bond"))),
        Says("You intercepts the attack meant for Mira Fenwick.", "You intercept the attack meant for Mira Fenwick.", new SteppedIn(You, Mira, Foe, Class("watch"))),
        Says("Enemy 1 draws You's attention.", "Bandit Captain draws your attention.", new SteppedIn(Foe, Other, You, Class("x", "Taunt"))),
        Says("Second Chance Locket: You clings on at 1 HP.", "Second Chance Locket: you cling on at 1 HP.", new Saved(You, 1, Worn("second-chance-locket"))),
        Says("Enemy 1 defies death (45% chance).", "Bandit Captain defies death (45% chance).", new Saved(Foe, 1, Beast) { Chance = 45 }),
        Says("Undying Draught: You will not fall and holds on at 1 HP.", "Undying Draught: you will not fall and hold on at 1 HP.", new Saved(You, 1, Lasting("item:u", "Undying Draught"))),
        Says("Phoenix Plume: You rises again at 30 HP.", "Phoenix Plume: you rise again at 30 HP.", new RoseAgain(You, 30, Worn("phoenix-plume"))),
        Says("Phoenix Down: Enemy 1 falls, and rises again at 50 HP.", "Phoenix Down: Bandit Captain falls, and rises again at 50 HP.", new RoseAgain(Foe, 50, Lasting("item:p", "Phoenix Down"))),
        Says("Phoenix Plume smoulders for You.", "Phoenix Plume smoulders for you.", new PlumeKindled(You, Mira, Worn("phoenix-plume"))),
        Says("Pillow of Clouds softens the first blow against You.", "Pillow of Clouds softens the first blow against you.", new DamageSoftened(You, 12, new(CauseKind.Item, "x", "Pillow of Clouds"))),
        Says("You falls.", "You fall.", new Fell(You, Foe)),
        Says("Enemy 1 falls.", "Bandit Captain falls.", new Fell(Foe, You)),
        Says("Mira Fenwick falls; their Battle Standard collapses.", "Mira Fenwick's Battle Standard collapses.", new Fell(Standard, Foe)),
        Says("You has defeated at least 3 enemies in one combat.", "You have defeated at least 3 enemies in one combat.", new KillCredited(You, Foe, 3)),
        Says("Exalted Balancer spreads 6 damage from You over 2 allies.", "Exalted Balancer spreads 6 damage from you over 2 allies.", new BurdenShared(You, 6, 3, 2, false, new(CauseKind.Item, "x", "Exalted Balancer"))),
        Says("Exalted Balancer spreads 6 healing from You over 1 ally.", "Exalted Balancer spreads 6 healing from you over 1 ally.", new BurdenShared(You, 6, 6, 1, true, new(CauseKind.Item, "x", "Exalted Balancer"))),
        Says("Exalted Balancer takes 6 damage off Mira Fenwick; no ally shares it.", "Exalted Balancer takes 6 damage off Mira Fenwick; no ally shares it.", new BurdenShared(Mira, 6, 0, 0, false, new(CauseKind.Item, "x", "Exalted Balancer"))),

        // What an attack does is told with the strike it belongs to, whatever it hits first.
        Says("You attacks Enemy 1 with Longsword: 0 damage. / Longsword splashes 6 damage to Enemy 2.", "You attack Bandit Captain with Longsword: 0 damage. / Longsword splashes 6 damage to Highway Bandit 1.", Lands(You, Foe), Cut(Other, 6, You)),
        Says("You attacks Enemy 1 with Longsword: 0 damage. / Divine Smite deals 7 additional holy damage.", "You attack Bandit Captain with Longsword: 0 damage. / Divine Smite deals 7 additional Holy damage to Bandit Captain.", Lands(You, Foe), Lost(Foe, 7, Class("x", "Divine Smite"), You, element: "holy")),
        Says("You attacks Enemy 1 with Longsword: 0 damage. / Longsword strikes Enemy 1 again: 12 damage.", "You attack Bandit Captain with Longsword: 0 damage. / Longsword strikes Bandit Captain again: 12 damage.", Lands(You, Foe), new StruckAgain(You, Foe, Blade), Cut(Foe, 12, You)),
        Says("You attacks Enemy 1 with Longsword: 0 damage. / Burning Brand sets Enemy 1 burning. / Longsword strikes Enemy 1 again: 0 damage. / Burning Brand sets Enemy 1 burning.", "You attack Bandit Captain with Longsword: 0 damage. / Burning Brand sets Bandit Captain burning. / Longsword strikes Bandit Captain again: 0 damage. / Burning Brand sets Bandit Captain burning.",
            Lands(You, Foe), Burns, new StruckAgain(You, Foe, Blade), Burns),
        Says("Moneyshot's fifth attack pays out: +50% damage.", "Moneyshot's fifth attack pays out: +50% damage.", new PowerReleased(You, 50, Moneyshot)),
        Says("Moneyshot echoes 6 damage to Enemy 2.", "You attack Bandit Captain with Moneyshot: 0 damage. / Moneyshot echoes 6 damage to Highway Bandit 1.", Lands(You, Foe, with: Of(Moneyshot)), Lost(Other, 6, Moneyshot, You, element: "physical")),
        Says("Keening echoes 6 unreducible damage to Enemy 2.", "You attack Bandit Captain with Keening: 0 damage. / Keening echoes 6 unreducible damage to Highway Bandit 1.", Lands(You, Foe, with: Of(Keening)), Lost(Other, 6, Keening, You, element: "physical")),
        Says("Anvil Hammer deals 6 additional damage from Armor.", "You attack Bandit Captain with Anvil Hammer: 20 damage. / Anvil Hammer deals 6 additional damage from Armor.",
            Lands(You, Foe, with: Of(AnvilHammer)), Lost(Foe, 20, AnvilHammer, You, element: "physical"), Lost(Foe, 6, AnvilHammer, You, element: "physical")),
        Says(None, "You attack Bandit Captain with Longsword: 23 damage. / Longsword deals 5 additional damage to Bandit Captain.", Lands(You, Foe), Cut(Foe, 23, You), Cut(Foe, 5, You)),
        Says("Cinder Cloak retaliates for 5 fire damage.", "Cinder Cloak turns 5 Fire damage back on Bandit Captain.", Lost(Foe, 5, Lasting("item:cloak", "Cinder Cloak"), Mira, element: "fire")),
        // One a fighter called has its own name too, whoever it fights for.
        Says("Enemy summon-3 attacks You: 5 damage.", "Bone Servant attacks you: 5 damage.", Lands(Bones, You), Cut(You, 5, Bones)),

        // Names as they are: one that ends in s, and one with a comma in it, which another closes before a word.
        Says("Enemy 4's turn — 5 AP.", "Goblin Boss's turn — 5 AP.", new TurnBegan(Boss, 5)),
        Says("Enemy 5's turn — 5 AP.", "Gaian, Avatar of the Land's turn — 5 AP.", new TurnBegan(Gaian, 5)),
        Says("Enemy 5 attacks You: 5 damage.", "Gaian, Avatar of the Land, attacks you: 5 damage.", Lands(Gaian, You), Cut(You, 5, Gaian)),
        Says("You attacks Enemy 5 with Longsword: 23 damage.", "You attack Gaian, Avatar of the Land, with Longsword: 23 damage.", Lands(You, Gaian), Cut(Gaian, 23, You)),
        Says("Burning Brand sets Enemy 5 burning.", "Burning Brand sets Gaian, Avatar of the Land, burning.", Began(Gaian, "artifact-burn:player", "Burning Brand", new BattleEffect.Burn(5), 2, You)),
        Says("Second Chance Locket: Enemy 5 clings on at 1 HP.", "Second Chance Locket: Gaian, Avatar of the Land, clings on at 1 HP.", new Saved(Gaian, 1, Worn("second-chance-locket"))),
        Says("Thunderhead Crown stuns Enemy 5.", "Thunderhead Crown stuns Gaian, Avatar of the Land.", Began(Gaian, "artifact-stun:player", "Stunned", new BattleEffect.Stun(), 1, You)),
        Says("Tripwire trips Enemy 5: 1 AP lost on its next turn.", "Tripwire trips Gaian, Avatar of the Land: 2 AP lost on their next turn.",
            new TrapSprung(You, Gaian, TrapKind.Tripwire, Trap("Tripwire")), new LossAwaits(Gaian, 2, ActionPointLoss.Traps, Trap("Tripwire"))),
        Says(None, "You set off Melt on Gaian, Avatar of the Land (Chilled): +40% damage.", new ElementsReacted(You, Gaian, new(CauseKind.Reaction, "melt", "Melt"), ["chilled"], 40)),
        Says("Exalted Kugelblitz marks Enemy 5, Enemy 4, Enemy 1: spells cost 20% more Mana.", "Kugelblitz marks Gaian, Avatar of the Land, Goblin Boss and Bandit Captain: spells cost 20% more Mana.",
            Marked(Gaian), Marked(Boss), Marked(Foe)),
        Says("Exalted Kugelblitz marks Enemy 5, Enemy 4: spells cost 20% more Mana.", "Kugelblitz marks Gaian, Avatar of the Land, and Goblin Boss: spells cost 20% more Mana.", Marked(Gaian), Marked(Boss)),

        // HP, Mana and the like.
        Says("You restores 20 HP with Potion of Health.", "You restore 20 HP with Potion of Health.", new ItemUsed(You, You, Pack("potion-of-health"), 4), Healed(You, 20, Pack("potion-of-health"))),
        Says("You restores 20 HP and 10 Mana with Panacea.", "You restore 20 HP and 10 Mana with Panacea.", Healed(You, 20, Pack("panacea")), new ManaRestored(You, 10, Pack("panacea"))),
        Says("Enemy 1 restores HP.", "Bandit Captain restores 20 HP.", Healed(Foe, 20, Pack("potion-of-health"))),
        Says("Enemy 1 restores HP with Creature of Gluttony.", "Bandit Captain restores 3 HP with Creature of Gluttony.", Healed(Foe, 3, new(CauseKind.Race, "x", "Creature of Gluttony"))),
        Says("Enemy 1 restores 12 Mana.", "Bandit Captain restores 12 Mana.", new ManaRestored(Foe, 12, Own)),
        Says("You drinks 5 HP through the Bloodmoon Chalice.", "You drink 5 HP through the Bloodmoon Chalice.", Healed(You, 5, Worn("bloodmoon-chalice"))),
        Says("Enemy 1 drains HP through Leech Hook.", "Bandit Captain drains 5 HP through Leech Hook.", Healed(Foe, 5, Worn("leech-hook"))),
        Says("You drinks 5 HP through Vampiric armor.", $"You drink 5 HP through {Vampiric.Name}.", Healed(You, 5, Vampiric)),
        Says("You regains 5 HP with Fleeting Rootbark.", $"You regain 5 HP with {Rootbark.Name}.", Healed(You, 5, Rootbark)),
        Says("You restores 20 HP with Potion of Health. / You restores 10 Mana with Panacea.", "You restore 20 HP with Potion of Health. / You restore 10 Mana with Panacea.", Healed(You, 20, Pack("potion-of-health")), new ManaRestored(You, 10, Pack("panacea"))),
        Says("Soulharvest Sickle: You restores 5 HP.", "Soulharvest Sickle: you restore 5 HP.", Healed(You, 5, Worn("soulharvest-sickle"))),
        Says("You recovers 5 HP with Second Wind.", "You recover 5 HP with Second Wind.", Healed(You, 5, Worn("second-wind"))),
        Says("Undying Draught ends: You recovers 60 HP.", "Undying Draught ends: you recover 60 HP.",
            new EffectEnded(You, new("item:u", "Undying Draught", new BattleEffect.Undying(30))), Healed(You, 60, Lasting("item:u", "Undying Draught"))),
        Says("You meditates and restores 18 Mana.", "You meditate and restore 18 Mana.", new Meditated(You, 1), new ManaRestored(You, 18, new(CauseKind.Nature, You, "Noor"))),
        Says("Enemy 1 meditates and restores 0 Mana.", "Bandit Captain meditates and restores 0 Mana.", new Meditated(Foe, 1)),
        Says("You exchanges 20 HP for 30 Mana with Blood Channel.", "You exchange 20 HP for 30 Mana with Blood Channel.", Lost(You, 20, Class("x", "Blood Channel"), You), new ManaRestored(You, 30, Class("x", "Blood Channel"))),
        Says("You gives 20 HP to heal Mira Fenwick by 35.", "You give 20 HP to heal Mira Fenwick by 35.", Lost(You, 20, Class("x", "Blood Transfusion"), You), Healed(Mira, 35, Class("x", "Blood Transfusion"))),
        Says("Enemy 1 gives 20 HP to heal Enemy 2 by 35.", "Bandit Captain gives 20 HP to heal Highway Bandit 1 by 35.", Lost(Foe, 20, Class("x", "Blood Transfusion"), Foe), Healed(Other, 35, Class("x", "Blood Transfusion"))),
        Says(None, "You give 20 HP for Rally the Line.", Lost(You, 20, Rally, You)),
        Says(None, "You lose 20 HP to Rally the Line.", Lost(You, 20, Rally)),
        Says(None, "You lose 12 Mana to Rally the Line.", new ManaLost(You, 12, Rally, null)),
        Says(None, "You lose 12 Mana to Rally the Line.", new ManaLost(You, 12, Rally, You)),
        Says("You's Immortal Body absorbs 12 damage with Mana.", "Your Immortal Body absorbs 12 damage with Mana.", new ManaLost(You, 12, Class("lich"), Foe)),
        Says("World Ender burns 12 Mana from Enemy 1.", "World Ender burns 12 Mana from Bandit Captain.", new ManaLost(Foe, 12, Class("x", "World Ender"), You)),
        Says("Exalted Sunder drains 12 Mana and shares it among the party.", "Exalted Sunder drains 12 Mana from Bandit Captain and shares it among the party.",
            new ManaLost(Foe, 12, Sunder, You),
            new ManaRestored(You, 6, Sunder), new ManaRestored(Mira, 6, Sunder)),
        // A spell's: burnt, taken, and the caster's own handed on.
        Says(None, "Mana Fracture burns 12 Mana from Bandit Captain.", new ManaLost(Foe, 12, Cast("mana-fracture", "Mana Fracture"), You)),
        Says("Dark Siphon siphons 12 Mana from Enemy 1.", "Dark Siphon siphons 12 Mana from Bandit Captain.", new ManaLost(Foe, 12, Cast("dark-siphon", "Dark Siphon"), You), new ManaRestored(You, 12, Cast("dark-siphon", "Dark Siphon"))),
        Says("Dark Siphon siphons 12 Mana from You.", "Dark Siphon siphons 12 Mana from you, of which Bandit Captain gains 5.", new ManaLost(You, 12, Cast("dark-siphon", "Dark Siphon"), Foe), new ManaRestored(Foe, 5, Cast("dark-siphon", "Dark Siphon"))),
        Says("Dark Siphon siphons 12 Mana from Enemy 1.", "Dark Siphon siphons 12 Mana from Bandit Captain, of which you gain 5.", new ManaLost(Foe, 12, Cast("dark-siphon", "Dark Siphon"), You), new ManaRestored(You, 5, Cast("dark-siphon", "Dark Siphon"))),
        Says(None, "You cast Mana Transfer (10 Mana, 3 AP). / You give 39 Mana to Mira Fenwick, who gains 46.",
            new SpellCast(You, Mira, Cast("mana-transfer", "Mana Transfer"), 3, 2), new ManaLost(You, 10, Cast("mana-transfer", "Mana Transfer"), You), new ManaLost(You, 39, Cast("mana-transfer", "Mana Transfer"), null),
            new ManaRestored(Mira, 46, Cast("mana-transfer", "Mana Transfer"))),
        Says(None, "Mira Fenwick gives 39 Mana to you, who gain 46.", new ManaLost(Mira, 39, Cast("mana-transfer", "Mana Transfer"), null), new ManaRestored(You, 46, Cast("mana-transfer", "Mana Transfer"))),
        Says("Exalted Sunder drains 12 Mana and shares it among the party.", "Exalted Sunder drains 12 Mana from you and shares it among the enemies.", new ManaLost(You, 12, Sunder, Foe), new ManaRestored(Foe, 12, Sunder)),
        Says("You restores Ki (3/4).", "You restore Ki (3/4).", new KiRestored(You, 1, 3, Rally)),
        Says(None, "You gain 2 Blood Supplies (3 left).", new BloodSuppliesChanged(You, 2, 3, Rally)),
        Says(None, "Mira Fenwick uses 1 Blood Supply (0 left).", new BloodSuppliesChanged(Mira, -1, 0, Rally)),
        Says("Ironskin Phial wraps You in a 80 HP barrier.", "Ironskin Phial wraps you in an 80 HP barrier.", new BarrierRaised(You, 80, Worn("ironskin-phial"))),
        Says("Mira Fenwick's Warden's Bell rings: You gains a 50 HP barrier.", "Warden's Bell rings: you gain a 50 HP barrier.", new BarrierRaised(You, 50, Worn("wardens-bell"))),
        Says("Banner of Kings rises over You's side: +10% damage and +5% Armor for the battle.", "Banner of Kings rises over your side: +10% damage and +5% Armor for the battle.", new BannerRaised(You, BattleSide.Party, 10, 5, Worn("banner-of-kings"))),
        Says("Banner of Kings rises over Enemy 1's side: +10% damage and +5% Armor for the battle.", "Banner of Kings rises over the enemies' side: +10% damage and +5% Armor for the battle.",
            new BannerRaised(Foe, BattleSide.Enemies, 10, 5, Worn("banner-of-kings"))),

        // What gathers and is let go.
        Says("Exalted Quasar Jet releases its gathered light: +20% damage.", "Exalted Quasar Jet releases its gathered light: +20% damage.",
            new PowerReleased(You, 20, new(CauseKind.Item, "weapon-masterwork-quasar-jet-40-rtmyt-abrei-rtrei-s1", "Exalted Quasar Jet"))),
        Says("You releases Flawless Seventh Cycle: +20% damage (2 charges).", "You release Flawless Seventh Cycle: +20% damage (2 charges).",
            new PowerReleased(You, 20, new(CauseKind.Item, "armor-masterwork-seventh-cycle-40-hmmyt-hmslk-hmbor-s1", "Flawless Seventh Cycle"))),
        Says("You releases Flawless Seventh Cycle: +200% damage (7 charges).", "You release Flawless Seventh Cycle: +200% damage (7 charges).",
            new PowerReleased(You, 200, new(CauseKind.Item, "armor-masterwork-seventh-cycle-40-hmmyt-hmslk-hmbor-s1", "Flawless Seventh Cycle"))),
        Says(None, "All Things Random strengthens your blow: +12.3% damage.", new PowerReleased(You, 12.345, Class("x", "All Things Random"))),
        Says("Phantom Step Anklet: You's next weapon attack deals +30% damage.", "Phantom Step Anklet: your next weapon attack deals +30% damage.", new AttackReadied(You, 30, new(CauseKind.Item, "x", "Phantom Step Anklet"))),
        Says("You's Fleeting Rootbark turns to Autumn.", "Your Fleeting Rootbark turns to Autumn.", new SeasonTurned(You, "Autumn", new(CauseKind.Item, "x", "Fleeting Rootbark"))),

        // Statuses, poisons and what else lasts.
        Says(None, "Bandit Captain is Burning for 3 turns.", Began(Foe, "status:burning", "Burning", Status("burning"), 3, You)),
        Says(None, "You are Cracked (2×) for 1 turn.", Began(You, "status:cracked", "Cracked", Status("cracked", 2), 1, Foe)),
        Says(None, "Bandit Captain is Shocked.", Began(Foe, "status:shocked", "Shocked", Status("shocked"), null, You)),
        Says(None, "Bandit Captain is Thawed for 1 turn.", Began(Foe, "status:thawed", "Thawed", new BattleEffect.StatusWard(["frozen"]) { LostTurnsDontCount = true }, 1)),
        Says(None, "Bandit Captain suffers 5 Fire damage from Burning.", Lost(Foe, 5, Lasting("status:burning", "Burning"), You, element: "fire"), new EffectEnded(Foe, new("status:burning", "Burning", Status("burning")))),
        Says("You suffers 5 poison damage.", "You suffer 5 poison damage (2 absorbed).", Lost(You, 5, Lasting("poison:enemy-1", "Venom"), Foe, 2, "nature"), new EffectEnded(You, new("poison:enemy-1", "Venom", new BattleEffect.Poison(5)))),
        Says("You loses 5 HP to Burning Brand.", "You lose 5 HP to Burning Brand.", Lost(You, 5, Lasting("artifact-burn:enemy-1", "Burning Brand"), Foe, element: "fire")),
        Says("Enemy 1 loses HP to Burning Brand.", "Bandit Captain loses 5 HP to Burning Brand (3 absorbed).", Lost(Foe, 5, Lasting("artifact-burn:player", "Burning Brand"), You, 3, "fire")),
        Says("You loses 5 HP to Burning Brand.", "You lose 5 HP to Burning Brand (3 absorbed).", Lost(You, 5, Lasting("artifact-burn:enemy-1", "Burning Brand"), Foe, 3, "fire")),
        Says("You suffers 5 poison damage. / Panacea removes Venom from You.", "You suffer 5 poison damage. / Panacea removes Venom from you.", Lost(You, 5, Lasting("poison:enemy-1", "Venom"), Foe, element: "nature"), new EffectCured(You, new("poison:enemy-1", "Venom", new BattleEffect.Poison(5)), Pack("panacea"))),
        Says("You loses 40 HP as Berserker's Brew ends.", "You lose 40 HP as Berserker's Brew ends.",
            Lost(You, 40, Lasting("item:b", "Berserker's Brew")), new EffectEnded(You, new("item:b", "Berserker's Brew", new BattleEffect.DelayedLoss(20)))),
        Says("Enemy 1 loses HP as Berserker's Brew ends.", "Bandit Captain loses 40 HP as Berserker's Brew ends (3 absorbed).",
            Lost(Foe, 40, Lasting("item:b", "Berserker's Brew"), absorbed: 3), new EffectEnded(Foe, new("item:b", "Berserker's Brew", new BattleEffect.DelayedLoss(20)))),
        // HP above a raised maximum that falls back, and above one that is lowered.
        Says(None, "You lose 40 HP as Verdant Renewal ends.", new EffectEnded(You, new("spell:verdant-renewal", "Verdant Renewal", new BattleEffect.Held(new MaxHpPercent { Amount = 10 }))), Lost(You, 40, Lasting("spell:verdant-renewal", "Verdant Renewal"))),
        Says(None, "Bandit Captain gains Withering Touch for 2 turns. / Bandit Captain loses 40 HP to Withering Touch.",
            Began(Foe, "spell:withering-touch", "Withering Touch", new BattleEffect.Held(new MaxHpPercent { Amount = -10 }), 2, You), Lost(Foe, 40, Lasting("spell:withering-touch", "Withering Touch"))),
        Says("Burning Brand sets Enemy 1 burning.", "Burning Brand sets Bandit Captain burning.", Began(Foe, "artifact-burn:player", "Burning Brand", new BattleEffect.Burn(5), 2, You)),
        Says("Frostbound Ring slows You.", "Frostbound Ring slows you.", Began(You, "artifact-slow:enemy-1", "Frostbound Ring", new BattleEffect.AttributePercent(AttributeKeys.Speed, -10), 2, Foe)),
        Says("Venomglass Vial poisons Enemy 1.", "Venomglass Vial poisons Bandit Captain.", Began(Foe, "artifact-poison:player", "Venomglass Vial", new BattleEffect.Poison(0, 3), 3, You)),
        Says("Thunderhead Crown stuns Enemy 1.", "Thunderhead Crown stuns Bandit Captain.", Began(Foe, "artifact-stun:player", "Stunned", new BattleEffect.Stun(), 1, You)),
        Says("Shatter Stone cracks Enemy 1's Armor (2×).", "Shatter Stone cracks Bandit Captain's Armor (2×).", Began(Foe, "artifact-shred:player", "Shatter Stone", new BattleEffect.DefensePercent("armor", -10), 3, You)),
        Says("Warcry Horn: You's weapon power +20% for 3 turns.", "Warcry Horn: your weapon power is +20% for 3 turns.", Began(You, "artifact:player:warcry", "Warcry Horn", new BattleEffect.WeaponDamagePercent(20), 3, You)),
        Says("Rallying Banner Pin: You and every ally gain +6% to all attributes for 2 turns.", "Rallying Banner Pin: you and every ally gain +6% to all attributes for 2 turns.",
            Began(You, "artifact:player:rally", "Rallying Banner Pin", new BattleEffect.AttributePercent(null, 6), 2, You), Began(Mira, "artifact:player:rally", "Rallying Banner Pin", new BattleEffect.AttributePercent(null, 6), 2, You)),
        Says("Exalted Kugelblitz marks Enemy 1, Enemy 2: spells cost 20% more Mana.", "Kugelblitz marks Bandit Captain and Highway Bandit 1: spells cost 20% more Mana.",
            Began(Foe, "equipment:x:spell-cost-mark", "Kugelblitz", new BattleEffect.SpellCostPercent(-20), 1, You), Began(Other, "equipment:x:spell-cost-mark", "Kugelblitz", new BattleEffect.SpellCostPercent(-20), 1, You)),
        Says("Enemy 1 is marked by Exalted Claw of Beowulf for 2 turns.", "Bandit Captain is marked by Claw of Beowulf for 2 turns.", Began(Foe, "equipment:x:mark", "Claw of Beowulf", new BattleEffect.WeaponDamageTakenPercent(10), 2, You)),
        Says("Exalted First Comet stuns Enemy 1.", "First Comet stuns Bandit Captain.", Began(Foe, "equipment:x:stun", "First Comet", new BattleEffect.Stun(), 1, You)),
        Says("You attacks Enemy 1 with Longsword: 0 damage (critical). / Fletcher breaks 5% of Enemy 1's Armor (critical).", "You attack Bandit Captain with Longsword: 0 damage (critical). / Fletcher breaks 5% of Bandit Captain's Armor (critical) for 2 turns.",
            Lands(You, Foe, critical: true), Began(Foe, "equipment:x:armor-break:1", "Fletcher", new BattleEffect.DefensePercent("armor", -5), 2, You)),
        Says("Sealed Avalanche comes down: every enemy loses 20% Speed for 2 turns.", "Sealed Avalanche comes down: every enemy loses 20% Speed for 2 turns.",
            Began(Foe, "equipment:x:avalanche", "Sealed Avalanche", new BattleEffect.AttributePercent("speed", -20), 2, You), Began(Other, "equipment:x:avalanche", "Sealed Avalanche", new BattleEffect.AttributePercent("speed", -20), 2, You)),
        Says("Sealed Avalanche comes down: every enemy loses 20% Speed for 2 turns.", "Sealed Avalanche comes down: you and every ally lose 20% Speed for 2 turns.",
            Began(You, "equipment:x:avalanche", "Sealed Avalanche", new BattleEffect.AttributePercent("speed", -20), 2, Foe)),
        Says("You gains Barkskin Tonic for 1 turns.", "You gain Barkskin Tonic for 1 turn.", Began(You, "item:x", "Barkskin Tonic", new BattleEffect.DefensePercent("armor", 20), 1, You)),
        Says("You gains Elixir of Ascendance for 3 turns. (twice)", "You gain Elixir of Ascendance for 3 turns.",
            Began(You, "item:x", "Elixir of Ascendance", new BattleEffect.AttributePercent(null, 20), 3, You), Began(You, "item:x", "Elixir of Ascendance", new BattleEffect.SpellPowerPercent(20), 3, You)),
        Says("Berserker's Brew fades and takes its toll on You.", "Berserker's Brew fades and takes its toll on you.", Began(You, "Berserker's Brew:aftermath", "Berserker's Brew (toll)", new BattleEffect.DefensePercent("armor", -20), 2, You)),
        Says("Viper Flask poisons Enemy 1. / Enemy 1 gains Viper Flask for 2 turns.", "Viper Flask poisons Bandit Captain for 3 turns.", Began(Foe, "item:x", "Viper Flask", new BattleEffect.HealingPercent(-25), 2, You), Began(Foe, "item:x", "Viper Flask", new BattleEffect.Poison(12, 3), 3, You)),
        Says("Bulwark Potion wraps You in a 30 HP barrier. / You gains Bulwark Potion for 3 turns.", "Bulwark Potion wraps you in a 30 HP barrier.", Began(You, "item:x", "Bulwark Potion", new BattleEffect.DefensePercent("armor", 5), 3, You), Began(You, "item:x", "Bulwark Potion", new BattleEffect.TimedBarrier(30), 3, You)),
        Says("You gains Barkskin Tonic for 3 turns. / You gains Elixir of Ascendance for 2 turns.", "You gain Barkskin Tonic for 3 turns. / You gain Elixir of Ascendance for 2 turns.",
            Began(You, "item:x", "Barkskin Tonic", new BattleEffect.DefensePercent("armor", 20), 3, You), Began(You, "item:y", "Elixir of Ascendance", new BattleEffect.SpellPowerPercent(20), 2, You)),
        Says("Bulwark Potion wraps You in a 30 HP barrier.", "Bulwark Potion wraps you in a 30 HP barrier.", Began(You, "item:x", "Bulwark Potion", new BattleEffect.TimedBarrier(30), 3, You)),
        Says(None, "You, Mira Fenwick and Grey Wolf gain Rally the Line for 2 turns.",
            Began(You, "hero:rally", "Rally the Line", new BattleEffect.DamagePercent(10), 2, You), Began(Mira, "hero:rally", "Rally the Line", new BattleEffect.DamagePercent(10), 2, You),
            Began(Wolf, "hero:rally", "Rally the Line", new BattleEffect.DamagePercent(10), 2, You)),
        Says(None, "You and Mira Fenwick gain Rally the Line for 2 turns. / Grey Wolf gains Rally the Line for 3 turns.",
            Began(You, "hero:rally", "Rally the Line", new BattleEffect.DamagePercent(10), 2, You), Began(You, "hero:rally", "Rally the Line", new BattleEffect.SpellPowerPercent(10), 2, You),
            Began(Mira, "hero:rally", "Rally the Line", new BattleEffect.DamagePercent(10), 2, You), Began(Mira, "hero:rally", "Rally the Line", new BattleEffect.SpellPowerPercent(10), 2, You),
            Began(Wolf, "hero:rally", "Rally the Line", new BattleEffect.DamagePercent(10), 3, You)),
        Says(None, "Bandit Captain can't be healed for 2 turns.", Began(Foe, "spell:solar-condemnation", "Solar Condemnation", new BattleEffect.Held(new HealingDisabled()), 2, You)),
        // What a spell leaves waiting: a charge on a weapon, what the next spell gets, an answer, what comes at each of an enemy's turns.
        Says("You enchants their next melee attack with Knocked.", "Knocked charges your weapon for 1 attack.", Began(You, "spell:knocked", "Knocked", new BattleEffect.Charge(new(), Waiting) { Left = 1 }, null, You)),
        Says(None, "Flame Blade charges Mira Fenwick's weapon for 2 turns.", Began(Mira, "spell:flame-blade", "Flame Blade", new BattleEffect.Charge(new(), Waiting), 2, You)),
        Says(None, "Pierce In charges Bandit Captain's weapon for 3 attacks within 1 turn.", Began(Foe, "spell:pierce-in", "Pierce In", new BattleEffect.Charge(new(), Waiting) { Left = 3 }, 1, Foe)),
        Says(None, "Mana Focus waits for your next spell.", Began(You, "spell:mana-focus", "Mana Focus", new BattleEffect.NextSpell(new() { PowerPercent = 15 }, 0), 2, You)),
        Says("You gains Burning Cloak for 2 turns.", "You gain Burning Cloak for 2 turns.", Began(You, "spell:burning-cloak", "Burning Cloak", new BattleEffect.Trigger(new(), Waiting), 2, You)),
        Says(None, "Suffocate takes hold of Bandit Captain for 2 turns.", Began(Foe, "spell:suffocate", "Suffocate", new BattleEffect.Trigger(new(), Waiting) { Harms = true }, 2, You)),
        Says(None, "You can't be healed for 1 turn.", Began(You, "spell:solar-condemnation", "Solar Condemnation", new BattleEffect.Held(new HealingDisabled()), 1, Foe)),
        Says(None, "Bandit Captain can't flee for 2 turns.", Began(Foe, "spell:swirling-eddy", "Swirling Eddy", new BattleEffect.Held(new FleeDisabled()), 2, You)),
        Says(None, "You can't cast spells for 1 turn.", Began(You, "spell:aether-severance", "Aether Severance", new BattleEffect.Held(new SpellcastingDisabled()), 1, Foe)),
        Says(None, "No single-target attack or spell can reach you for 1 turn.", Began(You, "spell:shadow-step", "Shadow Step", new BattleEffect.Held(new Untargetable()), 1, You)),
        // Guards and wards (step A11): what they wait for, and what they do.
        Says(None, "Spellstop guards you against the next enemy spell within 3 turns.", Began(You, "spell:spellstop", "Spellstop", new BattleEffect.SpellGuard(0, 100), 3, You)),
        Says(None, "Arcane Intercept guards Mira Fenwick against the next enemy spell within 1 turn.", Began(Mira, "spell:x", "Arcane Intercept", NextSpells(-50, 1), 1, You)),
        Says(None, "Arcane Intercept guards you against the next 2 enemy spells within 3 turns.", Began(You, "spell:x", "Arcane Intercept", NextSpells(-50, 2), 3, You)),
        Says(None, "You gain Hexed Skin for 3 turns.", Began(You, "spell:x", "Hexed Skin", NextSpells(50, 1), 3, Foe)),
        Says(None, "You gain Hush for 3 turns.", Began(You, "spell:x", "Hush", NextSpells(-50, null), 3, You)),
        Says(None, "Aegis of Faith guards you against the next hit of more than 20% of your maximum HP within 3 turns.", Began(You, "spell:x", "Aegis of Faith", new BattleEffect.HitGuard(20), 3, You)),
        Says(None, "Aegis of Faith guards Mira Fenwick against the next hit within 3 turns.", Began(Mira, "spell:x", "Aegis of Faith", new BattleEffect.HitGuard(0), 3, You)),
        Says(None, "Tide Ward guards Mira Fenwick against the next debuff within 3 turns.", Began(Mira, "spell:x", "Tide Ward", new BattleEffect.DebuffGuard(), 3, You)),
        Says(None, "Dawn Shelter guards you against the next defeat within 2 turns.", Began(You, "spell:x", "Dawn Shelter", new BattleEffect.DeathGuard(20), 2, You)),
        Says(None, "Ice Mirror guards you against the next 2 attacks or spells aimed at you within 3 turns.", Began(You, "spell:x", "Ice Mirror", new BattleEffect.Images(50, 2), 3, You)),
        Says(None, "Ice Mirror guards Bandit Captain against the next attack or spell aimed at them within 3 turns.", Began(Foe, "spell:x", "Ice Mirror", new BattleEffect.Images(50, 1), 3, Foe)),
        Says(None, "Lightning Rod draws enemy Lightning spells to Mira Fenwick for 3 turns.", Began(Mira, "spell:x", "Lightning Rod", new BattleEffect.DrawSpells(["lightning"], -50, 20), 3, You)),
        Says(None, "Lodestone draws enemy spells to you for 1 turn.", Began(You, "spell:x", "Lodestone", new BattleEffect.DrawSpells(null, 0, 0), 1, You)),
        Says(None, "Bandit Captain is Burning for 3 turns. / Sunfire Brand passes 30% of the Fire damage Bandit Captain takes on to every other enemy for 3 turns.",
            Began(Foe, "status:burning", "Burning", Status("burning"), 3, You), Began(Foe, "spell:x", "Sunfire Brand", new BattleEffect.Link(null, 30, ["fire"], false), 3, You)),
        Says(None, "Sunfire Brand passes 30% of the Fire damage you take on to every ally for 3 turns.", Began(You, "spell:x", "Sunfire Brand", new BattleEffect.Link(null, 30, ["fire"], false), 3, Foe)),
        Says(None, "Blood Link passes 30% of the damage you take on to Bandit Captain for 3 turns.", Began(You, "spell:x", "Blood Link", new BattleEffect.Link(Foe, 30, null, false), 3, You)),
        Says(None, "Sanguine Bond moves 50% of the damage Mira Fenwick takes to you for 2 turns.", Began(Mira, "spell:x", "Sanguine Bond", new BattleEffect.Link(You, 50, null, true), 2, You)),
        Says(None, "Superconductor links Bandit Captain and Highway Bandit 1 for 3 turns: 30% of the Lightning damage one of them takes is dealt to the others too.",
            Began(Foe, "spell:x", "Superconductor", Chained, 3, You), Began(Other, "spell:x", "Superconductor", Chained, 3, You)),
        Says(None, "You gain Calm Within for 3 turns.", Began(You, "spell:x", "Calm Within", new BattleEffect.StatusWard(["off-balance"]), 3, You), Began(You, "spell:x", "Calm Within", new BattleEffect.Held(new SpeedLossImmune()), 3, You)),
        Says(None, "Bubble Shield wraps you in a 20 HP barrier.", Began(You, "spell:x", "Bubble Shield", new BattleEffect.TimedBarrier(20), 3, You), Began(You, "spell:x", "Bubble Shield", new BattleEffect.StatusWard(["burning"]), 3, You)),
        Says(None, "Spellstop swallows Fire Bolt: it does nothing to you.", new SpellStopped(You, Foe, FireBolt, false, Laid("Spellstop"))),
        Says(None, "Arcane Reversal turns Fire Bolt back on Bandit Captain.", new SpellStopped(You, Foe, FireBolt, true, Laid("Arcane Reversal"))),
        Says(None, "Lightning Rod draws Bandit Captain's Fire Bolt to Mira Fenwick.", new SpellDrawn(Mira, You, Foe, FireBolt, Laid("Lightning Rod"))),
        Says(None, "Bandit Captain strikes Ice Mirror instead of you.", new ImageStruck(You, Foe, new(CauseKind.Item, Sword, "Sword"), Laid("Ice Mirror"))),
        Says(None, "You strike Ice Mirror instead of Bandit Captain.", new ImageStruck(Foe, You, Rally, Laid("Ice Mirror"))),
        Says(None, "Fire Bolt strikes Ice Mirror instead of you.", new ImageStruck(You, Foe, FireBolt, Laid("Ice Mirror"))),
        Says(None, "Aegis of Faith turns the hit on you aside: nothing of it takes hold.", new HitStopped(You, Foe, Laid("Aegis of Faith"))),
        // What a barrier's end does comes after the blow that broke it.
        Says(None, "Bandit Captain attacks you: 3 damage (20 absorbed). / Prism Aegis deals 50 Basic damage to Bandit Captain.",
            new AttackBegan(Foe, You, 3), Lands(Foe, You), Cut(You, 3, Foe, absorbed: 20), Lost(Foe, 50, Cast("prism-aegis", "Prism Aegis"), You, element: "basic")),
        Says(None, "Tide Ward removes Burning from you.", new EffectCured(You, new("status:burning", "Burning", Status("burning")), Laid("Tide Ward"))),
        // A share of what somebody else takes, whether the link is still there or the battle is over and took it with it.
        Says(None, "Sunfire Brand passes 30% of the Fire damage Bandit Captain takes on to every other enemy for 3 turns. / Sunfire Brand passes 12 Fire damage on to Highway Bandit 1.",
            Began(Foe, "Sunfire Brand", "Sunfire Brand", new BattleEffect.Link(null, 30, ["fire"], false), 3, You), Lost(Other, 12, Laid("Sunfire Brand"), You, element: "fire") with { Shared = true }),
        Says(None, "Sanguine Bond passes 6 damage on to you.", Lost(You, 6, Laid("Sanguine Bond"), Foe) with { Shared = true }),
        Says(None, "You lose 6 HP to Sanguine Bond.", Lost(You, 6, Laid("Sanguine Bond"), Foe)),
        Says(None, "You gain Elemental Screen for 3 turns.", Began(You, "spell:elemental-screen", "Elemental Screen", new BattleEffect.Held(new IncomingElementDamagePercent { Amount = -20, Elements = ["fire"] }), 3, You)),
        Says(None, "You gain Watchtower for 2 turns.", Began(You, "watchtower", "Watchtower", new BattleEffect.DamagePercent(10), 2, You)),
        Says("You is stunned by Rally the Line.", "You are stunned by Rally the Line.", Began(You, "hero:rally:stun", "Stunned", new BattleEffect.Stun(), 1, Foe)),
        Says("You challenges Enemy 1 to a protected duel.", "You challenge Bandit Captain to a protected duel.", Began(You, "hero:x:duel", "Duel", new BattleEffect.Duel(Foe), 2, You), Began(Foe, "hero:x:duel", "Duel", new BattleEffect.Duel(You), 2, You)),
        Says("You guards Mira Fenwick with Interpose.", "You guard Mira Fenwick with Interpose.", Began(Mira, "hero:x:ward", "Interpose", new BattleEffect.Guarded(), 2, You)),
        Says(None, "Bandit Captain marks you with Hexbrand.", Began(You, "hero:x:mark", "Hexbrand", new BattleEffect.Mark(10, 0, false, 0, "hero:x"), null, Foe)),
        Says("You foretells that Enemy 1 will skill.", "You foretell that Bandit Captain will use a skill.", Began(Foe, "foretold:player", "Foretell", new BattleEffect.Foretold("skill", 20, 0, 1, 0), null, You)),
        Says("You correctly foretold Enemy 1's guard action and gains 20% Armor and Evasion.", "You correctly foretold Bandit Captain's defense and gain 20% Armor and Evasion.",
            new ForetellingTold(You, Foe, "defend", true, Rally), Began(You, "foretelling", "Foretell", new BattleEffect.DefensePercent("armor", 20), 1, You)),
        Says("Enemy 1 incorrectly foretold You's skill action and gains 10% Armor and Evasion.", "Bandit Captain incorrectly foretold what you would do.", new ForetellingTold(Foe, You, "skill", false, Rally)),
        Says("Paralytic Toxin stuns Enemy 1.", "Paralytic Toxin stuns Bandit Captain.", Began(Foe, "item:consumable-paralytic-toxin", "Stunned", new BattleEffect.Stun(), 1, You)),
        Says("Panacea removes Venom from You. / Panacea removes Venom from Mira Fenwick.", "Panacea removes Venom from you. / Panacea removes Venom from Mira Fenwick.", new EffectCured(You, new("x", "Venom", new BattleEffect.Poison(5)), Pack("panacea")),
            new EffectCured(You, new("y", "Venom", new BattleEffect.HealingPercent(-5)), Pack("panacea")), new EffectCured(Mira, new("x", "Venom", new BattleEffect.Poison(5)), Pack("panacea"))),
        Says("Cleansing Bead washes Poisoned from You.", "Cleansing Bead washes Venom from you.", new EffectCured(You, new("x", "Venom", new BattleEffect.Poison(5)), Worn("cleansing-bead"))),
        Says("Panacea removes Venom, Hexed from You.", "Panacea removes Venom and Hexed from you.",
            new EffectCured(You, new("x", "Venom", new BattleEffect.Poison(5)), Pack("panacea")), new EffectCured(You, new("y", "Hexed", Status("hexed")), Pack("panacea"))),
        Says("Panacea finds nothing to cure on You.", "Panacea finds nothing to cure on you.", new NothingToCure(You, Pack("panacea"))),
        Says("Miracle finds no debuff to remove from You.", "Miracle finds no debuff to remove from you.", new NothingToCure(You, Class("x", "Miracle"))),
        Says(None, "Panacea frees you: no AP lost on your next turn.", new LossesLifted(You, new(1), Pack("panacea"))),
        Says("You attacks Enemy 1 with Longsword: 0 damage. / You unravels Barkskin Tonic.", "You attack Bandit Captain with Longsword: 0 damage. / You unravel Bandit Captain's Barkskin Tonic.", Lands(You, Foe), new EffectDispelled(Foe, new("x", "Barkskin Tonic", new BattleEffect.DamagePercent(5)), Class("x", "Unravel"))),
        Says(None, "Bandit Captain activates Unravel. / Bandit Captain unravels your Barkskin Tonic.", new SkillUsed(Foe, You, Class("x", "Unravel"), 2), new EffectDispelled(You, new("x", "Barkskin Tonic", new BattleEffect.DamagePercent(5)), Class("x", "Unravel"))),
        Says(None, "Dispel Magic finds no buff to end on Bandit Captain.", new NothingToDispel(Foe, Cast("dispel-magic", "Dispel Magic"))),
        Says(None, "Dispel Magic finds no buff to end on you.", new NothingToDispel(You, Cast("dispel-magic", "Dispel Magic"))),
        Says(None, "Oblivion Needle unravels Bandit Captain's Barkskin Tonic.", new EffectDispelled(Foe, new("x", "Barkskin Tonic", new BattleEffect.DamagePercent(5)), Cast("oblivion-needle", "Oblivion Needle"))),
        Says(None, "Umbral Hook steals Bandit Captain's Barkskin Tonic: you have it for 2 turns.", Taken(Foe, You, "x"), Has(You, "x", 2)),
        Says(None, "Umbral Hook steals your Barkskin Tonic: Bandit Captain has it now.", Taken(You, Foe, "x"), Has(Foe, "x", null)),
        // Its first source's own sentence isn't said of the thief, and a source without one is told all the same.
        Says(None, "Umbral Hook steals Bandit Captain's Barkskin Tonic: Mira Fenwick has it for 1 turn.", Taken(Foe, Mira, "artifact:enemy-1:rally"), Has(Mira, "artifact:enemy-1:rally", 1)),
        Says(None, "Umbral Hook steals Bandit Captain's Barkskin Tonic: you have it for 3 turns.", Taken(Foe, You, "equipment:x:damage-buff"), Has(You, "equipment:x:damage-buff", 3)),
        // Of one source it is one sentence; of two who had it, two.
        Says(None, "Umbral Hook steals Bandit Captain's Barkskin Tonic: you have it for 4 turns.", Taken(Foe, You, "x"), Has(You, "x", 2), Taken(Foe, You, "x"), Taken(Foe, You, "x"), Has(You, "x", 4)),
        Says(None, "Umbral Hook steals Bandit Captain's Barkskin Tonic: you have it for 2 turns. / Umbral Hook steals Highway Bandit 1's Barkskin Tonic: you have it for 2 turns.",
            Taken(Foe, You, "x"), Has(You, "x", 2), Taken(Other, You, "x"), Has(You, "x", 2)),
        // The thief has a better one already.
        Says(None, "Umbral Hook unravels Bandit Captain's Barkskin Tonic. / You gain Barkskin Tonic for 2 turns.", Taken(Foe, You, "x"), Has(You, "y", 2)),
        Says(None, "Umbral Hook unravels Bandit Captain's Barkskin Tonic.", Taken(Foe, null, "x"), Taken(Foe, null, "x")),
        Says(None, "Umbral Hook steals Bandit Captain's Barkskin Tonic: you have it for 2 turns. / Umbral Hook unravels Bandit Captain's Barkskin Tonic. / Mira Fenwick gains Barkskin Tonic for 2 turns.",
            Taken(Foe, You, "x"), Has(You, "x", 2), Taken(Foe, null, "x"), Has(Mira, "x", 2)),
        Says(None, "Unravel unravels your Barkskin Tonic.", new EffectDispelled(You, new("x", "Barkskin Tonic", new BattleEffect.DamagePercent(5)), Class("x", "Unravel"))),
        Says("Enemy 1 resists the stun from Paralytic Toxin.", "Bandit Captain resists the stun from Paralytic Toxin.", new EffectRefused(Foe, new("x", "Stunned", new BattleEffect.Stun()), Pack("paralytic-toxin"))),
        Says(None, "Bandit Captain can't be Frozen.", new EffectRefused(Foe, new("x", "Frozen", Status("frozen")), Rally)),
        Says("Enemy 1 shrugs off Viper Flask.", "Bandit Captain shrugs off Viper Flask.", new EffectRefused(Foe, new("x", "Viper Flask", new BattleEffect.Poison(5)), Pack("viper-flask")), new EffectRefused(Foe, new("x", "Viper Flask", new BattleEffect.HealingPercent(-25)), Pack("viper-flask"))),
        Says("Rootbind Net roots Enemy 1: 1 AP lost on their next turn.", "Rootbind Net roots Bandit Captain: 1 AP lost on their next turn.", new LossAwaits(Foe, 1, ActionPointLoss.Roots, new(CauseKind.Item, "x", "Rootbind Net"))),
        Says(None, "Sonic Clap staggers you: 1 AP lost on your next turn.", new LossAwaits(You, 1, ActionPointLoss.Stagger, Class("x", "Sonic Clap"))),
        Says(None, "You set off Topple on Bandit Captain (Off-Balance): +30% damage. / Topple staggers Bandit Captain: 2 AP lost on their next turn.",
            new ElementsReacted(You, Foe, new(CauseKind.Reaction, "topple", "Topple"), ["off-balance"], 30), new LossAwaits(Foe, 2, ActionPointLoss.Stagger, new(CauseKind.Reaction, "topple", "Topple"))),
        Says(None, "You set off Steam on Bandit Captain (Burning). / Steam deals 30 Fire damage to Bandit Captain.",
            new ElementsReacted(You, Foe, new(CauseKind.Reaction, "steam", "Steam"), ["burning"], 0), Lost(Foe, 30, new(CauseKind.Reaction, "steam", "Steam"), You, element: "fire")),
        Says("Enemy 1 resists Rootbind Net's binding.", "Bandit Captain resists Rootbind Net's binding.", new LossRefused(Foe, ActionPointLoss.Roots, new(CauseKind.Item, "x", "Rootbind Net"))),
        Says(None, "You shrug off Sonic Clap.", new LossRefused(You, ActionPointLoss.Stagger, Class("x", "Sonic Clap"))),

        // Said by what brought it, or by an icon alone.
        Says("You's Fleeting Rootbark turns to Autumn.", "Your Fleeting Rootbark turns to Autumn.", new SeasonTurned(You, "Autumn", new(CauseKind.Item, "x", "Fleeting Rootbark")), Began(You, "wearer-season", "Autumn", new BattleEffect.DamagePercent(10), null, You)),
        Says(None, "", Began(You, "wraithguard:protection", "Wraithguard", new BattleEffect.DamageTakenPercent(-10), null, You)),
        Says(None, "", Began(You, "foretelling", "Foretell", new BattleEffect.DefensePercent("armor", 20), 1, You)),
        Says(None, "", Began(Foe, "poison:player", "Venom", new BattleEffect.Poison(5), 3, You)),
        Says(None, "", Began(You, "echo", "Echo Strike", new BattleEffect.DamagePercent(10), 1, You)),
        Says(None, "", Began(You, "equipment:x:slayer", "Royal Trident", new BattleEffect.AttributePercent(null, 5), 1, You)),
        Says(None, "", new KillCredited(You, Foe, 2)),
        Says(None, "", new EscapeTried(You, 45, true, 4)),
        Says("Exalted Balancer spreads 6 damage from You over 1 ally.", "Exalted Balancer spreads 6 damage from you over 1 ally.", new BurdenShared(You, 6, 6, 1, false, Balancer with { Name = "Exalted Balancer" }), Lost(Mira, 6, Balancer)),

        // Reactions of the elements: what one ends and does is in its line.
        Says(None, "You set off Melt on Bandit Captain (Chilled): +40% damage. / Scorch deals 14 Fire damage to Bandit Captain.", new ElementsReacted(You, Foe, new(CauseKind.Reaction, "melt", "Melt"), ["chilled"], 40),
            new EffectCured(Foe, new("status:chilled", "Chilled", Status("chilled")), new(CauseKind.Reaction, "melt", "Melt")), Lost(Foe, 14, new(CauseKind.Item, "spell", "Scorch"), You, element: "fire")),
        Says(None, "Bandit Captain sets off Resonance on you (Soaked and Rooted).", new ElementsReacted(Foe, You, new(CauseKind.Reaction, "resonance", "Resonance"), ["soaked", "rooted"], 0)),

        // What is used.
        Says("You throws Viper Flask at Enemy 1. / Viper Flask poisons Enemy 1. / Enemy 1 gains Viper Flask for 3 turns.", "You throw Viper Flask at Bandit Captain. / Viper Flask poisons Bandit Captain for 3 turns.",
            new ItemUsed(You, Foe, Pack("viper-flask"), 4), Began(Foe, "item:x", "Viper Flask", new BattleEffect.Poison(12, 3), 3, You), Began(Foe, "item:x", "Viper Flask", new BattleEffect.HealingPercent(-25), 3, You)),
        Says("You throws Plague Bomb among the enemies.", "You throw Plague Bomb among the enemies.", new ItemUsed(You, null, Pack("plague-bomb"), 4)),
        Says("You restores 0 HP with Potion of Health.", "You use Potion of Health to no effect.", new ItemUsed(You, You, Pack("potion-of-health"), 4)),
        Says("You places Spring Trap around Mira Fenwick.", "You place Spring Trap around Mira Fenwick.", new ItemUsed(You, Mira, Pack("spring-trap"), 4), Began(Mira, "trap:x", "Spring Trap", new BattleEffect.Trap(TrapKind.Spring, 12), null, You)),
        Says("You places Spring Trap.", "You place Spring Trap.", Began(You, "trap:x", "Spring Trap", new BattleEffect.Trap(TrapKind.Spring, 12), null, You)),
        Says("Spring Trap triggers against Enemy 1 and deals 12 damage.", "Spring Trap triggers against Bandit Captain and deals 12 damage.", Sprung(TrapKind.Spring, "Spring Trap"), Lost(Foe, 12, Trap("Spring Trap"), You)),
        Says("Spell Rune Trap prevents 6 damage and deals 6 damage to Enemy 1.", "Spell Rune Trap prevents 6 damage and deals 6 damage to Bandit Captain.", Sprung(TrapKind.SpellRune, "Spell Rune Trap"),
            new DamageSoftened(You, 6, Trap("Spell Rune Trap")), Lost(Foe, 6, Trap("Spell Rune Trap"), You)),
        Says("Tripwire trips Enemy 1: 1 AP lost on its next turn.", "Tripwire trips Bandit Captain: 2 AP lost on their next turn.", Sprung(TrapKind.Tripwire, "Tripwire"), new LossAwaits(Foe, 2, ActionPointLoss.Traps, Trap("Tripwire"))),
        Says("Weighted Net entangles Enemy 1: stunned for 1 turn.", "Weighted Net entangles Bandit Captain: stunned for 1 turn.", Sprung(TrapKind.WeightedNet, "Weighted Net"), Began(Foe, "trap:player:net-stun", "Stunned", new BattleEffect.Stun(), 1, You)),
        Says("Enemy 1 tears free of Weighted Net.", "Bandit Captain tears free of Weighted Net.", Sprung(TrapKind.WeightedNet, "Weighted Net"), new EffectRefused(Foe, new("trap:player:net-stun", "Stunned", new BattleEffect.Stun()), Trap("Weighted Net"))),
        Says("Frost Glyph freezes Enemy 1: Speed −25% for 2 turns.", "Frost Glyph freezes Bandit Captain: Speed −25% for 2 turns.", Sprung(TrapKind.FrostGlyph, "Frost Glyph"),
            Began(Foe, "trap:player:frost-glyph", "Frost Glyph", new BattleEffect.AttributePercent("speed", -25), 2, You)),
        Says("Enemy 1 shrugs off Frost Glyph.", "Bandit Captain shrugs off Frost Glyph.", Sprung(TrapKind.FrostGlyph, "Frost Glyph"), new EffectRefused(Foe, new("trap:player:frost-glyph", "Frost Glyph", new BattleEffect.AttributePercent("speed", -25)), Trap("Frost Glyph"))),
        Says("Smoke Trap bursts around You: You, Mira Fenwick gain +20% Evasion until You's next turn.", "Smoke Trap bursts around you: you and Mira Fenwick gain +20% Evasion until your next turn.", Sprung(TrapKind.Smoke, "Smoke Trap"),
            Began(You, "trap:player:smoke", "Smoke Trap", new BattleEffect.DefensePercent("evasion", 20), null, You), Began(Mira, "trap:player:smoke", "Smoke Trap", new BattleEffect.DefensePercent("evasion", 20), null, You)),
        Says("Gravity Well collapses: every enemy loses 1 AP on its next turn.", "Gravity Well collapses: every enemy loses 1 AP on their next turn.", Sprung(TrapKind.GravityWell, "Gravity Well"),
            new LossAwaits(Foe, 1, ActionPointLoss.Traps, Trap("Gravity Well")), new LossAwaits(Other, 1, ActionPointLoss.Traps, Trap("Gravity Well"))),
        Says("You uses Guard until their next turn.", "You use Guard until your next turn.", new StanceTaken(You, Stance.Guard, 3), Began(You, "stance", "Guard", new BattleEffect.Stanced(Stance.Guard), 1, You)),
        Says("Enemy 1 uses Evade until their next turn.", "Bandit Captain uses Evade until their next turn.", new StanceTaken(Foe, Stance.Evade, 3)),
        Says("You uses Evade until their next turn.", "You use Evade until your next turn.", new StanceTaken(You, Stance.Evade, 1) { Again = true }),
        Says("You activates Rally the Line (3 AP).", "You activate Rally the Line (20 Mana, 3 AP).", new SkillUsed(You, null, Rally, 2), new ManaLost(You, 20, Rally, You)),
        Says(None, "You stop Rally the Line.", new SkillStopped(You, Rally), new SkillEnded(You, Rally)),
        Says(None, "Mira Fenwick stops Rally the Line.", new SkillStopped(Mira, Rally), new SkillEnded(Mira, Rally)),
        Says("You uses 6-sided Luck and rolls 3. The skill remains ready.", "You use 6-sided Luck and roll 3. The skill remains ready.", new SkillUsed(You, null, Class("hero:luck"), 5), new DieRolled(You, 3, 6, Class("hero:luck"))),
        Says("Enemy 1 uses 6-sided Luck and rolls 6. Their next attack is a guaranteed critical hit.", "Bandit Captain uses 6-sided Luck and rolls 6. Their next attack is a guaranteed critical hit.", new DieRolled(Foe, 6, 6, Class("hero:luck"))),
        Says(None, "You use Loaded Die and roll 6.", new DieRolled(You, 6, 6, Class("hero:die"))),
        Says(None, "You activate Rally the Line (3 AP). / Rally the Line: your other skills are ready again.", new SkillUsed(You, null, Rally, 2), new SkillsRefreshed(You, Rally)),
        Says("Enemy 1 falls. / Rally the Line refreshes after Enemy 1 is defeated.", "Bandit Captain falls. / Rally the Line refreshes after Bandit Captain is defeated.", new Fell(Foe, You), new SkillsRefreshed(You, Rally)),
        Says($"You steals {Rules.Items.Get(Sword)!.Name} from Enemy 1.", $"You steal {Rules.Items.Get(Sword)!.Name} from Bandit Captain.", new WeaponStolen(You, Foe, Sword, Rally)),
        Says("You changes the weather to Heavy Rain with Control Weather.", "You change the weather to Heavy Rain with Control Weather.", new WeatherSet(You, TestWeatherInBattle.Of("heavy-rain"), new(CauseKind.Item, "x", "Control Weather"))),
        Says("Enemy 1 changes the weather to Blizzard with Control Weather.", "Bandit Captain changes the weather to Blizzard with Control Weather.", new WeatherSet(Foe, TestWeatherInBattle.Of("blizzard"), new(CauseKind.Item, "x", "Control Weather"))),
        // Its end, whatever is back (GM5-155; the old game said nothing of it).
        Says(None, "The Heavy Rain passes.", new WeatherOver(TestWeatherInBattle.Of("heavy-rain"), null)),
        Says(None, "The Blizzard passes.", new WeatherOver(TestWeatherInBattle.Of("blizzard"), TestWeatherInBattle.Of("snowfall"))),
        Says("You summons Grey Wolf for 3 turns with Rally the Line.", "You summon Grey Wolf for 3 turns with Rally the Line.", new Summoned(Wolf, You, Rally)),
        Says("Mira Fenwick raises a vulnerable Battle Standard (1187 HP).", "Mira Fenwick raises a vulnerable Battle Standard (1187 HP).", new Summoned(Standard, Mira, Rally)),
        Says("You spends 50 Mana on Greater Hellish Rebuke, returning 12 Fire damage to Enemy 1.", "You spend 50 Mana on Greater Hellish Rebuke, returning 12 Fire damage to Bandit Captain.",
            new Reacted(Rebuke), new ManaLost(You, 50, Rebuke.Item, You), Lost(Foe, 12, Rebuke.Item, You, element: "fire")),
        Says("You declines Greater Hellish Rebuke.", "You decline Greater Hellish Rebuke.", new ReactionDeclined(Rebuke)),
        Says("You fails to escape (45% chance).", "You fail to escape (45% chance).", new EscapeTried(You, 45, false, 4)),
        Says("You reads Enemy 1's intent: attack is most likely right now.", "You read Bandit Captain's intent: an attack on you is most likely right now.", new IntentRead(You, Foe, ChoiceKind.Attack, null, You, Rally)),
        Says("You reads Enemy 1's intent: item is most likely right now.", "You read Bandit Captain's intent: Viper Flask on Mira Fenwick is most likely right now.", new IntentRead(You, Foe, ChoiceKind.Item, "consumable-viper-flask", Mira, Rally)),
        Says("You reads Enemy 1's intent: skill is most likely right now.", "You read Bandit Captain's intent: Rally the Line is most likely right now.", new IntentRead(You, Foe, ChoiceKind.Skill, "hero:rally", Foe, Rally)),
        Says("You reads Enemy 1's intent: spell is most likely right now.", "You read Bandit Captain's intent: a spell on you is most likely right now.", new IntentRead(You, Foe, ChoiceKind.Spell, "x", You, Rally)),
        Says("You reads Enemy 1's intent: Guard is most likely right now.", "You read Bandit Captain's intent: Guard is most likely right now.", new IntentRead(You, Foe, ChoiceKind.Stance, "Guard", null, Rally)),
        Says("You reads Enemy 1's intent: meditate is most likely right now.", "You read Bandit Captain's intent: Meditate is most likely right now.", new IntentRead(You, Foe, ChoiceKind.Meditate, null, null, Rally)),
        Says("You reads Enemy 1's intent: end turn is most likely right now.", "You read Bandit Captain's intent: the end of their turn is most likely right now.", new IntentRead(You, Foe, null, null, null, Rally)),

        // What it brings.
        Says("Bandit Captain grants 20 EXP and 3 Silver.", "Bandit Captain grants 20 EXP and 3 Silver.", new Paid(Foe, 20, 3)),
        Says("You earns a victory with no living ally remaining.", "You earn a victory with no living ally remaining.", new WonAlone(You)),
        Says("You finishes combat without taking damage.", "You finish combat without taking damage.", new WonUnhurt(You)),
        Says("Mira Fenwick finishes combat without taking damage.", "Mira Fenwick finishes combat without taking damage.", new WonUnhurt(Mira)),
    ];

    static Reaction Rebuke => new(You, Foe, new(CauseKind.Item, "weapon-masterwork-hellish-rebuke-40-hmrub3-hfsta-elred", "Greater Hellish Rebuke"), 30, 12, "fire", 50);
    static Cause Laid(string name) => new(CauseKind.Effect, name, name);
    static BattleEffect.Held NextSpells(double percent, int? spells) => new(new IncomingAttackDamagePercent { Amount = percent, AttackKinds = ["spell"] }, spells);
    static BattleEffect.Link Chained => new(null, 30, ["lightning"], false) { Linked = true };
    static Cause Trap(string name) => new(CauseKind.Effect, $"trap:{You}", name);
    static TrapSprung Sprung(TrapKind kind, string name) => new(You, Foe, kind, Trap(name));
    static BattleEffect.Status Status(string id, int stacks = 1) => new(id, BattleElementsRecordTests.Game.Statuses[id], stacks, 1, 0, []);

    static IEnumerable<string> Told(IEnumerable<BattleEvent> happened) => BattleStory.Tell(Field(), [.. happened]).Select(line => line.Text);

    [Fact]
    public void EachEventIsToldInASentence()
    {
        var wrong = Table.Where(entry => !Told(entry.Happened).SequenceEqual(entry.Lines)).Select(entry => $"{string.Join(" / ", entry.Lines)}\n    told: {string.Join(" / ", Told(entry.Happened))}").ToList();
        Assert.True(wrong.Count == 0, $"{wrong.Count} of {Table.Count} differ\n{string.Join("\n", wrong)}");
    }

    /// <summary>GM5-155: the end of a weather somebody made, in one form for every kind; not told where the place's own is the same and goes on.</summary>
    [Fact]
    public void EveryWeatherPassesInAWord()
    {
        Assert.Equal(["The Clear Weather passes.", "The Overcast passes.", "The Light Rain passes.", "The Heavy Rain passes.", "The Torrential Rain passes.", "The Thunderstorm passes.", "The Fog passes.", "The Gale passes.",
            "The Snowfall passes.", "The Blizzard passes.", "The Drought passes.", "The Sandstorm passes.", "The Hail passes.", "The Frost passes.", "The Ashfall passes.", "The Heavy Ash passes.", "The Abyssal Gloom passes.",
            "The Spore Bloom passes.", "The Marsh Miasma passes.", "The Mana Storm passes.", "The Aurora passes.", "The Blood Moon passes.", "The Starfall passes."],
            TestWeatherInBattle.Kinds.Keys.SelectMany(kind => Told([new WeatherOver(TestWeatherInBattle.Of(kind), null)])));
        Assert.Empty(Told([new WeatherOver(TestWeatherInBattle.Of("fog") with { By = You, Ends = 3 }, TestWeatherInBattle.Of("fog"))]));
        // A mod's, whose name has its article or somebody's name in it.
        Assert.Equal(["The Long Night passes.", "Hadar's Hunger passes."], Told([.. new[] { "The Long Night", "Hadar's Hunger" }.Select(name => new WeatherOver(new("x", name, new()), null))]));
        // Another over it says so itself; one told change is enough.
        var (battle, control) = (Field(), new Cause(CauseKind.Item, "x", "Control Weather"));
        var changed = battle.Happened(() =>
        {
            battle.SetWeather(battle.Find(You)!, TestWeatherInBattle.Of("gale"), 3, control);
            battle.SetWeather(battle.Find(You)!, TestWeatherInBattle.Of("hail"), 3, control);
        });
        Assert.Equal(["You change the weather to Gale with Control Weather.", "You change the weather to Hail with Control Weather."], BattleStory.Tell(battle, changed).Select(line => line.Text));
    }

    /// <summary>GM5-133: a number is part of a name, of a Battle Standard's too. A battle begins against so many of a name, whoever of that name has come since.</summary>
    [Fact]
    public void ANumberIsPartOfTheName()
    {
        static Fighter One(string id, string name, BattleSide side, string? summonedBy = null, string? calledAs = null) =>
            new(id, name, side, ClassScenes.One(id, side, 50).Sheet) { SummonedBy = summonedBy, CalledAs = calledAs };
        static string[] Told(IEnumerable<Fighter> others, params BattleEvent[] happened) =>
            [.. BattleStory.Tell(new(Rules, [One(You, "Noor", BattleSide.Party), One(Mira, "Mira Fenwick", BattleSide.Party), .. others], () => 0.5), happened).Select(line => line.Text)];

        Fighter[] raised = [One("summon-1", "Battle Standard", BattleSide.Party, You, Battle.StandardId), One("summon-2", "Battle Standard", BattleSide.Party, Mira, Battle.StandardId)];
        var hp = BattleTexts.Number(new Battle(Rules, [One("summon-1", "", BattleSide.Party)]).Fighters[0].MaxHp!.Value);
        Assert.Equal([$"You raise a vulnerable Battle Standard 1 ({hp} HP).", "Mira Fenwick's Battle Standard 2 collapses."],
            Told([.. raised, One(Foe, "Bandit", BattleSide.Enemies)], new Summoned("summon-1", You, Rally), new Fell("summon-2", Foe)));

        Fighter Of(string id, bool summoned = false) => One(id, "Grey Wolf", summoned ? BattleSide.Party : BattleSide.Enemies, summoned ? You : null);
        Assert.Equal(["Combat begins against Grey Wolf.", "You summon Grey Wolf 2 with Rally the Line.", "Grey Wolf 2 attacks Grey Wolf 1 with Longsword: 23 damage.", "Grey Wolf 1's turn — 5 AP."],
            Told([Of(Foe), Of(Wolf, summoned: true)], new BattleBegan(), new Summoned(Wolf, You, Rally), Lands(Wolf, Foe), Cut(Foe, 23, Wolf), new TurnBegan(Foe, 5)));
        Assert.Equal(["Combat begins against Grey Wolf ×2, Bandit."], Told([Of(Foe), One("enemy-2", "Bandit", BattleSide.Enemies), Of("enemy-3")], new BattleBegan()));
    }

    /// <summary>What a spell's button says (GM7 step A8; the picker that shows it is step C3's): that it is cast, or why it can't be.</summary>
    [Fact]
    public void ASpellsButtonSaysWhyItCannotBeCast()
    {
        var battle = Field();
        string Says(Refusal? why, string target = Spell.Enemy) => BattleTexts.Cast(new() { Target = target }, why, battle);
        Assert.Equal("Cast", Says(null));
        Assert.Equal(["Choose an enemy", "Choose yourself or an ally", "Choose an ally", "Choose a fallen ally", "Choose yourself or an ally", "Choose an enemy, yourself or an ally"],
            new[] { Spell.Enemy, Spell.Ally, Spell.OtherAlly, Spell.FallenAlly, Spell.AnyAlly, Spell.EnemyOrAlly }.Select(target => Says(Refusal.NoTarget, target)));
        Assert.Equal(["You don't know this spell", "Only others can cast it", "Your race can't cast spells", "No second target", "No defeated enemy", "Its creature isn't in the game yet",
            "Summon already active", "It can't be cast yet", "Not enough AP", "Not enough Mana", "Not enough HP"],
            new[] { Refusal.NotItsSpell, Refusal.OthersSpell, Refusal.RaceCannotCast, Refusal.NoSecondTarget, Refusal.NoFallenEnemy, Refusal.NoSuchCreature,
                Refusal.TooManySummons, Refusal.SpellUnfinished, Refusal.TooFewActionPoints, Refusal.TooLittleMana, Refusal.TooFewHp }.Select(why => Says(why)));
        // Those of every action, in their words.
        Assert.Equal(["Answer the question first", "A class or a skill forbids it", "It isn't your turn"], new[] { Refusal.AnswerFirst, Refusal.Forbidden, Refusal.NotItsTurn }.Select(why => Says(why)));
        // What keeps the one whose turn it is from casting, and from fleeing, by its name (step A24).
        void Bears(string name, Effect effect) => battle.Current!.Effects = [new($"spell:{name}", name, new BattleEffect.Held(effect))];
        Bears("Aether Severance", new SpellcastingDisabled());
        Assert.Equal((Refusal.Forbidden, null, "Aether Severance forbids it"), (battle.WhyNotCast("test-spell"), battle.WhyNotRun, Says(Refusal.Forbidden)));
        Bears("Swirling Eddy", new FleeDisabled());
        Assert.Equal((Refusal.HeldFast, "Swirling Eddy keeps you from fleeing"), (battle.WhyNotRun, BattleTexts.Why(Refusal.HeldFast, battle, Battle.RunCost, ActionRestriction.Run)));
    }

    /// <summary>A raised maximum takes HP as it ends, a lowered one as it comes, which its bearer still has then (GM7 step A24).</summary>
    [Fact]
    public void ALoweredMaximumTakesHpAsItComes()
    {
        var battle = Field();
        TimedEffect Of(double amount) => new("spell:touch", "Withering Touch", new BattleEffect.Held(new MaxHpPercent { Amount = amount }));
        string Told(TimedEffect bears)
        {
            battle.Find(Foe)!.Effects = [bears];
            return string.Join(" / ", BattleStory.Tell(battle, [Lost(Foe, 40, Lasting("spell:touch", "Withering Touch"))]).Select(line => line.Text));
        }
        Assert.Equal(("Bandit Captain loses 40 HP to Withering Touch.", "Bandit Captain loses 40 HP as Withering Touch ends."), (Told(Of(-10)), Told(Of(10))));
    }

    // What says nothing in the log, and where a player sees it instead.
    static readonly Dictionary<Type, string> Silent = new()
    {
        [typeof(AttackBegan)] = "its strikes tell it",
        [typeof(EffectEnded)] = "its icon goes, and its line on the card",
        [typeof(Charged)] = "the card counts the charges, and what they are let go for has a sentence",
        [typeof(ReactionOffered)] = "the window asks",
        [typeof(SkillEnded)] = "its icon goes",
    };

    /// <summary>
    /// A new event needs a sentence in the table or a reason above. It has a sentence if one of the table's would be another without it, so one that is told
    /// with others counts too.
    /// </summary>
    [Fact]
    public void EveryEventHasASentenceOrAReasonWhyNot()
    {
        var all = typeof(BattleEvent).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(BattleEvent))).ToList();
        bool HasOne(Type type) => type == typeof(BattleEnded) || Table.Any(entry => entry.Happened.Any(type.IsInstanceOfType) && !Told(entry.Happened.Where(one => !type.IsInstanceOfType(one))).SequenceEqual(entry.Lines));
        Assert.Equal([], all.Where(type => !HasOne(type) && !Silent.ContainsKey(type)).Select(type => type.Name));
        // What once had a reason and is told now loses the reason.
        Assert.Equal([], Silent.Keys.Where(type => type != typeof(EffectEnded) && HasOne(type)).Select(type => type.Name));
        Assert.Empty(Silent.Keys.SelectMany(type => Table.SelectMany(entry => entry.Happened).Where(type.IsInstanceOfType).Take(1)).SelectMany(one => Told([one])));
    }

    /// <summary>A line's colour is its event's, and never read from its words (GM5-P2): an artifact called "Second Chance Locket" heals nobody.</summary>
    [Fact]
    public void ALinesKindIsItsEvents()
    {
        static LineKind Kind(BattleEvent one) => one switch
        {
            TurnBegan => LineKind.Turn,
            HpLost or StrikeLanded or StruckAgain or PowerReleased or Reacted or BurdenShared { Healing: false } or TrapSprung { Trap: TrapKind.Spring or TrapKind.SpellRune } => LineKind.Hit,
            HpRestored or ManaRestored or Meditated or KiRestored or BurdenShared => LineKind.Heal,
            ElementsReacted or Summoned or SpellCast or SpellCarried or SpellRepeated => LineKind.Spell,
            StrikeMissed or SpellMissed or SpellStopped or ImageStruck or EscapeTried => LineKind.Miss,
            Fell or KillCredited or WentHome => LineKind.Fall,
            _ => LineKind.Note,
        };
        Assert.Equal([], Table.SelectMany(entry => BattleStory.Tell(Field(), entry.Happened)).Where(line => line.Kind != Kind(line.With)).Select(line => $"{line.Kind}: {line.Text}"));
    }

    /// <summary>A line comes with the event that has its number, so the log never knows of a blow before the show does.</summary>
    [Fact]
    public void ALineIsToldWithTheEventThatSaysIt()
    {
        BattleEvent[] happened = [new AttackBegan(You, Foe, 3), Lands(You, Foe), new BarrierRaised(You, 5, Worn("wardens-bell")), Cut(Foe, 23, You), Cut(Other, 6, You), new Fell(Foe, You)];
        Assert.Equal([happened[2], happened[3], happened[4], happened[5]], BattleStory.Tell(Field(), happened).Select(line => line.With));
    }

    [Theory]
    [InlineData(BattleOutcome.Victory, "Victory — all enemies defeated.")]
    [InlineData(BattleOutcome.Defeat, "Defeat — your party has fallen.")]
    public void TheEndIsToldAsTheHeaderSaysIt(BattleOutcome outcome, string line)
    {
        var (hero, foe) = (Hero(), ClassScenes.Foe());
        var battle = new Battle(Rules, [hero, foe], () => 0.5);
        battle.Start();
        (outcome == BattleOutcome.Victory ? foe : hero).Sheet = (outcome == BattleOutcome.Victory ? foe : hero).Sheet with { Hp = 1 };
        IReadOnlyList<BattleEvent> happened = [];
        for (var i = 0; i < 40 && battle.Outcome is null; i++)
            happened = battle.ActionPoints >= 3 && (battle.Current == hero) == (outcome == BattleOutcome.Victory) ? battle.Attack(battle.Current == hero ? foe : hero) : battle.EndTurn();
        Assert.Equal(outcome, battle.Outcome);
        var told = BattleStory.Tell(battle, happened).Single(one => one.With is BattleEnded);
        Assert.StartsWith(line, told.Text);
        Assert.Equal((LineKind.Result, BattleTexts.Result(battle)), (told.Kind, told.Text));
    }
}
