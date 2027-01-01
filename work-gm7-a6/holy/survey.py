import re,sys
ICE="Holy Bolt|Lesser Heal|Lesser Restoration|Blessing of Dawn|Hallowed Strike|Bless Weapon|Minor Ward|Contempt|Holy Target|Radiant Seal|Ward of Light|Reprimand|Radiant Judgment|Greater Heal|Consecrated Ward|Luminous Verdict|Sacred Flame|Mending Vow|Solar Verdict|Divine Restoration|Hallowed Ground|Summon - Radiant Sentinel|Devoted Aura|Radiant Burst|Dawn's Edict|Mercy of the Sun|Radiant Spear|Dragonbreath - Dawnfire|Dawn's Shelter|Resurrection|Aegis of Faith|Judgment of Noon|Seraphic Lance|Sanctuary Hymn|Dawnbringer|Consecrated Wave|Verdict of Light|Dawn Shelter|Hallowed Refuge|Summon - Golden Dragon|Celestial Judgment|Piercing Radiance|Seraphic Shelter|Solar Condemnation|Last Grace|Genesis Dawn".split("|")
text=open("Docs/Game/Survey/magic-content.md").read().split("\n")
sec=""
for n in ICE:
    print("==",n)
    sec="";st=""
    for l in text:
        if l.startswith("#"): sec=l[:30]
        if not re.match(r"#+ (6|7|8|9|10)",sec): continue
        m=re.match(r"- \*\*([A-Z][^*]+)\*\*: \d+ spells",l)
        if m: st=m[1]
        if n in l:
            head=l[:60].replace("\n"," ")
            for m in re.finditer(re.escape(n)+r"[^;]*(?:\([^()]*(?:\([^()]*\)[^()]*)*\))?[^;|]*",l):
                print("   ",sec[:10],"|",st if "6.3" in sec else "","|",re.match(r"\s*[-|]\s*\*?([^|*]*)",l)[1].strip()[:50] if re.match(r"\s*[-|]\s*\*?([^|*]*)",l) else l[:30],"|",m[0][:260])
