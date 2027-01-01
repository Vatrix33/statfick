# docs.py: puts A11 into Magic.md and Combat-Log.md. Reads doc-a11.final.md (no @@ left) and log-a11.md. Once.
from ed import W,edit
J='/tmp/claude-0/s/554588943032/scratchpad/work-gm7-join/'
text=open(J+'doc-a11.final.md',encoding='utf-8').read().strip('\n')+'\n\n'
assert '@@' not in text
M=W+'Docs/Game/Magic.md'
edit(M,
('### Step A14: summons (2027-01-01)\n',text+'### Step A14: summons (2027-01-01)\n'),
('| A11 | effects 3: guards and wards | M | A8; GM7-24 for two spells | here |','| A11 | effects 3: guards and wards | M | A8; GM7-24 for two spells | done 2027-01-01 |'),
('| A11 | 57 to 72 | |','| A11 | 57 to 72, of them 57 to 63 are used; `battle.timed-effect` 11 | |'),
('- A11: Prism Aegis\'s "when the barrier ends" is a trigger at `ends`; the barrier\'s own condition is what waits.\n',''),
('- A13: Turn to Stone\'s "as it ends" is one more moment (`ends`).\n','- A13: Turn to Stone\'s "as it ends" is one more moment (`ends`), which a barrier has since A11.\n'),
('**What the six elements still wait for:** 224 of their 279 spells are whole. Of the 45 spells with a part of A10\'s 26 are.\n','**What the six elements still wait for** (with A11 and A14, 2027-01-01): 252 of their 279 spells are whole.\n'),
('| A11 (13) | Basic: Arcane Reversal, Prism Aegis; Fire: Cauterize, Phoenix Mantle, Sunfire Brand; Water: Bubble Shield, Eternal Spring, Tide Ward; Wind: Calm Within, Eye of the Gale; Lightning: Grounding, Lightning Rod, Superconductor |\n',''),
('| A12 and A14 (3) | Basic: Summon Mana Golem; Fire: Summon Greater Fire Spirit; Water: Summon Greater Water Spirit |\n',''),
('| A14 (12) | Basic: War Horn; Fire: Summon Fire Elemental, Summon Fire Spirit; Water: Summon Water Elemental, Summon Water Spirit; Earth: Summon Earth Elemental, Summon Greater Earth Spirit, Summon Stone Giant; Wind: Summon Storm Roc, Summon Wind Elemental; Lightning: Summon Lightning Elemental, Summon Storm Elemental |\n',''),
('  Being built: A11, A6 (Ice, Holy, Dark), the samples of Earth and Wind.','''  **A11 done:** guards against a spell, a great hit, a debuff and a defeat, images, the rod, damage that goes to others, what goes with a barrier and what happens as it ends; all 15 spells of the six elements that waited for it can be cast whole, 252 of the 279 by now. Read by somebody else (10 points, all held and mended), then joined with A10, A14, A24 and the answers.
  Being built: A6 (Ice, Holy, Dark), the samples of Earth and Wind.'''))
s=open(M,encoding='utf-8').read()
a=s.index('- *The merge with A11*'); b=s.index('\n',a)
s=s[:a]+'- *A11* is in: a cast of a creature that waits on a moment goes through `Happens`, not `Comes`: like every answer it meets no guard. `status-immune` and `speed-loss-immune` a creature holds for itself alone.'+s[b:]
open(M,'w',encoding='utf-8').write(s)
L=W+'Docs/Game/Combat-Log.md'
log=open(J+'log-a11.md',encoding='utf-8').read().strip('\n')+'\n\n'
m='**Spells: turns and Action Points, who may do what** (GM7 step A24'
edit(L,(m,log+m))
