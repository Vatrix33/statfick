using Statventure.Game.Data.Actors;
using Statventure.Game.Data.Battles;
using Statventure.Game.Data.Effects;
using Statventure.Game.Data.Items;

namespace Statventure.Game.Tests;

/// <summary>
/// What the tests of the elements' statuses and reactions share (GM5 step A6): plain fighters under the game's own statuses and
/// reactions, and a battle whose draws are given with what is done.
/// </summary>
static class ElementScenes
{
    public static BattleRules Rules { get; } = new(OldScenes.Rules.Items, OldScenes.Rules.Sheets) { Elements = BattleElementsRecordTests.Game, Weathers = TestWeatherInBattle.Game };

    /// <summary>A fighter without a race and without anything worn, so without Armor, resistances or bonuses: what a spell's power is, it does.</summary>
    public static Fighter One(string id, BattleSide side, int speed, FighterTraits? traits = null, string? race = null, ActorEquipment? worn = null)
    {
        worn ??= new();
        var sheet = new ActorSheet
        {
            Race = race, Level = 40, Hp = int.MaxValue, Mana = int.MaxValue,
            Attributes = AttributeSet.From(key => key switch { AttributeKeys.Speed => speed, AttributeKeys.Vitality => 20000, _ => 50 }),
            Gear = new() { Equipment = worn, Items = [.. EquipmentSlots.All.Select(slot => worn[slot]).OfType<string>().Distinct()] },
        };
        return new(id, id, side, ActorRules.Settle(sheet, Rules.Sheets)) { Traits = traits ?? new() };
    }

    // One turn after another in this order, as long as nobody's Speed is changed.
    public static Fighter Hero(FighterTraits? traits = null, string? race = null, string id = "hero", ActorEquipment? worn = null) => One(id, BattleSide.Party, 63, traits, race, worn);
    public static Fighter Friend(FighterTraits? traits = null, string? race = null, string id = "friend", ActorEquipment? worn = null) => One(id, BattleSide.Party, 62, traits, race, worn);
    public static Fighter Foe(FighterTraits? traits = null, string? race = null, string id = "foe", ActorEquipment? worn = null) => One(id, BattleSide.Enemies, 61, traits, race, worn);

    public static FighterTraits Resisting(string element, double percent) => new() { Resistances = new Dictionary<string, double> { [element] = percent } };

    /// <summary>The draw of a foe's fall that leaves nothing.</summary>
    public const double NoArtifact = 0.99;

    /// <summary>The cause of every spell here.</summary>
    public static Cause Spell { get; } = new(CauseKind.Item, "spell", "Spell");

    public static Hit HitOf(Fighter by, string element, double power = 1000) => new(power, [element], HitKind.Spell, by, Spell);

    /// <summary>A status for certain.</summary>
    public static StatusChance Sure(string status, double turns = 3) => new(status, 100, turns);

    public static void Hurt(Fighter fighter, double hp) => fighter.Sheet = fighter.Sheet with { Hp = (int)hp };
    public static void Bear(Fighter fighter, params TimedEffect[] effects) => fighter.Effects = [.. fighter.Effects, .. effects];
    public static TimedEffect For(int ends, BattleEffect effect, string key = "test") => new(key, "Test", effect) { Ends = ends };

    public static TimedEffect? On(Fighter fighter, string status) => fighter.Effects.SingleOrDefault(timed => timed.Effect is BattleEffect.Status one && one.Id == status);
    public static BattleEffect.Status Status(Fighter fighter, string status) => (BattleEffect.Status)(On(fighter, status) ?? throw new InvalidOperationException($"{fighter.Id} isn't {status}")).Effect;

    /// <summary>What a fighter bears, in the order it came: a status's id with its stacks from the second on, else the effect's name.</summary>
    public static string Borne(Fighter fighter) =>
        string.Join(", ", fighter.Effects.Select(timed => timed.Effect is BattleEffect.Status status ? status.Id + (status.Stacks > 1 ? $" x{status.Stacks}" : "") : timed.Name));

    public static List<HpLost> Losses(IEnumerable<BattleEvent> happened, string id) => [.. happened.OfType<HpLost>().Where(lost => lost.Fighter == id)];
    public static double Healed(IEnumerable<BattleEvent> happened, string id) => happened.OfType<HpRestored>().Where(restored => restored.Fighter == id).Sum(restored => restored.Amount);

    /// <summary>A battle whose draws are given with what is done: an action that takes more or fewer of them fails.</summary>
    public sealed class Table
    {
        readonly Queue<double> _draws = new();

        public Table(params Fighter[] fighters) : this(Rules, null, fighters) { }

        public Table(BattleRules rules, params Fighter[] fighters) : this(rules, null, fighters) { }

        public Table(BattleRules rules, BattleWeather? weather, params Fighter[] fighters)
        {
            Battle = new(rules, fighters, () => _draws.Dequeue(), weather);
            Battle.Start();
        }

        public Battle Battle { get; }

        public IReadOnlyList<BattleEvent> Do(Func<Battle, IReadOnlyList<BattleEvent>> action, params double[] draws)
        {
            foreach (var draw in draws)
                _draws.Enqueue(draw);
            var happened = action(Battle);
            Assert.Empty(_draws);
            return happened;
        }

        /// <summary>A spell of <paramref name="by"/>'s strikes, whoever has the turn.</summary>
        public IReadOnlyList<BattleEvent> Strike(Hit hit, IReadOnlyList<Fighter> targets, SpellTouch touch, params double[] draws) =>
            Do(battle => battle.Happened(() => battle.StrikeWith(hit, targets, touch)), draws);

        public IReadOnlyList<BattleEvent> Strike(Hit hit, Fighter target, params double[] draws) => Strike(hit, [target], new(), draws);

        /// <summary>A spell that does nothing but put statuses on somebody, each for certain.</summary>
        public IReadOnlyList<BattleEvent> Lay(Fighter by, Fighter target, params StatusChance[] statuses) =>
            Strike(HitOf(by, "none", 0), [target], new(statuses), [.. statuses.Select(_ => 0.0)]);

        public IReadOnlyList<BattleEvent> Lay(Fighter by, Fighter target, params string[] statuses) => Lay(by, target, [.. statuses.Select(status => Sure(status) with { Amount = 10 })]);

        public IReadOnlyList<BattleEvent> Help(Fighter by, Fighter ally, string element, double healing, SpellTouch touch, params double[] draws) =>
            Do(battle => battle.Happened(() => battle.HelpWith(element, healing, by, ally, touch, Spell)), draws);

        /// <summary>Ends turns until the fighter's next one starts, whether it can act in it or not; gives what happened.</summary>
        public List<BattleEvent> UntilNextTurnOf(Fighter fighter, params double[] draws)
        {
            var (happened, turns) = (new List<BattleEvent>(), fighter.Turns);
            foreach (var draw in draws)
                _draws.Enqueue(draw);
            for (var turn = 0; turn < 100 && fighter.Turns == turns; turn++)
                happened.AddRange(Battle.EndTurn());
            Assert.Equal(turns + 1, fighter.Turns);
            Assert.Empty(_draws);
            return happened;
        }
    }
}
