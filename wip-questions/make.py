import importlib.util, html, json
s=importlib.util.spec_from_file_location('q','/tmp/claude-0/s/554588943032/scratchpad/work-questions/q.py'); m=importlib.util.module_from_spec(s); s.loader.exec_module(m)
e=html.escape
out=[]; n=0
for gi,(name,intro,items) in enumerate(m.G):
    out.append(f'<section id="g{gi}"><h2>{e(name)}</h2><p class="intro">{e(intro)}</p>')
    for it in items:
        n+=1
        out.append(f'<fieldset data-id="{it["id"]}" data-rec="{it["rec"]}"><legend><span class="t">{e(it["t"])}</span> <span class="id">{it["id"]}</span></legend>')
        if it['note']: out.append(f'<p class="note">{e(it["note"])}</p>')
        for k,o in enumerate(it['o']):
            tag=('<em class="built">built now</em>' if k==0 else '')+('<em class="rec">I recommend</em>' if k==it['rec'] and it['rec'] else '')
            out.append(f'<label><input type="radio" name="{it["id"]}" value="{k}"{" checked" if k==0 else ""}><span class="o"><b>{"abcdef"[k]}</b> {e(o)}{tag}</span></label>')
        out.append(f'<input class="own" type="text" placeholder="Something else, or a remark" aria-label="Remark on {it["id"]}"></fieldset>')
    out.append('</section>')
nav=''.join(f'<a href="#g{i}">{e(g[0].split(" (")[0])} <i>{len(g[2])}</i></a>' for i,g in enumerate(m.G))
page='''<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>The night's questions</title><style>
:root{color-scheme:light dark;--bg:#f6f1e7;--card:#fffdf8;--ink:#2b2320;--soft:#6d5f57;--line:#dccfbd;--built:#2f6b52;--rec:#a8481f;--on:#f0e4d2}
@media(prefers-color-scheme:dark){:root{--bg:#1d1917;--card:#282220;--ink:#f1e8dc;--soft:#b7a89b;--line:#453b36;--built:#7fcaa6;--rec:#f0986a;--on:#3a302b}}
*{box-sizing:border-box}body{margin:0;background:var(--bg);color:var(--ink);font:17px/1.45 system-ui,sans-serif;padding-bottom:150px}
main,header{max-width:720px;margin:0 auto;padding:0 16px}header{padding-top:22px}h1{font-size:1.6rem;line-height:1.2;margin:0 0 8px;text-wrap:balance}h2{font-size:1.25rem;margin:34px 0 2px;text-wrap:balance}
.intro{color:var(--soft);margin:0 0 12px}nav{display:flex;flex-wrap:wrap;gap:8px;margin:14px 0 0}nav a{color:var(--ink);text-decoration:none;border:1px solid var(--line);border-radius:18px;padding:8px 13px;font-size:.9rem;background:var(--card)}nav i{color:var(--soft);font-style:normal}
fieldset{border:1px solid var(--line);border-radius:12px;background:var(--card);margin:0 0 14px;padding:12px 14px 14px;min-width:0}fieldset.changed{border-color:var(--rec);box-shadow:inset 3px 0 0 var(--rec)}
legend{float:left;width:100%;padding:0;margin:0 0 6px;font-weight:650}legend+*{clear:both}.id{color:var(--soft);font-weight:400;font-size:.8rem;white-space:nowrap}.note{margin:0 0 8px;color:var(--soft);font-size:.95rem}
label{display:flex;gap:11px;padding:10px 8px;border-radius:9px;min-height:44px;align-items:flex-start;cursor:pointer}label:has(:checked){background:var(--on)}input[type=radio]{width:20px;height:20px;margin:2px 0 0;flex:none;accent-color:var(--rec)}
.o{min-width:0;overflow-wrap:anywhere}.o b{color:var(--soft);font-weight:600;margin-right:3px}em{font-style:normal;font-size:.78rem;font-weight:650;margin-left:8px;white-space:nowrap}.built{color:var(--built)}.rec{color:var(--rec)}
.own{width:100%;margin-top:8px;padding:10px 12px;border:1px solid var(--line);border-radius:9px;background:transparent;color:inherit;font:inherit;font-size:16px}
footer{position:fixed;inset:auto 0 0;background:var(--card);border-top:1px solid var(--line);padding:10px 16px calc(10px + env(safe-area-inset-bottom))}footer>div{max-width:720px;margin:0 auto}
#answer{max-height:76px;overflow:auto;font-size:.92rem;overflow-wrap:anywhere;margin:0 0 8px;user-select:all}.row{display:flex;gap:10px}button{font:inherit;font-weight:600;border-radius:10px;border:1px solid var(--line);padding:10px 14px;min-height:44px;background:var(--card);color:var(--ink);cursor:pointer}#copy{background:var(--rec);border-color:var(--rec);color:#fff;flex:1}@media(prefers-color-scheme:dark){#copy{color:#1d1917}}
</style></head><body><header><h1>The night's questions</h1><p>I built my pick wherever something was open, as you said. Each question shows what is <b class="built">built now</b>; it stays unless you choose something else. Where I would change it, it says <b class="rec">I recommend</b>.</p><p>At the end, press <b>Copy my answer</b> below and paste it into our chat. “All as built” is a full answer too. Your marks stay on this device.</p><nav>'''+nav+'''</nav></header><main>'''+''.join(out)+'''</main><footer><div><p id="answer"></p><div class="row"><button id="copy">Copy my answer</button><button id="recs">Take all I recommend</button></div></div></footer><script>
const L='abcdef',S='nights-questions',F=[...document.querySelectorAll('fieldset')];let store={};try{store=JSON.parse(localStorage.getItem(S))||{}}catch{}
const pick=f=>+f.querySelector(':checked').value,own=f=>f.querySelector('.own');
for(const f of F){const s=store[f.dataset.id];if(s){const r=f.querySelector(`[value="${s[0]}"]`);if(r)r.checked=true;own(f).value=s[1]||''}}
function show(){const parts=[],kept={};for(const f of F){const k=pick(f),w=own(f).value.trim(),c=k>0||!!w;f.classList.toggle('changed',c);if(c){kept[f.dataset.id]=[k,own(f).value];parts.push(f.dataset.id+(k>0?' '+L[k]:'')+(w?' “'+w+'”':''))}}
document.getElementById('answer').textContent=parts.length?'All as built, except: '+parts.join('; ')+'.':'All as built.';try{localStorage.setItem(S,JSON.stringify(kept))}catch{}}
document.addEventListener('input',show);document.getElementById('recs').onclick=()=>{for(const f of F)if(+f.dataset.rec&&pick(f)===0)f.querySelector(`[value="${f.dataset.rec}"]`).checked=true;show()};
document.getElementById('copy').onclick=async e=>{const t=document.getElementById('answer').textContent,b=e.target;try{await navigator.clipboard.writeText(t);b.textContent='Copied'}catch{const r=document.createRange();r.selectNodeContents(document.getElementById('answer'));const s=getSelection();s.removeAllRanges();s.addRange(r);b.textContent=document.execCommand('copy')?'Copied':'Marked: copy it by hand'}setTimeout(()=>b.textContent='Copy my answer',2500)};show();
</script></body></html>'''
open('/tmp/claude-0/s/554588943032/scratchpad/work-questions/questions.html','w',encoding='utf-8').write(page); print(n,len(page))
