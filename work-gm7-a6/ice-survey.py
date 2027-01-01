import re,sys
ICE="Frost Shard|Ice Bolt|Minor Cold|Ice Shield|Icy Burst|Dragonbreath - Frost Form|Sudden Spike|Freezing Spray|Dragonbreath - Rimefang|Glacial Prison|Icebound Aegis|Hail Curtain|Absolute Zero|Glacial Spear|Frozen Sanctuary|Shatterstorm|Dragonbreath - Winter Dominion|Frost Prison|Crystal Bulwark|Summon - Ice Elemental|Glacial Eclipse|Absolute Spear|Frozen Mercy|Permafrost Torrent|Glacial Lance|Whiteout Veil|Zero Horizon|Everfrost Spike|Glacial Silence|Winter's Needle|The Unending Winter|Frost Nip|Frost Weapon|Icicle Volley|Frost Armor|Ice Block|Numbing Frost|Ice Mirror|Frozen Ground|Cryostasis|Glacier Crash|Winter's Embrace|Frost Nova|Rime Spike|Frozen Tomb".split("|")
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
