# mut.py write|labels : puts the broken rules behind Mut.On(n) into the tree (git checkout brings it back), and the driver
import sys, json
T="/tmp/claude-0/s/554588943032/scratchpad/wt/c1/engine/"
D="Game/Statventure.Game.Data/"; G="Game/Statventure.Game/"
files={}; labels={}
def r(f,ks,old,new,names,tests,n=1):
    if f not in files: files[f]=open(T+f).read()
    assert files[f].count(old)==n,(f,files[f].count(old),old)
    files[f]=files[f].replace(old,new)
    ks=ks if isinstance(ks,(tuple,list)) else [ks]; names=names if isinstance(names,(tuple,list)) else [names]
    for k,l in zip(ks,names):
        assert k not in labels,k
        labels[k]=(l,f.split("/")[-1],tests)
WS="WorldStateTests"; WO="WorldStateOracleTests"; LR="LibraryRecordLayoutTests"; SG="SaveGameTests"; GS="GameSessionTests"; GB="GameSessionBattleTests"; BR="BattleReopenTests"; TS="TownShopsTests"; SS="ShopScreenTests"; OR="OldRestTests"; BS="BattleScreenTests"; AP="ApothecaryScreenTests"
W=D+"World/WorldState.cs"
r(W,(1,2,3),"LastRestKm = LastRestKm is { } rested && double.IsFinite(rested) ? Math.Clamp(rested, 0, km) : null,","LastRestKm = LastRestKm is { } rested && (Mut.On(1) || double.IsFinite(rested)) ? Math.Clamp(rested, Mut.On(3) ? double.MinValue : 0, Mut.On(2) ? double.MaxValue : km) : null,",("a last rest that is no number kept","a last rest farther on than the hero came","a last rest before the start"),[WS])
r(W,(4,5,6),"this with { Destination = null, Route = [], LastRestKm = Km };","this with { Destination = Mut.On(4) ? Destination : null, Route = Mut.On(5) ? Route : [], LastRestKm = Mut.On(6) ? LastRestKm : Km };",("a rest leaves the destination","a rest leaves the way","a rest isn't remembered"),[WS,OR])
r(W,7,"&& LastRestKm.Equals(other.LastRestKm);","&& (Mut.On(7) || LastRestKm.Equals(other.LastRestKm));","the last rest not compared",[WS])
r(W,(8,9),"Carriage = Carriage, Km = Km, CaravanTrips = CaravanTrips, BoatTrips = BoatTrips,\n        };","Carriage = Mut.On(8) ? null : Carriage, Km = Km, CaravanTrips = CaravanTrips, BoatTrips = Mut.On(9) ? 0 : BoatTrips,\n        };",("an older world loses its carriage","an older world loses its boat trips"),[WS,LR])
S=D+"Saves/SaveGame.cs"
r(S,(10,11),"public SaveGame Upgrade() => new() { Name = Name, Hero = Hero, Look = Look, World = World };","public SaveGame Upgrade() => new() { Name = Name, Hero = Hero, Look = Mut.On(11) ? null : Look, World = Mut.On(10) ? null : World };",("version 3 loses its world","version 3 loses its look"),[SG,LR,GS])
r(S,12,"public V3 Upgrade() => new() { Name = Name, Hero = Hero, Look = Look };","public V3 Upgrade() => new() { Name = Name, Hero = Hero, Look = Mut.On(12) ? null : Look };","version 2 loses its look",[SG,LR])
r(S,(13,14),"Towns = Towns?.Corrected(items) }","Towns = Mut.On(13) ? Towns : Towns?.Corrected(Mut.On(14) ? null : items) }",("the towns not corrected","the towns corrected without the items"),[SG,GS])
r(D+"Battles/State/BattleState.cs",(15,16),"ReferenceEquals(this, other) || other is not null && RecordSerializer","ReferenceEquals(this, other) || Mut.On(15) && other is not null || !Mut.On(16) && other is not null && RecordSerializer",("every two battles the same","a battle the same only as itself"),[SG])
B=G+"Session/GameSession.Battle.cs"
r(B,17,"        KeepPage(page ?? BattlePage);\n","        if (!Mut.On(17))\n            KeepPage(page ?? BattlePage);\n","the page isn't kept with an action",[GB,BR])
r(B,(18,19),"Change(save => WithBattle(save) with\n        {\n            Hero = hero.Gear","Change(save => (Mut.On(18) ? save : WithBattle(save)) with\n        {\n            Hero = Mut.On(19) ? save.Hero : hero.Gear",("the battle isn't written with an action","the hero isn't written with an action"),[GB])
r(B,(20,21),"Favourites = [.. save.Hero.GearOrEmpty.Favourites.Where(gear.Items.Contains)]","Favourites = [.. (Mut.On(20) ? gear : save.Hero.GearOrEmpty).Favourites.Where(one => Mut.On(21) || gear.Items.Contains(one))]",("the battle's favourites","a star without its item"),[GB])
r(B,(22,77),"=> BattlePage = Battle is null ? BattlePage.Empty : page;","=> BattlePage = Mut.On(22) ? BattlePage : Battle is null && !Mut.On(77) ? BattlePage.Empty : page;",("a target chosen isn't kept","a page kept without a battle"),[GB])
r(B,76,"{ Elements = BattleElements.Read(data) };","{ Elements = Mut.On(76) ? BattleElements.None : BattleElements.Read(data) };","the session's rules without the statuses",[GB,BR])
r(B,23,"        if (Battle is null && Current?.Battle is null)\n","        if (Battle is null && (Mut.On(23) || Current?.Battle is null))\n","a saved battle nobody is in can't be left",[GB])
r(B,(24,25),"        Change(save => save with { Hero = takes?.Invoke(save.Hero) ?? save.Hero, Battle = null });\n","        if (Mut.On(25))\n            Change(save => save with { Hero = takes?.Invoke(save.Hero) ?? save.Hero });\n        Change(save => save with { Hero = Mut.On(25) ? save.Hero : takes?.Invoke(save.Hero) ?? save.Hero, Battle = Mut.On(24) ? save.Battle : null });\n",("a battle left stays in the save","the spoils and the end in two saves"),[GB])
r(B,26,"        return save with { Battle = state };\n","        return Mut.On(26) ? save with { Hero = battle.Find(HeroInBattle)!.Sheet, Battle = state } : save with { Battle = state };\n","what was done with the sheet after a battle undone",[GB])
r(B,67,"        if (RecordChecks.Check(state) is [var problem, ..])\n","        if (!Mut.On(67) && RecordChecks.Check(state) is [var problem, ..])\n","a battle no save takes stops the game",[GB])
r(B,(68,69),"            Log.Warning(\"Session\", $\"the battle can't be saved: {problem}\");\n            return save with { Battle = null };\n","            if (!Mut.On(68))\n                Log.Warning(\"Session\", $\"the battle can't be saved: {problem}\");\n            return Mut.On(69) ? save : save with { Battle = null };\n",("a battle not saved without a word","an older state of the battle stays beside the hero"),[GB])
r(B,27,"        if (RulesOfBattles() is { } rules)\n","        if (RulesOfBattles() is null && Mut.On(27))\n            good = null;\n        if (RulesOfBattles() is { } rules)\n","without rules the battle goes",[GB])
r(B,(28,29,30),"fighter is { Id: HeroInBattle, Side: BattleSide.Party, SummonedBy: null }","(Mut.On(28) || fighter.Id == HeroInBattle) && (Mut.On(29) || fighter.Side == BattleSide.Party) && (Mut.On(30) || fighter.SummonedBy is null)",("a battle without the hero","the hero an enemy","the hero called by another"),[GB])
r(B,31,"fighter.Id == HeroInBattle ? fighter with { Sheet = null } : fighter","fighter.Id == HeroInBattle && !Mut.On(31) ? fighter with { Sheet = null } : fighter","the hero's sheet twice in the save",[GB])
r(B,32,"good is null || RecordChecks.Check(good).Count > 0","good is null || !Mut.On(32) && RecordChecks.Check(good).Count > 0","a battle kept that no save takes",[GB])
r(B,(33,34),"        if (good != battle)\n","        if (good != battle && !Mut.On(33) || Mut.On(34))\n",("a battle put right without a word","a sound battle said to be put right"),[GB])
C=G+"Session/GameSession.cs"
r(C,35,"        if (slot == CurrentSlot && Battle is not null)\n","        if (!Mut.On(35) && slot == CurrentSlot && Battle is not null)\n","the open character opened again as it was last saved",[GB])
r(C,36,"Write(CurrentSlot, WithBattle(Current));","Write(CurrentSlot, Mut.On(36) ? Current : WithBattle(Current));","left without the last choice",[GB])
r(C,37,"CharacterFile.Export(file, WithBattle(Current));","CharacterFile.Export(file, Mut.On(37) ? Current : WithBattle(Current));","a character file without the last choice",[GB])
r(C,(38,39),"        if (corrected.Towns != save.Towns)\n","        if (corrected.Towns != save.Towns && !Mut.On(38) || Mut.On(39))\n",("the towns corrected without a word","sound towns said to be corrected"),[GS])
r(C,40,"        if (corrected.Hero != save.Hero)\n","        if (Mut.On(40) ? corrected != save : corrected.Hero != save.Hero)\n","the towns' counts said to be the hero's numbers",[GS])
r(C,41,"corrected with { Battle = CorrectedBattle(from, corrected) }","corrected with { Battle = Mut.On(41) ? corrected.Battle : CorrectedBattle(from, corrected) }","the battle taken as it is",[GB])
r(C,42,"        if (rules is { } sheets && corrected.Battle is null)\n","        if (rules is { } sheets && (Mut.On(42) || corrected.Battle is null))\n","the hero in a battle held to the sheet",[GB])
r(C,43,"        if (there.World != corrected.World)\n","        if (!Mut.On(43) && there.World != corrected.World)\n","the world corrected without a word",[GS])
r(C,71,"RecordChecks.Check(save with { Battle = null }, _data,","RecordChecks.Check(save with { Battle = Mut.On(71) ? save.Battle : null }, _data,","a character file refused for what its battle names",[GB])
r(C,72,"corrected with { World = world };","corrected with { World = world, Towns = Mut.On(72) ? null : corrected.Towns };","the towns lost with a new world",[GB])
r(C,79,"corrected with { World = world, Towns","(Mut.On(79) ? corrected with { Battle = null } : corrected) with { World = world, Towns","the battle lost with a new world",[GB])
r(D+"Items/ItemRules.cs",78,"when (e is ForgeRulesException or KeyNotFoundException)","when (e is ForgeRulesException || e is KeyNotFoundException && !Mut.On(78))","a type whose file can't be read stops the game",[GS])
P=G+"Screens/Battle/BattleScreen.cs"
r(P,44,"        parts.Session.Opened += Opened;\n","        if (!Mut.On(44))\n            parts.Session.Opened += Opened;\n","a saved battle doesn't open its page",[GB])
r(P,45,"session.RulesOfBattles() is { } rules && !HeroFlow.Needs(save, rules.Sheets) && !Reopen(state)","(session.RulesOfBattles() is null ? Mut.On(45) : (Mut.On(46) || !HeroFlow.Needs(save, session.RulesOfBattles()!.Sheets)) && !Reopen(state))",("without rules the page drops the battle",),[GB])
labels[46]=("a hero not finished is shown in the battle","BattleScreen.cs",[GB])
r(P,47,"                    _parts!.Session.KeepPage(Page);\n","                    if (!Mut.On(47))\n                        _parts!.Session.KeepPage(Page);\n","the target chosen isn't told the session",[GB])
r(P,73,"            session.LeaveBattle();\n","            if (!Mut.On(73))\n                session.LeaveBattle();\n","a battle that can't be opened stays in the save",[GB,BR])
r(P,74,"        _parts!.Session.SaveBattle(Page);\n","        if (!Mut.On(74) || Now?.Outcome is null)\n            _parts!.Session.SaveBattle(Page);\n","a battle's end isn't saved",[GB,BR])
H=G+"Screens/Shops/TownShops.cs"
r(H,48,"            State = save.Towns ?? new();\n","            State = Mut.On(48) ? new() : save.Towns ?? new();\n","the save's towns not taken",[TS])
r(H,(49,70),"            _minutes = save.World?.Minute ?? FirstMinute;\n","            if (!Mut.On(49))\n                _minutes = save.World?.Minute ?? (Mut.On(70) ? _minutes : FirstMinute);\n",("the world's hour not taken","the last one's hour for who has no world"),[TS])
r(H,50,"        _parts!.Ui.Document.QueueMicrotask(SaveGoods);\n","        if (!Mut.On(50))\n            _parts!.Ui.Document.QueueMicrotask(SaveGoods);\n","goods looked at aren't saved",[TS])
r(H,75,"is not { } save || State == (save.Towns ?? new()))","is not { } save || !Mut.On(75) && State == (save.Towns ?? new()))","goods that are saved already saved again",[TS])
r(H,51,"        SavesGoods = true;\n","        SavesGoods = !Mut.On(51);\n","the window written twice for its goods",[TS])
r(H,52,"            SavesGoods = false;\n","            SavesGoods = Mut.On(52);\n","the window never written again",[TS,SS])
r(H,(53,54),"        World = change is not null && save.World is { } world ? change(world) : save.World,\n        Towns = State,\n","        World = change is not null && !Mut.On(53) && save.World is { } world ? change(world) : save.World,\n        Towns = Mut.On(54) ? save.Towns : State,\n",("the carriage paid and not got","a trade without the towns"),[SS,TS])
r(H,(55,56),"        _parts?.Session.Current?.World is not { } world ? CarriageOffer.NotSoldYet\n        : world.Carriage is not null ? CarriageOffer.Owned\n","        _parts?.Session.Current?.World is not { } world ? Mut.On(55) ? CarriageOffer.ForSale : CarriageOffer.NotSoldYet\n        : world.Carriage is not null && !Mut.On(56) ? CarriageOffer.Owned\n",("a carriage for sale without a world","the carriage sold twice"),[SS])
r(H,(57,58,59),"        Keep(state.Hero with { Purse = ShopRules.Spend(state.Hero.Purse, TradeRules.CarriagePrice)! }, world => world with { Carriage = new() });\n","        if (Mut.On(59))\n            Keep(state.Hero with { Purse = ShopRules.Spend(state.Hero.Purse, TradeRules.CarriagePrice)! });\n        Keep(Mut.On(57) ? state.Hero : state.Hero with { Purse = Mut.On(59) ? _parts!.Session.Current!.Hero.Purse : ShopRules.Spend(state.Hero.Purse, TradeRules.CarriagePrice)! }, world => world with { Carriage = new() { On = Mut.On(58) } });\n",("the carriage for nothing","the carriage driven as it is bought","the money and the carriage in two saves"),[SS])
r(H,(60,61,62,63),"is { Zone.Kind: ContinentZoneKind.Town, Place: { } place } ground\n            ? new(new(place.Id, ground.Region.Id, place.Kind == WorldNames.CastleCity, Vampiric: place.Access is { Class: \"vampire\" }), place.Name) : null;","is { Place: { } place } ground && (Mut.On(60) || ground.Zone.Kind == ContinentZoneKind.Town)\n            ? new(new(place.Id, Mut.On(61) ? \"\" : ground.Region.Id, place.Kind == WorldNames.CastleCity || Mut.On(62), Vampiric: place.Access is { Class: \"vampire\" } && !Mut.On(63)), place.Name) : null;",("a keep that lets nobody in is a town to shop in","the settlement without its region","every settlement a castle city","the Vampires' keep with the usual clothes"),[TS])
r(H,64,"classes: classes)","classes: Mut.On(64) ? null : classes)","the hero's classes not asked at the gate",[TS])
r(G+"Screens/Shops/ShopScreen.cs",65,"if (IsOpen && !towns.SavesGoods)","if (IsOpen && (Mut.On(65) || !towns.SavesGoods))","the shop written anew for its goods",[TS])
r(G+"Screens/Shops/ApothecaryScreen.cs",66,"if (IsOpen && !towns.SavesGoods)","if (IsOpen && (Mut.On(66) || !towns.SavesGoods))","the Apothecary's written anew for her goods",[TS])
W2="/tmp/claude-0/s/554588943032/scratchpad/work-gm6-save/"
DRIVER='''using System.Reflection;
using System.Text.Json;

using Statventure.Game.Data.Battles;
namespace Statventure.Game.Tests;

public class MutDriver
{
    [Fact]
    public async Task Drive()
    {
        var folder = "%s";
        var labels = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(File.ReadAllText(folder + "labels.json"))!;
        var done = folder + "driven.txt";
        File.WriteAllText(done, "");
        var methods = new Dictionary<string, List<(string Name, Func<Task> Run)>>();
        foreach (var type in labels.Values.SelectMany(one => one[2].EnumerateArray().Select(name => name.GetString()!)).Distinct())
            methods[type] = [.. Cases(typeof(MutDriver).Assembly.GetType("Statventure.Game.Tests." + type)!)];
        var sound = new Dictionary<string, HashSet<string>>();
        foreach (var (type, cases) in methods)
            foreach (var (name, run) in cases)
                if (await Fails(run) is { } broken)
                {
                    // (One that fails unbroken shows nothing.)
                    sound.TryAdd(type, []);
                    sound[type].Add(name);
                    File.AppendAllText(done, $"UNBROKEN FAILS {type}.{name}: {broken}\\n");
                }
        foreach (var (key, label) in labels)
        {
            var found = "";
            Mut.One = int.Parse(key);
            foreach (var type in label[2].EnumerateArray().Select(name => name.GetString()!))
                foreach (var (name, run) in methods[type])
                    if (found == "" && !(sound.TryGetValue(type, out var skip) && skip.Contains(name)) && await Fails(run) is { } why)
                        found = $"{type}.{name}: {why}";
            Mut.One = 0;
            File.AppendAllText(done, $"{key} {(found == "" ? "NOT NOTICED" : "noticed")} {label[0].GetString()} ~ {found}\\n");
        }
        File.AppendAllText(done, "DRIVEN\\n");
    }

    // What writing a character in a battle against 50 costs, beside the same character in none.
    [Fact]
    public void Costs()
    {
        using var s = new BattleScenes();
        s.Open(s.Hero([BattleScenes.Health]));
        void Time(string what, Action act)
        {
            for (var i = 0; i < 5; i++)
                act();
            var clock = System.Diagnostics.Stopwatch.StartNew();
            for (var i = 0; i < 20; i++)
                act();
            File.AppendAllText("%s" + "cost.txt", $"{what}: {clock.Elapsed.TotalMilliseconds / 20:0.00} ms\\n");
        }
        Time("no battle", () => s.Session.Change(save => save));
        foreach (var many in new[] { 1, 50 })
        {
            s.Session.EnterBattle(new(s.Rules, [new Fighter(Session.GameSession.HeroInBattle, "You", Data.Battles.BattleSide.Party, s.Saved), .. Enumerable.Range(1, many).Select(n => BattleScenes.Enemy(n, "Bandit"))], () => 0.5));
            Time($"against {many}", () => s.Session.SaveBattle());
            File.AppendAllText("%s" + "cost.txt", $"  {Records.RecordSerializer.ToBinary(s.Session.Current!).Length} bytes\\n");
            s.Session.LeaveBattle();
        }
    }

    static async Task<string?> Fails(Func<Task> run)
    {
        try
        {
            await run();
            return null;
        }
        catch (Exception e)
        {
            var inner = e is TargetInvocationException { InnerException: { } real } ? real : e;
            return inner.Message.Split('\\n')[0];
        }
    }

    static IEnumerable<(string, Func<Task>)> Cases(Type type)
    {
        foreach (var method in type.GetMethods().Where(one => one.GetCustomAttribute<FactAttribute>() is not null))
        {
            var rows = method.GetCustomAttributes<InlineDataAttribute>().Select(row => row.GetData(method).First()).ToList();
            if (method.GetCustomAttribute<TheoryAttribute>() is not null && rows.Count == 0)
                continue;
            foreach (var row in rows.Count == 0 ? [[]] : rows)
                yield return (method.Name, async () =>
                {
                    var test = Activator.CreateInstance(type);
                    try
                    {
                        if (method.Invoke(test, row) is Task task)
                            await task;
                    }
                    finally
                    {
                        (test as IDisposable)?.Dispose();
                    }
                });
        }
    }
}
''' % (W2,W2,W2)
ONLY=[int(x) for x in sys.argv[2:]]
json.dump({str(k):labels[k] for k in sorted(labels) if not ONLY or k in ONLY},open(W2+"labels.json","w"),indent=1)
print(len(labels),"missing",sorted(set(range(1,max(labels)+1))-set(labels)))
if sys.argv[1:2]==["write"]:
    for f,s in files.items(): open(T+f,"w").write(s)
    open(T+D+"Mut.cs","w").write('/// <summary>One broken rule at a time.</summary>\npublic static class Mut\n{\n    public static int One = int.TryParse(Environment.GetEnvironmentVariable("MUT"), out var one) ? one : 0;\n    public static bool On(int which) => One == which;\n}\n')
    open(T+"Tests/Statventure.Game.Tests/MutDriver.cs","w").write(DRIVER)
