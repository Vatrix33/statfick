# page.py: films/*.webp -> battle-looks.html, self-contained
import base64,os,sys
F="films/"
def data(name):
    p=F+name
    if not os.path.exists(p): return None
    return "data:image/"+("png" if name.endswith("png") else "webp")+";base64,"+base64.b64encode(open(p,"rb").read()).decode()
def film(name,manner,alt):
    a,s=data(f"{name}-{manner}.webp"),data(f"{name}-{manner}.still.webp")
    label={"ink":"A","light":"B"}[manner]
    if not a: return f'<figure class="film missing"><b class="tag">{label}</b><p>Not taken yet.</p></figure>'
    return f'<figure class="film"><b class="tag">{label}</b><picture><source media="(prefers-reduced-motion: reduce)" srcset="{s}"><img class="moving" src="{a}" alt="{alt}, manner {label}"></picture></figure>'
# What the still shows close up, px of the page at scale 1 inside the picture: left, top, width, height.
CLOSE={"1-hit":(242,70,220,250),"2-critical":(232,60,240,272),"3-miss":(225,70,220,250),"4-burning":(92,30,220,250),"4-night":(92,30,220,250),"5-steam":(232,30,240,272),"6-fall":(290,170,250,150),"7-lies":(0,170,250,150),"8-calm":(242,70,220,250)}
def close(name,manner):
    from PIL import Image
    raw=f"raw/{name}-{manner}.png"
    if not os.path.exists(raw): return None
    x,y,w,h=(2*v for v in CLOSE[name])
    Image.open(raw).convert("RGB").crop((x,y,x+w,y+h)).save(F+f"{name}-{manner}.close.webp",quality=86,method=6)
    return data(f"{name}-{manner}.close.webp")
def still(name,manner,alt):
    s=close(name,manner); label={"ink":"A","light":"B"}[manner]
    return f'<button class="still" type="button" aria-label="Enlarge: {alt}, manner {label}"><b class="tag">{label}</b><img src="{s}" alt=""></button>' if s else ""
def pair(name,title,text,alt,extra=""):
    return f'''<section class="event"><h3>{title}</h3><p>{text}</p>
<div class="films">{film(name,"ink",alt)}{film(name,"light",alt)}</div>
<div class="stills">{still(name,"ink",alt)}{still(name,"light",alt)}</div>{extra}</section>'''
def stills(name,title,text,alt):
    return f'''<section class="event"><h3>{title}</h3><p>{text}</p><div class="stills">{still(name,"ink",alt)}{still(name,"light",alt)}</div></section>'''
def choice(n,text):
    return f'''<fieldset class="choice" data-n="{n}"><legend>{n}: your choice</legend>
<label><input type="radio" name="c{n}" value="a"> {n}a <small>drawn, my recommendation</small></label>
<label><input type="radio" name="c{n}" value="b"> {n}b <small>light</small></label><p>{text}</p></fieldset>'''
def icons():
    cells=[]
    for sc in ("1","1.65"):
        for m,l in (("none","today"),("ink","A"),("light","B")):
            d=data(f"icon-{m}-{sc}.png")
            if d:
                from PIL import Image
                w,h=Image.open(F+f"icon-{m}-{sc}.png").size
                if w>112:
                    Image.open(F+f"icon-{m}-{sc}.png").convert("RGB").crop(((w-112)//2,0,(w-112)//2+112,h)).save(F+f"cut-{m}-{sc}.png")
                    d,w=data(f"cut-{m}-{sc}.png"),112
                cells.append(f'<figure><img src="{d}" width="{w}" height="{h}" alt="Burning, {l}, scale {sc}"><figcaption>{l}<br><small>scale {sc}</small></figcaption></figure>')
    return f'<section class="event"><h3>Its icon over the fighter</h3><p>Today every harm has the same ▼. Each status would get its own small picture, drawn like its flames. At the interface scales 1 and 1.65, in the game\'s own size:</p><div class="icons">{"".join(cells)}</div></section>' if cells else ""
body=f'''
<header><h1>How a battle looks</h1>
<p>Four samples, each in two manners. The game made every picture: the same fighters, the same stage, the same numbers.</p>
<dl><dt>A, drawn</dt><dd>A blow is a drawing: paper, ink lines and a few plain colours, three or four pictures and it is gone. It has the same line as the figures.</dd>
<dt>B, light</dt><dd>A blow is light: glow, sparks and soft smoke, and the stage shakes.</dd></dl>
<p><b>I recommend A in all four.</b> It reads as part of the figures, and as well by day as at night; light is pale on a bright meadow.</p>
<p class="how"><b>How to answer:</b> one letter for each number, for example <b>1a 2b 3a 4a</b>. A letter and a wish is just as good: “1a, but smaller”.</p></header>
<h2 id="s1"><span>1</span> A blow</h2>
{pair("1-hit","It hits","A: the sword leaves a stroke of paper, a small star shows where it lands, and whoever is struck turns to paper for an instant. B: the sword leaves a trail of light, sparks fly, a small shake.","A sword blow that hits")}
{pair("2-critical","It hits critically","Told apart without the number. A: two strokes cross before a large red and gold burst, and everything stands still for a tenth of a second. B: two trails, a flash, a ring, many sparks, a strong shake.","A critical blow")}
{pair("3-miss","It misses","A: only the thin stroke that went by, and dust at the feet of whoever stepped back. B: a pale trail. Neither has a star, a flash or sparks.","A blow that misses")}
{stills("8-calm","With reduced motion","Whoever has reduced motion set, or animations off, sees one still picture of each for a moment: the hit here, with nothing shaking and nobody moving.","A hit without movement")}
{choice(1,"The hit, the critical one and the miss belong together.")}
<h2 id="s2"><span>2</span> A status: Burning</h2>
{pair("4-burning","It catches fire, and the fire hurts at the turn","A: drawn flames that change their picture eight times a second, behind and on the body, and a spark now and then. B: soft glowing fire and embers. When the turn's harm comes, the fire leaps up.","A fighter on fire")}
{stills("4-night","The same on a dark stage","The regions get their own stages later; some will be dark. B gains there, A stays what it is.","A fighter on fire at night")}
{icons()}
{choice(2,"The other eleven statuses would follow the same manner.")}
<h2 id="s3"><span>3</span> A reaction: Steam</h2>
{pair("5-steam","Water strikes someone who burns","The flames go out in steam. The name of the reaction stands over it for a moment. A: water and clouds as drawings, the name on a strip of paper. B: white smoke and blue sparks, the name in light.","Water on fire: steam")}
{choice(3,"The other eleven reactions would follow the same manner.")}
<h2 id="s4"><span>4</span> A fall</h2>
{pair("6-fall","An enemy falls, lies there and fades","A: dust where the body lands; it turns to paper as it goes, and scraps of paper rise. B: soft dust and a small shake; points of light rise from it as it goes.","An enemy falls and fades")}
{pair("7-lies","A hero falls and lies there","Heroes stay until the battle ends or someone raises them. A: the colours leave them, only the drawing is left. B: they keep pale colours, and a few points of light rise.","A fallen hero")}
{choice(4,"The films also show how the figures pass from one movement into the next. If something jerks, say so.")}
<footer id="answer"><h2>Your answer</h2><output id="said">Choose above, or just write it.</output><button type="button" id="copy" hidden>Copy</button></footer>
<nav aria-label="Films"><button type="button" id="slow" aria-pressed="false">Slow</button><a href="#s1">1</a><a href="#s2">2</a><a href="#s3">3</a><a href="#s4">4</a><a href="#answer">Answer</a></nav>
<dialog id="large"><img alt=""><button type="button">Close</button></dialog>
'''
css='''
:root{color-scheme:light dark;--paper:#f6efe1;--card:#fffaf0;--ink:#2a1f18;--soft:#6a5a4c;--line:#d8c8ac;--accent:#a8432f}
@media (prefers-color-scheme:dark){:root{--paper:#1b1815;--card:#26221d;--ink:#f1e8d8;--soft:#b8aa96;--line:#453c32;--accent:#f0a08a}}
:root[data-theme=light]{color-scheme:light;--paper:#f6efe1;--card:#fffaf0;--ink:#2a1f18;--soft:#6a5a4c;--line:#d8c8ac;--accent:#a8432f}
:root[data-theme=dark]{color-scheme:dark;--paper:#1b1815;--card:#26221d;--ink:#f1e8d8;--soft:#b8aa96;--line:#453c32;--accent:#f0a08a}
*{box-sizing:border-box}[hidden]{display:none!important}html{scroll-behavior:smooth;scroll-padding-top:12px}
@media (prefers-reduced-motion:reduce){html{scroll-behavior:auto}}
body{margin:0 auto;padding:20px 14px 84px;max-width:1140px;background:var(--paper);color:var(--ink);font:16px/1.5 system-ui,sans-serif}
h1,h2,h3{font-family:Georgia,"Times New Roman",serif;font-weight:400;line-height:1.15;margin:0;text-wrap:balance}
h1{font-size:2rem}h2{font-size:1.6rem;margin:44px 0 4px;padding-top:18px;border-top:2px solid var(--ink)}h2 span{color:var(--accent);margin-right:.2em}
h3{font-size:1.2rem;margin-top:22px}p{margin:8px 0;max-width:68ch}dl{margin:14px 0;display:grid;gap:10px}dt{font-weight:700}dd{margin:0;max-width:66ch}
.how{padding:10px 12px;border:1px solid var(--line);border-radius:6px;background:var(--card)}
.films,.stills{display:grid;gap:8px;margin-top:10px}.stills{grid-template-columns:1fr 1fr}
@media (min-width:760px){.films{grid-template-columns:1fr 1fr}}
.film,.still{position:relative;margin:0;padding:0;border:0;border-radius:5px;overflow:hidden;background:#84ab5f;display:block;width:100%;cursor:inherit}
.film.missing{min-height:120px;display:grid;place-items:center;color:#1c1712}
.still{cursor:zoom-in}@media (min-width:760px){.stills{grid-template-columns:repeat(2,minmax(0,440px))}}.film img,.still img{display:block;width:100%;height:auto}
.tag{position:absolute;z-index:1;left:8px;top:8px;display:grid;place-items:center;width:28px;height:28px;border-radius:50%;background:#2a1f18;color:#fbf3df;font:700 15px/1 system-ui,sans-serif}
.still .tag{width:22px;height:22px;font-size:12px;left:6px;top:6px}
.icons{display:grid;grid-template-columns:repeat(3,112px);gap:12px 10px;margin-top:10px;align-items:end}.icons figure{margin:0;text-align:center;font-size:.875rem}.icons img{display:block;border-radius:4px;margin:0 auto 4px;max-width:100%}.icons small{color:var(--soft)}
.choice{margin:22px 0 0;padding:10px 14px 12px;border:1px solid var(--line);border-radius:6px;background:var(--card)}legend{font-weight:700;padding:0 4px}
.choice label{display:flex;align-items:center;gap:8px;min-height:44px}.choice input{width:20px;height:20px;accent-color:var(--accent)}.choice small{color:var(--soft)}.choice p{margin:4px 0 0;color:var(--soft);font-size:.9375rem}
output{display:block;margin:10px 0;font-size:1.25rem}
button,nav a{font:600 1rem/1 system-ui,sans-serif;color:inherit}
nav button,nav a,#copy,dialog button{display:inline-grid;place-items:center;min-width:44px;min-height:44px;padding:0 12px;border:1px solid var(--line);border-radius:6px;background:var(--card);color:var(--ink);text-decoration:none;cursor:pointer}
nav{position:fixed;z-index:5;left:0;right:0;bottom:0;display:flex;justify-content:center;gap:6px;padding:8px 8px calc(8px + env(safe-area-inset-bottom));background:var(--paper);border-top:1px solid var(--line)}
nav button[aria-pressed=true]{background:var(--ink);color:var(--paper)}
:focus-visible{outline:3px solid var(--accent);outline-offset:2px}
dialog{padding:0;border:0;max-width:100vw;max-height:100vh;width:min(720px,100vw);background:transparent}dialog::backdrop{background:rgba(10,8,6,.85)}dialog img{display:block;width:100%;height:auto}dialog button{margin:10px auto;display:grid}
'''
js='''
const slow=document.getElementById("slow"),films=[...document.querySelectorAll("img.moving")];
// A film is a WebP whose frames say how long each is seen: four times as long is a quarter as fast.
function slowed(src){const at=src.indexOf(",")+1,text=atob(src.slice(at)),bytes=Uint8Array.from(text,c=>c.charCodeAt(0)),view=new DataView(bytes.buffer);
for(let i=12;i+8<=bytes.length;){const name=String.fromCharCode(...bytes.subarray(i,i+4)),size=view.getUint32(i+4,true);
if(name==="ANMF"){const t=i+20;let ms=(bytes[t]|bytes[t+1]<<8|bytes[t+2]<<16)*4;bytes[t]=ms&255;bytes[t+1]=ms>>8&255;bytes[t+2]=ms>>16&255}i+=8+size+(size&1)}
let out="";for(let i=0;i<bytes.length;i+=32768)out+=String.fromCharCode(...bytes.subarray(i,i+32768));return src.slice(0,at)+btoa(out)}
slow.onclick=async()=>{const on=slow.getAttribute("aria-pressed")!=="true";slow.setAttribute("aria-pressed",on);
films.sort((a,b)=>Math.abs(a.getBoundingClientRect().top-200)-Math.abs(b.getBoundingClientRect().top-200));
for(const film of films){if((slow.getAttribute("aria-pressed")==="true")!==on)return;film.fast??=film.src;film.src=on?(film.slow??=slowed(film.fast)):film.fast;await new Promise(r=>setTimeout(r))}};
const large=document.getElementById("large");
for(const still of document.querySelectorAll(".still"))still.onclick=()=>{large.firstElementChild.src=still.querySelector("img").src;large.showModal()};
large.onclick=()=>large.close();
const said=document.getElementById("said"),copy=document.getElementById("copy");
addEventListener("change",()=>{const all=[1,2,3,4].map(n=>document.querySelector(`input[name=c${n}]:checked`)).map((c,i)=>c?(i+1)+c.value:null);
said.textContent=all.filter(Boolean).join(" ")+(all.includes(null)?" …":"");copy.hidden=false});
copy.onclick=async()=>{try{await navigator.clipboard.writeText(said.textContent);copy.textContent="Copied"}catch{copy.textContent="Mark and copy it above"}};
'''
html=f'<!DOCTYPE html>\n<html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1,viewport-fit=cover"><title>How a battle looks</title><style>{css}</style></head><body>{body}<script>{js}</script></body></html>\n'
open("battle-looks.html","w").write(html); print(len(html)//1024,"KB")
