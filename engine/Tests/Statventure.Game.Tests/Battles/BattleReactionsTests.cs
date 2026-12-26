using Statventure.Game.Data.Battles;
using static Statventure.Game.Tests.ElementScenes;

namespace Statventure.Game.Tests;

/// <summary>
/// The elements' reactions by hand (GM5 step A6; Docs/Port-Tasks/12_Spell_Rework/Element-Statuses.md; SP14, SP16, SP30): each
/// written rule, by a hero on enemies and by an enemy on heroes.
/// </summary>
public class BattleReactionsTests
{
    const string Hexbane = "armor-masterwork-hexbane-coat-40-bbmyt-hmslk-hmsth-s1";
    const string GoldenApex = "weapon-masterwork-golden-apex-40-imdia3-hfsta-elwht";
    static string Artifact(string name) => $"artifact-{name}-artifact";

    /// <summary>A caster and an ally against three, the caster's turn first; the caster an enemy where it goes the other way round.</summary>
    sealed class Field
    {
        public Field(bool hero, FighterTraits? traits = null, FighterTraits? others = null, string? armor = null, string? held = null, string? artifact = null)
        {
            var (own, theirs) = hero ? (BattleSide.Enemies, BattleSide.Party) : (BattleSide.Party, BattleSide.Enemies);
            Caster = One("caster", own, 65, worn: new() { PrimaryHand = held, Artifact1 = artifact });
            Ally = One("ally", own, 64);
            Target = One("target", theirs, 63, traits, worn: new() { Armor = armor });
            Second = One("second", theirs, 62, others);
            Third = One("third", theirs, 61, others);
            Table = new(Caster, Ally, Target, Second, Third);
        }

        public Table Table { get; }
        public Battle Battle => Table.Battle;
        public Fighter Caster { get; }
        public Fighter Ally { get; }
        public Fighter Target { get; }
        public Fighter Second { get; }
        public Fighter Third { get; }

        /// <summary>Statuses on somebody by the ally, for three turns and 10 HP a turn; "cracked x2": two stacks.</summary>
        public void Lay(Fighter on, params string[] statuses)
        {
            foreach (var status in statuses.Select(status => status.Split(" x")))
                Table.Lay(Ally, on, Sure(status[0]) with { Amount = 10, Stacks = status.Length > 1 ? int.Parse(status[1]) : 1 });
        }

        public IReadOnlyList<BattleEvent> Strike(string element, SpellTouch? touch = null, double power = 1000, params double[] draws) =>
            Table.Strike(HitOf(Caster, element, power), [Target], touch ?? new(), draws);
    }

    static Cause Of(string id) => new(CauseKind.Reaction, id, Rules.Elements.Reactions[id].Name);
    static double Lost(IEnumerable<BattleEvent> happened, string id) => Losses(happened, id).Sum(lost => lost.Amount);

    /// <summary>What reacts with what, and how much more the hit does: said beforehand, told with the statuses as they were, then dealt.</summary>
    [Theory]
    [InlineData("basic", "soaked", "resonance", 10, 1100)]
    [InlineData("basic", "soaked, rooted", "resonance", 20, 1200)]
    [InlineData("basic", "soaked, rooted, withered", "resonance", 30, 1300)]
    [InlineData("basic", "soaked, rooted, withered, shocked", "resonance", 30, 1300)]
    [InlineData("basic", "cracked x3", "resonance", 10, 1100)]
    [InlineData("basic", "exposed x2", "resonance", 10, 1210)]
    [InlineData("basic", "frozen", "resonance", 10, 1100)]
    [InlineData("basic", "blessed", "resonance", 10, 1100)]
    [InlineData("fire", "chilled x2", "melt", 40, 1400)]
    [InlineData("fire", "frozen", "melt", 40, 1400)]
    [InlineData("water", "burning", "steam", 0, 1000)]
    [InlineData("earth", "off-balance", "topple", 30, 1300)]
    [InlineData("wind", "burning", "wildfire", 0, 1000)]
    [InlineData("lightning", "soaked", "electrocute", 0, 1000)]
    [InlineData("holy", "hexed x3", "purify", 30, 1300)]
    [InlineData("holy", "withered", "purify", 30, 1300)]
    [InlineData("holy", "hexed, withered", "purify", 30, 1300)]
    [InlineData("dark", "exposed", "devour", 15, 1207)]
    [InlineData("dark", "exposed x3", "devour", 45, 1667)]
    [InlineData("nature", "cracked", "overgrowth", 0, 1000)]
    [InlineData("death", "bleeding", "exsanguinate", 0, 1000)]
    [InlineData("blood", "withered", "blood-harvest", 0, 1000)]
    public void AReactionMakesTheHitLarger(string element, string statuses, string reaction, double percent, double damage)
    {
        foreach (var hero in new[] { false, true })
        {
            var field = new Field(hero);
            field.Lay(field.Target, statuses.Split(", "));
            var before = Borne(field.Target);
            var outlook = field.Battle.OutlookOf(HitOf(field.Caster, element), field.Target, new());
            Assert.Equal((damage, before), (outlook.Damage, Borne(field.Target)));
            Assert.Equal([new TouchOutlook(reaction, 100)], outlook.Reactions);
            var happened = field.Strike(element);
            var told = Assert.Single(happened.OfType<ElementsReacted>());
            Assert.Equal(("caster", "target", Of(reaction), percent), (told.Fighter, told.Target, told.Reaction, told.DamagePercent));
            Assert.Equal(statuses.Split(", ").Select(status => status.Split(" x")[0]), told.Statuses);
            // The reaction first, then the hit it is in.
            var hit = Losses(happened, "target")[0];
            Assert.Equal((damage, element, Spell, "caster"), (hit.Amount, hit.Element, hit.Cause, hit.By));
            Assert.True(happened.ToList().IndexOf(told) < happened.ToList().IndexOf(hit));
        }
    }

    /// <summary>Each element's spells react with its own partners and with nothing else.</summary>
    [Fact]
    public void NothingElseReacts()
    {
        var pairs = new Dictionary<string, string[]>
        {
            ["basic"] = [.. Rules.Elements.Statuses.Keys], ["fire"] = ["chilled", "frozen"], ["water"] = ["burning"], ["earth"] = ["off-balance"], ["wind"] = ["burning"], ["lightning"] = ["soaked"],
            ["ice"] = ["soaked"], ["holy"] = ["hexed", "withered"], ["dark"] = ["exposed"], ["nature"] = ["cracked"], ["death"] = ["bleeding"], ["blood"] = ["withered"],
        };
        foreach (var (element, partners) in pairs)
            foreach (var status in Rules.Elements.Statuses.Keys)
            {
                var field = new Field(hero: false);
                field.Lay(field.Target, status);
                // (Chill is what Ice needs for its own.)
                var happened = field.Strike(element, element == "ice" ? new(Sure("chilled")) : null, 1000, element == "ice" ? [0] : []);
                Assert.True(partners.Contains(status) == happened.OfType<ElementsReacted>().Any(), $"{element} on {status}");
                if (!partners.Contains(status) && element != "ice")
                    Assert.Equal(status, Borne(field.Target));
            }
        // Only a spell: neither a blow nor what a status takes each turn.
        var armed = new Field(hero: false, held: "weapon-masterwork-hellish-rebuke-40-hmrub3-hfsta-elred");
        armed.Lay(armed.Target, "chilled", "burning");
        Assert.DoesNotContain(armed.Table.Do(battle => battle.Attack(armed.Target), 0, 0.999), told => told is ElementsReacted);
        Assert.DoesNotContain(armed.Table.UntilNextTurnOf(armed.Target), told => told is ElementsReacted);
        Assert.Equal("chilled, burning", Borne(armed.Target));
    }

    [Theory, InlineData(false), InlineData(true)]
    public void MeltThawsAtOnce(bool hero)
    {
        var field = new Field(hero);
        field.Lay(field.Target, "chilled x3", "cracked");
        Assert.True(field.Target.Stunned);
        var happened = field.Strike("fire");
        Assert.Equal([("Frozen", Of("melt"))], happened.OfType<EffectCured>().Select(cured => (cured.Effect.Name, cured.Cause)));
        Assert.Equal("cracked", Borne(field.Target));
        // It has its turn, and can be Chilled again.
        Assert.Contains(new TurnBegan("target", 5), field.Table.UntilNextTurnOf(field.Target));
        field.Lay(field.Target, "chilled x2");
        // What no cure takes, a reaction does.
        field.Target.Effects = [.. field.Target.Effects.Select(timed => timed with { Incurable = true })];
        field.Strike("fire");
        Assert.Equal("cracked", Borne(field.Target));
    }

    [Theory, InlineData(false), InlineData(true)]
    public void SteamBlindsForATurn(bool hero)
    {
        var field = new Field(hero);
        double Hits() => field.Battle.OutlookOf(field.Target, field.Caster)[0].HitPercent;
        var usual = Hits();
        field.Lay(field.Target, "burning");
        var happened = field.Strike("water");
        Assert.Equal(["Burning"], happened.OfType<EffectCured>().Select(cured => cured.Effect.Name));
        var steam = Assert.Single(field.Target.Effects);
        Assert.Equal(("reaction:steam", "Steam", new BattleEffect.AccuracyPercent(-30), "caster", 2), (steam.Key, steam.Name, steam.Effect, steam.By, steam.Ends!.Value));
        Assert.True(Hits() < usual);
        // Through its next turn, not longer.
        field.Table.UntilNextTurnOf(field.Target);
        Assert.Equal("Steam", Borne(field.Target));
        field.Table.UntilNextTurnOf(field.Target);
        Assert.Equal(("", usual), (Borne(field.Target), Hits()));
        // A spell without damage does the same, and no trap goes off for it; one who can't be weakened only stops burning, and suffers the rest of it.
        field.Lay(field.Target, "burning");
        var glyph = new TimedEffect("trap", "Glyph", new BattleEffect.Trap(TrapKind.FrostGlyph, 25, 0, 2));
        Bear(field.Second, glyph);
        field.Target.Effects = [.. field.Target.Effects, glyph];
        happened = field.Strike("water", power: 0);
        Assert.DoesNotContain(happened, told => told is TrapSprung);
        Assert.Equal((30, Of("steam")), Assert.Single(Losses(happened, "target").Select(lost => (lost.Amount, lost.Cause))));
        field.Target.Effects = [.. field.Target.Effects.Where(timed => timed != glyph)];
        Assert.Equal("Steam", Borne(field.Target));
        field.Target.Effects = [];
        field.Lay(field.Target, "burning");
        Bear(field.Target, For(99, new BattleEffect.DebuffImmune()));
        happened = field.Strike("water");
        Assert.Equal("Steam", Assert.Single(happened.OfType<EffectRefused>()).Effect.Name);
        Assert.Equal(("Test", 1030), (Borne(field.Target), Lost(happened, "target")));
    }

    /// <summary>GM5-157: what the Burning still had to do is dealt at once, so that whoever sets off Steam loses nothing by it.</summary>
    [Theory, InlineData(false), InlineData(true)]
    public void SteamDealsWhatStillBurnt(bool hero)
    {
        var field = new Field(hero);
        field.Table.Lay(field.Ally, field.Target, Sure("burning", 3) with { Amount = 100 });
        var burnt = Losses(field.Table.UntilNextTurnOf(field.Target), "target").Single();
        Assert.Equal((100, "fire", "ally"), (burnt.Amount, burnt.Element, burnt.By));
        // The hit, then two turns' fire in one, by whoever's water it was, before the fire is out.
        var happened = field.Strike("water");
        Assert.Equal([(1000, "water", Spell, "caster"), (200, "fire", Of("steam"), "caster")], Losses(happened, "target").Select(lost => (lost.Amount, lost.Element!, lost.Cause, lost.By!)));
        Assert.Equal([typeof(ElementsReacted), typeof(HpLost), typeof(HpLost), typeof(EffectCured), typeof(EffectBegan)], happened.Select(told => told.GetType()));
        Assert.Empty(Losses(field.Table.UntilNextTurnOf(field.Target), "target"));
        // Its strength is the reaction's (GM5-37), and a fall by it is that spell's; the fallen one neither stops burning nor sees worse.
        field = new(hero);
        field.Lay(field.Target, "burning");
        Hurt(field.Target, 1045);
        happened = field.Strike("water", new() { ReactionStrength = 1.5 }, draws: hero ? [] : [NoArtifact]);
        Assert.Equal([1000, 45], Losses(happened, "target").Select(lost => lost.Amount));
        Assert.Contains(new Fell("target", "caster"), happened);
        Assert.DoesNotContain(happened, told => told is EffectCured or EffectBegan);
        // One the hit has felled burns no more; water on a friend only puts it out.
        field = new(hero);
        field.Lay(field.Target, "burning");
        field.Lay(field.Ally, "burning");
        Hurt(field.Target, 1000);
        Assert.Single(Losses(field.Strike("water", draws: hero ? [] : [NoArtifact]), "target"));
        Assert.IsType<EffectCured>(Assert.Single(field.Table.Help(field.Caster, field.Ally, "water", 0, new())));
    }

    /// <summary>Any Water spell on an ally ends their Burning, any Holy one Hexed and Withered, before it does anything else.</summary>
    [Theory, InlineData(false), InlineData(true)]
    public void WaterAndHolyWashAllies(bool hero)
    {
        var field = new Field(hero);
        var (ally, caster) = (field.Ally, field.Caster);
        void Ail() => field.Lay(ally, "burning", "hexed x2", "withered", "soaked");
        Ail();
        Hurt(ally, 1);
        // With its healing, that isn't Withered any more.
        var happened = field.Table.Help(caster, ally, "holy", 1000, new());
        Assert.Equal([("Hexed", Spell), ("Withered", Spell)], happened.OfType<EffectCured>().Select(cured => (cured.Effect.Name, cured.Cause)));
        Assert.Equal(new HpRestored("ally", hero ? 200 : 1000, Spell, "caster"), happened[^1]);
        Assert.Equal("burning, soaked", Borne(ally));
        // With or without any healing.
        happened = field.Table.Help(caster, ally, "water", 0, new());
        Assert.Equal(["Burning"], happened.Select(told => Assert.IsType<EffectCured>(told).Effect.Name));
        Assert.Equal("soaked", Borne(ally));
        // Other elements' don't, and nothing else reacts on an ally.
        ally.Effects = [];
        Ail();
        foreach (var element in new[] { "basic", "fire", "earth", "wind", "lightning", "ice", "dark", "nature", "death", "blood" })
            Assert.Empty(field.Table.Help(caster, ally, element, 0, new()));
        // What no cure takes stays; the fallen get nothing.
        ally.Effects = [.. ally.Effects.Select(timed => timed with { Incurable = true })];
        Assert.Empty(field.Table.Help(caster, ally, "holy", 0, new()));
        Assert.Equal("burning, hexed x2, withered, soaked", Borne(ally));
        ally.Effects = [.. ally.Effects.Select(timed => timed with { Incurable = false })];
        Hurt(ally, 0);
        Assert.DoesNotContain(field.Table.Help(caster, ally, "holy", 1000, new(Sure("blessed") with { Amount = 5 }), hero ? [NoArtifact] : []), told => told is HpRestored or EffectCured or EffectBegan);
    }

    [Theory, InlineData(false), InlineData(true)]
    public void ToppleTakesTwoActionPoints(bool hero)
    {
        var field = new Field(hero);
        field.Lay(field.Target, "off-balance");
        var happened = field.Strike("earth");
        Assert.Contains(new LossAwaits("target", 2, ActionPointLoss.Stagger, Of("topple")), happened);
        Assert.Equal("", Borne(field.Target));
        var turn = field.Table.UntilNextTurnOf(field.Target);
        // One attack less (GM5-156): of 5 AP one would have taken none.
        Assert.Equal([new ActionPointsLost("target", 2, ActionPointLoss.Stagger), new TurnBegan("target", 3)], turn.TakeLast(2));
        // None of one the hit has felled, who also ends nothing more.
        var fallen = new Field(hero);
        fallen.Lay(fallen.Target, "off-balance");
        Hurt(fallen.Target, 1300);
        Assert.DoesNotContain(fallen.Strike("earth", draws: hero ? [] : [NoArtifact]), told => told is LossAwaits or EffectCured);
        // Of two staggers the larger counts.
        foreach (var (before, after) in new[] { (3, 3), (1, 2) })
        {
            field.Target.Waiting = new(Stagger: before);
            field.Lay(field.Target, "off-balance");
            field.Strike("earth");
            Assert.Equal(after, field.Target.Waiting.Stagger);
        }
        // One who stands fast, or whom nothing harmful holds on, only takes the damage.
        foreach (var guard in new BattleEffect[] { new BattleEffect.Steadfast(), new BattleEffect.DebuffImmune() })
        {
            field.Target.Waiting = WaitingLosses.None;
            field.Target.Effects = [];
            field.Lay(field.Target, "off-balance");
            Bear(field.Target, For(99, guard));
            happened = field.Strike("earth");
            Assert.Equal(1300, Lost(happened, "target"));
            Assert.Contains(new LossRefused("target", ActionPointLoss.Stagger, Of("topple")), happened);
            Assert.Equal((WaitingLosses.None, "Test"), (field.Target.Waiting, Borne(field.Target)));
        }
    }

    [Theory, InlineData(false), InlineData(true)]
    public void WildfireSpreadsWhatIsLeft(bool hero)
    {
        var field = new Field(hero);
        field.Table.Lay(field.Ally, field.Target, Sure("burning", 3) with { Amount = 100 });
        field.Table.UntilNextTurnOf(field.Target);
        Assert.Equal("target", field.Battle.Current!.Id);
        // Two of three turns are left; the others haven't had this round's turn yet.
        var happened = field.Strike("wind");
        Assert.Equal(["second", "third"], happened.OfType<EffectBegan>().Select(began => began.Fighter));
        Assert.Equal(("burning", "burning", "", ""), (Borne(field.Target), Borne(field.Second), Borne(field.Ally), Borne(field.Caster)));
        // The spread one is the doing of whoever's wind it was.
        Assert.Equal(("ally", "caster", "caster"), (On(field.Target, "burning")!.By, On(field.Second, "burning")!.By, On(field.Third, "burning")!.By));
        List<BattleEvent> rounds = [];
        for (var round = 0; round < 3; round++)
            rounds.AddRange(field.Table.UntilNextTurnOf(field.Target));
        foreach (var burning in new[] { "target", "second", "third" })
            Assert.Equal(new double[] { 100, 100 }, Losses(rounds, burning).Select(lost => lost.Amount));
        // One the hit found in its last turns' start left has that one to give.
        field = new(hero);
        field.Table.Lay(field.Ally, field.Target, Sure("burning", 1) with { Amount = 100 });
        field.Strike("wind");
        Assert.Equal((1, 1), (On(field.Target, "burning")!.Ends!.Value, On(field.Second, "burning")!.Ends!.Value));

        // Where a larger one burns already it stays; who can't burn doesn't; it spreads though its bearer fell by the hit.
        field = new(hero, others: Resisting("fire", 100));
        field.Lay(field.Target, "burning");
        Assert.Equal(["second", "third"], field.Strike("wind").OfType<EffectRefused>().Select(refused => refused.Fighter));
        field = new(hero);
        field.Lay(field.Target, "burning");
        field.Table.Lay(field.Ally, field.Third, Sure("burning", 1) with { Amount = 11 });
        Hurt(field.Target, 1000);
        happened = field.Strike("wind", draws: hero ? [] : [NoArtifact]);
        Assert.Contains(new Fell("target", "caster"), happened);
        Assert.Equal((10.0, 11.0), (Status(field.Second, "burning").Amount, Status(field.Third, "burning").Amount));
    }

    /// <summary>A gust over all enemies: what each bore as it began counts, so a fire it has just spread isn't spread again.</summary>
    [Theory, InlineData(false), InlineData(true)]
    public void AFireJustSpreadIsNotMetByTheSameGust(bool hero)
    {
        var field = new Field(hero);
        field.Lay(field.Target, "burning");
        var happened = field.Table.Strike(HitOf(field.Caster, "wind"), [field.Target, field.Second, field.Third], new());
        Assert.Equal("target", Assert.Single(happened.OfType<ElementsReacted>()).Target);
        Assert.Equal(["burning", "burning", "burning"], new[] { field.Target, field.Second, field.Third }.Select(Borne));
        // The next one meets all three.
        Assert.Equal(3, field.Table.Strike(HitOf(field.Caster, "wind"), [field.Target, field.Second, field.Third], new()).OfType<ElementsReacted>().Count());
        // What a first target's reaction takes from the others isn't there for theirs.
        field = new(hero);
        field.Lay(field.Target, "chilled");
        field.Lay(field.Second, "chilled");
        Assert.Equal(["target", "second"], field.Table.Strike(HitOf(field.Caster, "fire"), [field.Target, field.Second, field.Third], new()).OfType<ElementsReacted>().Select(told => told.Target));
    }

    [Theory, InlineData(false), InlineData(true)]
    public void ElectrocuteArcsToTheOtherSoaked(bool hero)
    {
        var field = new Field(hero, others: Resisting("lightning", 20));
        // The caster's own weakness is in the hit already, and isn't taken off the arcs again.
        field.Lay(field.Caster, "hexed x2");
        field.Lay(field.Target, "soaked");
        field.Lay(field.Third, "soaked");
        field.Lay(field.Ally, "soaked");
        var happened = field.Strike("lightning");
        Assert.Equal((900, 0, 360, 0), (Lost(happened, "target"), Lost(happened, "second"), Lost(happened, "third"), Lost(happened, "ally")));
        var arc = Losses(happened, "third")[0];
        Assert.Equal(("lightning", Of("electrocute"), "caster"), (arc.Element, arc.Cause, arc.By));
        // Everybody struck is Shocked; the water stays, and the arcs set off nothing themselves.
        Assert.Equal(("soaked, shocked", "", "soaked, shocked", "soaked"), (Borne(field.Target), Borne(field.Second), Borne(field.Third), Borne(field.Ally)));
        Assert.Equal("caster", On(field.Third, "shocked")!.By);
        Assert.Single(happened.OfType<ElementsReacted>());

        // A storm over all three, each Soaked: each is struck and arcs to the others.
        field = new(hero);
        Fighter[] all = [field.Target, field.Second, field.Third];
        foreach (var each in all)
            field.Lay(each, "soaked");
        happened = field.Table.Strike(HitOf(field.Caster, "lightning"), all, new());
        Assert.Equal(3, happened.OfType<ElementsReacted>().Count());
        Assert.All(all, each => Assert.Equal((2000, "soaked, shocked"), (Lost(happened, each.Id), Borne(each))));
        // One an arc has felled isn't struck when its turn comes, and reacts no more.
        field = new(hero);
        field.Lay(field.Target, "soaked");
        field.Lay(field.Second, "soaked");
        Hurt(field.Second, 500);
        happened = field.Table.Strike(HitOf(field.Caster, "lightning"), [field.Target, field.Second], new(), hero ? [] : [NoArtifact]);
        Assert.Equal("target", Assert.Single(happened.OfType<ElementsReacted>()).Target);
        // It arcs from one the hit fells too; whom an arc fells, the caster has.
        field = new(hero);
        field.Lay(field.Target, "soaked");
        field.Lay(field.Second, "soaked");
        Bear(field.Target, For(99, new BattleEffect.DebuffImmune()));
        Hurt(field.Target, 1000);
        Hurt(field.Second, 500);
        happened = field.Strike("lightning", draws: hero ? [] : [NoArtifact, NoArtifact]);
        Assert.Equal([new Fell("target", "caster"), new Fell("second", "caster")], happened.OfType<Fell>());
        Assert.DoesNotContain(happened, told => told is EffectBegan or EffectRefused);
        // Nothing to share, nobody struck: nobody else Shocked.
        field = new(hero);
        field.Lay(field.Target, "soaked");
        field.Lay(field.Second, "soaked");
        field.Target.Barrier = 5000;
        field.Strike("lightning");
        Assert.Equal(("soaked, shocked", "soaked"), (Borne(field.Target), Borne(field.Second)));
    }

    [Theory, InlineData(false), InlineData(true)]
    public void FlashFreezeComesWithTheChill(bool hero)
    {
        var field = new Field(hero);
        var chill = new SpellTouch(new StatusChance("chilled", 40, 3));
        field.Lay(field.Target, "soaked");
        // Not without it: the water stays.
        Assert.Empty(field.Strike("ice", chill, draws: 0.4).OfType<ElementsReacted>());
        Assert.Empty(field.Strike("ice").OfType<ElementsReacted>());
        Assert.Equal("soaked", Borne(field.Target));
        var happened = field.Strike("ice", chill, draws: 0.39);
        Assert.Equal(1000, Lost(happened, "target"));
        Assert.Equal([typeof(HpLost), typeof(ElementsReacted), typeof(EffectBegan), typeof(EffectCured)], happened.Select(told => told.GetType()));
        Assert.Equal(("Soaked", Of("flash-freeze")), (((EffectCured)happened[^1]).Effect.Name, ((EffectCured)happened[^1]).Cause));
        Assert.Equal("chilled x2", Borne(field.Target));
        // One more with a Chill there already is Frozen; without the water it is one stack again.
        field.Lay(field.Target, "soaked");
        field.Strike("ice", chill, draws: 0);
        Assert.Equal("frozen", Borne(field.Target));
        // The Chill does nothing to a Frozen one, so nothing reacts.
        field.Lay(field.Target, "soaked");
        Assert.Empty(field.Strike("ice", chill, draws: 0).OfType<ElementsReacted>());
        Assert.Equal("frozen, soaked", Borne(field.Target));
        // Nor where the Chill is refused.
        field = new(hero, Resisting("ice", 100));
        field.Lay(field.Target, "soaked");
        happened = field.Strike("ice", chill, draws: 0);
        Assert.Equal("Chilled", Assert.IsType<EffectRefused>(Assert.Single(happened)).Effect.Name);
        // It comes with the Chill, whatever else the spell brings before it.
        field = new(hero);
        field.Lay(field.Target, "soaked");
        happened = field.Strike("ice", new(Sure("hexed"), Sure("chilled")), draws: [0, 0]);
        Assert.Equal(["Hexed", "Chilled"], happened.OfType<EffectBegan>().Select(began => began.Effect.Name));
        Assert.Equal("hexed, chilled x2", Borne(field.Target));
        Assert.True(happened.ToList().FindIndex(told => told is ElementsReacted) > happened.ToList().FindIndex(told => told is EffectBegan));
        // Of two chances in one spell the first that comes takes the water.
        field = new(hero);
        field.Lay(field.Target, "soaked");
        field.Strike("ice", new(new("chilled", 40, 3), new("chilled", 40, 3)), draws: [0.9, 0]);
        Assert.Equal("chilled x2", Borne(field.Target));
        field = new(hero);
        field.Lay(field.Target, "soaked");
        Assert.Single(field.Strike("ice", new(new("chilled", 40, 3), new("chilled", 40, 3)), draws: [0, 0]).OfType<ElementsReacted>());
        Assert.Equal("frozen", Borne(field.Target));
    }

    [Theory, InlineData(false), InlineData(true)]
    public void PurifyAndDevourUseTheirStatusesUp(bool hero)
    {
        var field = new Field(hero);
        field.Lay(field.Target, "hexed x2", "withered", "soaked", "exposed x2");
        Assert.Equal(["Hexed", "Withered"], field.Strike("holy").OfType<EffectCured>().Select(cured => cured.Effect.Name));
        Assert.Equal("soaked, exposed x2", Borne(field.Target));
        Assert.Equal(["Exposed"], field.Strike("dark").OfType<EffectCured>().Select(cured => cured.Effect.Name));
        Assert.Equal("soaked", Borne(field.Target));
        // The next is as large as ever; a spell's own Exposed comes after its reaction.
        Assert.Equal(1000, Lost(field.Strike("dark", new(Sure("exposed")), draws: 0), "target"));
        field.Strike("dark", new(Sure("exposed")), draws: 0);
        Assert.Equal("soaked, exposed", Borne(field.Target));
    }

    [Theory, InlineData(false), InlineData(true)]
    public void OvergrowthRootsForCertain(bool hero)
    {
        var field = new Field(hero);
        field.Lay(field.Target, "cracked x2");
        // Whatever the spell's chance, whose draw is taken; for the spell's turns.
        field.Strike("nature", new(new("rooted", 5, 4), new("withered", 5, 4)), draws: [0.99, 0.99]);
        Assert.Equal(("cracked x2, rooted", 5), (Borne(field.Target), On(field.Target, "rooted")!.Ends));
        // (Once: not for a turn first.)
        field.Target.Effects = [];
        field.Lay(field.Target, "cracked");
        Assert.Single(field.Strike("nature", new(new StatusChance("rooted", 5, 4)), draws: 0.99).OfType<EffectBegan>());
        // By a spell that roots nobody itself, for a turn.
        field.Target.Effects = [];
        field.Lay(field.Target, "cracked");
        field.Strike("nature");
        Assert.Equal(("cracked, rooted", 2, "caster"), (Borne(field.Target), On(field.Target, "rooted")!.Ends, On(field.Target, "rooted")!.By));
        // Not one who can't be.
        field = new(hero, Resisting("nature", 100));
        field.Lay(field.Target, "cracked");
        Assert.Equal("Rooted", Assert.Single(field.Strike("nature").OfType<EffectRefused>()).Effect.Name);
        Assert.Equal("cracked", Borne(field.Target));
        // Nor where nothing is Cracked.
        field = new(hero);
        field.Strike("nature", new(new StatusChance("rooted", 5, 4)), draws: 0.99);
        Assert.Equal("", Borne(field.Target));
    }

    [Theory, InlineData(false), InlineData(true)]
    public void ExsanguinateDealsTheRestAtOnce(bool hero)
    {
        var field = new Field(hero);
        var each = Math.Floor(field.Target.MaxHp!.Value * 3 / 100);
        Hurt(field.Ally, 1000);
        Hurt(field.Caster, 1000);
        field.Table.Lay(field.Ally, field.Target, Sure("bleeding", 3));
        field.Table.UntilNextTurnOf(field.Target);
        var fed = field.Ally.Sheet.Hp;
        var happened = field.Strike("death");
        // The hit, then two turns' blood, by whoever's spell it was; nobody drinks of it (GM5-41), as the one who drew it did of the
        // turn's before.
        var losses = Losses(happened, "target");
        Assert.Equal([(1000, "death", Spell, "caster"), (each * 2, "blood", Of("exsanguinate"), "caster")], losses.Select(lost => (lost.Amount, lost.Element!, lost.Cause, lost.By!)));
        Assert.True(fed > 1000);
        Assert.Equal(fed, field.Ally.Sheet.Hp);
        Assert.Empty(happened.OfType<HpRestored>());
        Assert.Equal(["Bleeding"], happened.OfType<EffectCured>().Select(cured => cured.Effect.Name));
        Assert.Equal("", Borne(field.Target));
        Assert.Empty(Losses(field.Table.UntilNextTurnOf(field.Target), "target"));
        // Its fall is that spell's.
        field.Lay(field.Target, "bleeding");
        Hurt(field.Target, 1001);
        Assert.Contains(new Fell("target", "caster"), field.Strike("death", draws: hero ? [] : [NoArtifact]));
        // One the hit has felled has no more to give.
        field = new(hero);
        field.Lay(field.Target, "bleeding");
        Hurt(field.Target, 1000);
        Assert.Single(Losses(field.Strike("death", draws: hero ? [] : [NoArtifact]), "target"));
        // The Bloodmoon Chalice drinks from all its bearer's spell does.
        field = new(hero, artifact: Artifact("bloodmoon-chalice"));
        Hurt(field.Caster, 1000);
        field.Table.Lay(field.Ally, field.Target, Sure("bleeding", 3));
        var chalice = field.Strike("death").OfType<HpRestored>().Where(restored => restored.Fighter == "caster").ToList();
        Assert.Equal(2, chalice.Count);
        Assert.All(chalice, restored => Assert.Equal("Bloodmoon Chalice", restored.Cause.Name));
    }

    [Theory, InlineData(false), InlineData(true)]
    public void BloodHarvestHealsTheCaster(bool hero)
    {
        var field = new Field(hero);
        Hurt(field.Caster, 1000);
        field.Lay(field.Target, "withered");
        // Of the damage dealt, whatever a barrier kept off; the target stays Withered.
        field.Target.Barrier = 100;
        var happened = field.Strike("blood");
        Assert.Contains(new HpRestored("caster", hero ? 54 : 270, Of("blood-harvest"), "caster"), happened);
        Assert.Equal("withered", Borne(field.Target));
        // From one it fells too, as much as there was.
        Hurt(field.Target, 500);
        Assert.Equal(hero ? 30 : 150, Healed(field.Strike("blood", draws: hero ? [] : [NoArtifact]), "caster"));
    }

    /// <summary>A caster whose reactions are stronger (SP14, the Catalyst's): the factor is on what they do, not on whom they touch or for how long.</summary>
    [Fact]
    public void AStrongerReactionDoesMore()
    {
        IReadOnlyList<BattleEvent> Struck(out Field field, string element, params string[] statuses)
        {
            field = new(hero: false);
            Hurt(field.Caster, 1000);
            foreach (var on in new[] { field.Target, field.Second })
                field.Lay(on, statuses);
            return field.Strike(element, new SpellTouch() { ReactionStrength = 2 });
        }
        // Past the most it does by itself.
        var told = Struck(out _, "basic", "soaked", "rooted", "withered", "cracked");
        Assert.Equal((60, 1600), (Assert.Single(told.OfType<ElementsReacted>()).DamagePercent, Lost(told, "target")));
        Assert.Equal(1800, Lost(Struck(out _, "fire", "chilled"), "target"));
        Struck(out var field, "water", "burning");
        Assert.Equal((new BattleEffect.AccuracyPercent(-60), 2), (field.Target.Effects[0].Effect, field.Target.Effects[0].Ends!.Value));
        told = Struck(out field, "lightning", "soaked");
        Assert.Equal((1000, 1000, 1.0), (Lost(told, "target"), Lost(told, "second"), Status(field.Second, "shocked").Strength));
        Assert.Equal(600, Healed(Struck(out _, "blood", "withered"), "caster"));
        told = Struck(out field, "death", "bleeding");
        Assert.Equal(Math.Floor(field.Target.MaxHp!.Value * 3 / 100) * 6, Losses(told, "target")[1].Amount);
        // Not the Action Points a Topple takes.
        Struck(out field, "earth", "off-balance");
        Assert.Equal(2, field.Target.Waiting.Stagger);
        Struck(out field, "wind", "burning");
        Assert.Equal(10, Status(field.Third, "burning").Amount);
    }

    /// <summary>What raises or lowers the caster's spell damage counts for a reaction's part as for the rest.</summary>
    [Fact]
    public void AReactionsPartIsSpellDamageLikeTheRest()
    {
        var field = new Field(hero: false, Resisting("fire", 50));
        field.Lay(field.Target, "chilled");
        Bear(field.Caster, For(99, new BattleEffect.SpellDamagePercent(20)));
        Assert.Equal(1000 * 1.4 * 0.5 * 1.2, Lost(field.Strike("fire"), "target"));
        // The spell's statuses take their share of the whole.
        field.Target.Effects = [];
        field.Lay(field.Target, "chilled");
        field.Strike("fire", new(new StatusChance("burning", 100, 2) { SharePercent = 50 }), draws: 0);
        Assert.Equal(420, Status(field.Target, "burning").Amount);
    }

    /// <summary>The draws of a spell over several, one target after another: whether each status comes.</summary>
    [Fact]
    public void ASpellDrawsTargetByTarget()
    {
        var field = new Field(hero: false);
        var touch = new SpellTouch(new("soaked", 50, 2), new("hexed", 50, 2));
        field.Table.Strike(HitOf(field.Caster, "none"), [field.Target, field.Second, field.Third], touch, 0.1, 0.9, 0.9, 0.1, 0.1, 0.1);
        Assert.Equal(["soaked", "hexed", "soaked, hexed"], new[] { field.Target, field.Second, field.Third }.Select(Borne));
        // Whoever falls by it has no statuses to draw for, whoever lay there already nothing at all.
        Hurt(field.Target, 1000);
        Hurt(field.Second, 0);
        var happened = field.Table.Strike(HitOf(field.Caster, "none"), [field.Target, field.Second, field.Third], touch, 0.9, 0.9, NoArtifact, NoArtifact);
        Assert.Equal(["target", "third"], happened.OfType<HpLost>().Select(lost => lost.Fighter));
    }

    /// <summary>A caster who falls by what their own spell set off does nothing more (GM5-7): no reaction's part, no status, no draw, no further target.</summary>
    [Theory, InlineData(false), InlineData(true)]
    public void WhoFallsByTheirOwnSpellDoesNoMore(bool hero)
    {
        var field = new Field(hero, armor: Hexbane);
        field.Lay(field.Target, "off-balance", "withered");
        Hurt(field.Caster, 1);
        var happened = field.Table.Strike(HitOf(field.Caster, "earth"), [field.Target, field.Second], new(Sure("cracked")), hero ? [NoArtifact] : []);
        Assert.Contains(happened, told => told is Fell { Fighter: "caster" });
        Assert.Equal(("off-balance, withered", 0, WaitingLosses.None), (Borne(field.Target), Lost(happened, "second"), field.Target.Waiting));
        // By an arc's answer too: the next one is spared.
        field = new Field(hero);
        foreach (var on in new[] { field.Target, field.Second, field.Third })
            field.Lay(on, "soaked");
        Bear(field.Second, new TimedEffect("trap", "Rune", new BattleEffect.Trap(TrapKind.SpellRune, 50)));
        Hurt(field.Caster, 1);
        happened = field.Table.Strike(HitOf(field.Caster, "lightning"), [field.Target], new(Sure("cracked")), hero ? [NoArtifact] : []);
        Assert.Equal((250, 0), (Lost(happened, "second"), Lost(happened, "third")));
        Assert.Equal("soaked, shocked", Borne(field.Target));
    }

    [Theory, InlineData(false), InlineData(true)]
    public void TheOutlookSaysWhatWillHappen(bool hero)
    {
        // Exactly what then happens, a Spell Rune Trap's part off it.
        var field = new Field(hero, Resisting("earth", 100));
        field.Lay(field.Target, "off-balance", "cracked");
        Bear(field.Target, new TimedEffect("trap", "Rune", new BattleEffect.Trap(TrapKind.SpellRune, 25)));
        var touch = new SpellTouch(new("soaked", 35, 2), new("cracked", 100, 2), new("shocked", 140, 2), new("dazzled", 50, 2));
        var (borne, hp) = (field.Target.Effects, field.Target.Sheet.Hp);
        var outlook = field.Battle.OutlookOf(HitOf(field.Caster, "none"), field.Target, touch);
        Assert.Equal((750, 0), (outlook.Damage, outlook.Reactions.Count));
        // None for what the target can't have or the game doesn't know, and no more than certain.
        Assert.Equal([new("soaked", 35), new("cracked", 0), new("shocked", 100), new("dazzled", 0)], outlook.Statuses);
        Assert.Equal((borne, hp), (field.Target.Effects, field.Target.Sheet.Hp));
        Assert.Equal(outlook.Damage, Losses(field.Table.Strike(HitOf(field.Caster, "none"), field.Target), "target")[0].Amount);
        // A stronger reaction's.
        Assert.Equal((0, "topple"), (field.Battle.OutlookOf(HitOf(field.Caster, "earth"), field.Target, touch).Damage, field.Battle.OutlookOf(HitOf(field.Caster, "earth"), field.Target, touch).Reactions[0].Id));
        field = new(hero);
        field.Lay(field.Target, "off-balance");
        Assert.Equal(1600, field.Battle.OutlookOf(HitOf(field.Caster, "earth"), field.Target, new() { ReactionStrength = 2 }).Damage);

        SpellOutlook Of(string element, string status, params StatusChance[] statuses)
        {
            var on = new Field(hero);
            on.Lay(on.Target, status);
            return on.Battle.OutlookOf(HitOf(on.Caster, element), on.Target, new(statuses));
        }
        // What a reaction makes certain is, named by the spell or not; one that comes with the Chill has its chance.
        Assert.Equal([new("rooted", 100)], Of("nature", "cracked", new StatusChance("rooted", 20, 3)).Statuses);
        Assert.Equal([new("rooted", 100)], Of("nature", "cracked").Statuses);
        Assert.Equal([new("rooted", 20)], Of("nature", "soaked", new StatusChance("rooted", 20, 3)).Statuses);
        Assert.Equal([new("shocked", 100)], Of("lightning", "soaked", new StatusChance("shocked", 20, 3)).Statuses);
        Assert.Equal([new("cracked", 20), new("shocked", 100)], Of("lightning", "soaked", new StatusChance("cracked", 20, 3)).Statuses);
        Assert.Equal([new("flash-freeze", 40)], Of("ice", "soaked", new StatusChance("chilled", 40, 3)).Reactions);
        Assert.Equal([new("flash-freeze", 0)], Of("ice", "soaked").Reactions);
        // Burning needs a hit that does something.
        Assert.Equal([new("burning", 60)], Of("fire", "soaked", new StatusChance("burning", 60, 3) { SharePercent = 20 }).Statuses);
        Assert.Equal([new("burning", 0)], Of("fire", "soaked", new StatusChance("burning", 60, 3)).Statuses);
        // Who holds the Golden Apex: the mean of its split light, reactions and all.
        var split = new Field(hero, Resisting("fire", 100), held: GoldenApex);
        split.Lay(split.Target, "soaked");
        Assert.Equal(1100 - 275 * 3 / 11.0, split.Battle.OutlookOf(HitOf(split.Caster, "basic"), split.Target, new()).Damage, 9);
    }

    /// <summary>What the game's own don't show but a mod's records can say: stacks of what takes HP or Action Points, stacks that spread, two reactions that end the same, one that ends what does good.</summary>
    [Fact]
    public void AModsRecordsDoAsTheySay()
    {
        using var folder = new ScratchFolder();
        void Write(string path, object record)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(folder[$"data/battle/{path}"])!);
            File.WriteAllText(folder[$"data/battle/{path}.json"], Records.RecordSerializer.ToJson(record.GetType(), record));
        }
        Write("statuses/gash", new BattleStatus { Name = "Gash", Element = "blood", MostStacks = 3, MaxHpLossPercent = 1 });
        Write("statuses/jolt", new BattleStatus { Name = "Jolt", Element = "lightning", MostStacks = 3, ActionPoints = 1 });
        Write("statuses/grace", new BattleStatus { Name = "Grace", Element = "holy", Helps = true });
        Write("reactions/rip", new BattleReaction { Name = "Rip", Element = "wind", Statuses = ["gash"], Spreads = true });
        Write("reactions/seal", new BattleReaction { Name = "Seal", Element = "fire", Statuses = ["gash"], Ends = true, Order = 1 });
        Write("reactions/sear", new BattleReaction { Name = "Sear", Element = "fire", Statuses = ["gash", "grace"], Ends = true, DamagePercent = 10, Order = 2 });
        // (The check says no to this one: the hit is over.)
        Write("reactions/feed", new BattleReaction { Name = "Feed", Element = "ice", Statuses = ["gash"], Feeds = "jolt", MoreStacks = 1, DamagePercent = 50 });
        using var data = new Packs.VirtualFileSystem([Packs.Mount.Folder(folder.Root)]);
        var rules = new BattleRules(OldScenes.Rules.Items, OldScenes.Rules.Sheets) { Elements = BattleElements.Load(data) };
        (Fighter hero, Fighter foe, Fighter other) = (Hero(), Foe(), Foe(id: "other"));
        var table = new Table(rules, hero, foe, other);
        var each = Math.Floor(foe.MaxHp!.Value / 100);

        table.Lay(hero, foe, Sure("gash", 4) with { Stacks = 2, Strength = 1.5 });
        table.Strike(HitOf(hero, "wind"), foe);
        // As strong, as many stacks and as long as it was; the one it came from has no more than before.
        Assert.Equal(("gash x2", "gash x2", 1.5, 4), (Borne(foe), Borne(other), Status(other, "gash").Strength, On(other, "gash")!.Ends!.Value));
        table.Lay(hero, foe, Sure("jolt") with { Stacks = 3 });
        var turn = table.UntilNextTurnOf(foe);
        Assert.Equal(Math.Floor(foe.MaxHp.Value * 3 / 100), Losses(turn, "foe")[0].Amount);
        Assert.True(Losses(turn, "foe")[0].Amount > each * 2);
        Assert.Contains(new TurnBegan("foe", 2), turn);

        var outlook = table.Battle.OutlookOf(HitOf(hero, "ice"), foe, new(Sure("jolt")));
        var happened = table.Strike(HitOf(hero, "ice"), [foe], new(Sure("jolt")), 0);
        Assert.Equal((1000, 1000, 0, 2), (outlook.Damage, Losses(happened, "foe")[0].Amount, Assert.Single(happened.OfType<ElementsReacted>()).DamagePercent, Status(foe, "jolt").Stacks));

        // Two that react to one hit: both told before it, what each ends ends once.
        table.Lay(hero, foe, "grace");
        happened = table.Strike(HitOf(hero, "fire"), foe);
        Assert.Equal(["Seal", "Sear"], happened.Take(2).Select(told => Assert.IsType<ElementsReacted>(told).Reaction.Name));
        Assert.Equal(["Gash", "Grace"], happened.OfType<EffectCured>().Select(cured => cured.Effect.Name));
        Assert.Equal((1100, "jolt x2"), (Losses(happened, "foe")[0].Amount, Borne(foe)));
    }

    /// <summary>Stacks of the largest number there is, one more or as many again: they stay the most, and don't turn round to one.</summary>
    [Fact]
    public void AModsMostStacksStayTheMost()
    {
        var elements = new BattleElements(new Dictionary<string, BattleStatus>
        {
            ["gash"] = new() { Name = "Gash", Element = "blood" }, ["jolt"] = new() { Name = "Jolt", Element = "lightning", MostStacks = int.MaxValue },
        }, new Dictionary<string, BattleReaction> { ["feed"] = new() { Name = "Feed", Element = "ice", Statuses = ["gash"], Feeds = "jolt", MoreStacks = int.MaxValue } });
        var rules = new BattleRules(OldScenes.Rules.Items, OldScenes.Rules.Sheets) { Elements = elements };
        var (hero, foe) = (Hero(), Foe());
        var table = new Table(rules, hero, foe);
        table.Lay(hero, foe, "gash");
        table.Strike(HitOf(hero, "ice"), [foe], new(Sure("jolt")), 0);
        Assert.Equal(int.MaxValue, Status(foe, "jolt").Stacks);
        table.Lay(hero, foe, "jolt");
        Assert.Equal(int.MaxValue, Status(foe, "jolt").Stacks);
    }
}
