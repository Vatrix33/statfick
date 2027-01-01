R='/tmp/claude-0/s/554588943032/scratchpad/wt/c1/engine/Tests/Statventure.Game.Tests/'
def sub(p,a,b):
    p=R+p
    s=open(p,encoding='utf-8').read()
    assert s.count(a)==1,(p,a,s.count(a))
    open(p,'w',encoding='utf-8').write(s.replace(a,b))
sub('World/WorldRecordTests.cs',"using System.Text;\nusing Statventure.Game.Data.World;\n","using System.Text;\nusing Statventure.Game.Data.Effects;\nusing Statventure.Game.Data.World;\n")
sub('World/WorldModTests.cs','Elsewhere = "light-rain", OffRoadSpeed = 0.9 };','Elsewhere = "light-rain", OffRoadSpeed = 0.9, InBattle = new() { SpellDamage = new Dictionary<string, double> { ["fire"] = 15 } } };')
sub('World/WorldModTests.cs','''            Assert.Equal("ember-rain", world.Weather.Keys.Last());
''','''            Assert.Equal("ember-rain", world.Weather.Keys.Last());
            Assert.Equal(15, world.Weather["ember-rain"].InBattle!.SpellDamage["fire"]);
''')
sub('World/WorldModTests.cs','''        { "missing-step", "world/climates''','''        { "weather-in-battle", "world/weather/ember-rain: \\"cold\\" isn't one of the elements: basic, fire, water, earth, wind, lightning, ice, holy, dark, nature, death, blood (at $.inBattle.spellDamage[\\"cold\\"])" },
        { "missing-step", "world/climates''')
sub('World/WorldModTests.cs','''            how == "weather-loop" ? EmberRain with { EasesTo = "ember-rain" } : EmberRain,
''','''            how switch
            {
                "weather-loop" => EmberRain with { EasesTo = "ember-rain" },
                "weather-in-battle" => EmberRain with { InBattle = new() { SpellDamage = new Dictionary<string, double> { ["cold"] = 15 } } },
                _ => EmberRain,
            },
''')
