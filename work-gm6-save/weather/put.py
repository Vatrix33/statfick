# puts each weather's numbers in battle into its own file (GM5-202), by hand from TestWeatherInBattle.Kinds as it was
import json,collections
D='/tmp/claude-0/s/554588943032/scratchpad/wt/c1/engine/Assets/World/world/weather/'
ranged=lambda p:("effect.weapon-hit-percent",{"amount":p,"weaponType":"ranged"})
acc=lambda p:("effect.weapon-hit-percent",{"amount":p})
heal=lambda p:("effect.healing-received-percent",{"amount":p})
cost=lambda p:("effect.spell-cost-percent",{"amount":p})
stat=lambda t,p:("effect.stat-percent",{"target":t,"amount":p})
miss=lambda p:("effect.incoming-spell-miss-chance",{"amount":p})
K={
"light-rain":(dict(water=5,fire=-5),0,[]),
"heavy-rain":(dict(water=10,fire=-10),0,[]),
"torrential-rain":(dict(water=20,fire=-20),0,[]),
"thunderstorm":(dict(lightning=20,water=10),0,[ranged(-15)]),
"fog":(dict(dark=10),0,[ranged(-20)]),
"gale":(dict(wind=15),0,[ranged(-20)]),
"snowfall":(dict(ice=10,fire=-5),0,[]),
"blizzard":(dict(ice=25,fire=-15),0,[stat("speed",-5),stat("dexterity",-5)]),
"drought":(dict(fire=15,earth=10,ice=-15,water=-15),0,[]),
"sandstorm":(dict(earth=15,wind=10),0,[acc(-15)]),
"hail":(dict(ice=10,earth=10),0,[ranged(-10)]),
"frost":(dict(ice=10,water=-10),0,[]),
"ashfall":(dict(fire=10,earth=5,water=-5,nature=-10),0,[]),
"heavy-ash":(dict(fire=20,earth=15,water=-15,nature=-20),0,[]),
"abyssal-gloom":(dict(dark=10,death=10,blood=10,holy=-10),0,[]),
"spore-bloom":(dict(nature=15),0,[heal(15)]),
"marsh-miasma":(dict(death=15,nature=10),0,[heal(-15)]),
"mana-storm":({},30,[cost(20),miss(5)]),
"aurora":(dict(holy=15,ice=10),0,[cost(10)]),
"blood-moon":(dict(blood=20,dark=15,holy=-15),0,[]),
"starfall":({},10,[]),
}
V={"effect.weapon-hit-percent":1,"effect.healing-received-percent":1,"effect.spell-cost-percent":2,"effect.stat-percent":1,"effect.incoming-spell-miss-chance":1}
import os
assert set(K)|{"clear","overcast"}=={f[:-5] for f in os.listdir(D)}
for k,(spells,every,effects) in K.items():
    w=json.load(open(D+k+'.json'))
    assert "inBattle" not in w and w["$types"]["world.weather"]==1
    w["$types"]["world.weather"]=2; w["$types"]["battle.weather"]=1
    if effects: w["$types"]["effect"]=4
    for t,_ in effects: w["$types"][t]=V[t]
    b={}
    if spells: b["spellDamage"]=spells
    if every: b["everySpellDamage"]=every
    if effects: b["effects"]=[{"$type":t,**v} for t,v in effects]
    w["inBattle"]=b
    json.dump(w,open(D+k+'.json','w'),indent=2)
