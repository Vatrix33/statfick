"""The pages the samples are photographed from (GM7 step D4; README.md beside this): sheets, mock-ups of the menu in the game's own
stylesheets, and films. Words in the mock-ups are only there to be looked at."""
import contextlib, os

import elements, parts
from elements import NAMES, RING, TONES
from draw import at, number

HERE = os.path.dirname(os.path.abspath(__file__))
ENGINE = os.path.normpath(os.path.join(HERE, "..", "..", ".."))
FONTS = os.path.normpath(os.path.join(ENGINE, "..", "old-game", "objects", "fonts"))
STYLES = ["game", "shop", "shop-rooms"]
SPOT_BOX = (-parts.SPOT, -parts.SPOT, parts.SPOT * 2, parts.SPOT * 2)

# How wide the circle is in the menu's mock-ups (the camera measures it there): what the sheets call "as large as in the menu".
LARGE, SMALL = 405, 294      # at 1440 x 900, at 820 x 600
of_circle = lambda units, size: round(units / 400 * size, 1)


def faces():
    face = lambda file, weight, family="Lato", style="normal": f'@font-face {{ font-family: {family}; src: url("file://{FONTS}/{file}"); font-weight: {weight}; font-style: {style}; }}'
    return "\n".join([face("Lato-Regular.ttf", 400), face("Lato-Semibold.ttf", "500 600"), face("Lato-Bold.ttf", "700 900"),
                      face("STIXTwoText-Regular.otf", 400, '"STIX Two Text"'), face("STIXTwoText-Italic.otf", 400, '"STIX Two Text"', "italic")])


def sheet(name):
    with open(name, encoding="utf-8") as file:
        return file.read()


def page(body, css="", game=False, dark=False):
    styles = faces() + ("\n".join(sheet(os.path.join(ENGINE, "Assets", "UI", "styles", f"{name}.css")) for name in STYLES) if game else "") + sheet(os.path.join(HERE, "circle.css"))
    return f'<!DOCTYPE html><html class="{"dark-mode" if dark else ""}"><head><meta charset="utf-8"><style>{styles}\n{css}</style></head><body>{body}</body></html>'


# ---------- The circle as the menu would build it ----------

def spot(element, number_, count, name, ranks, most, state, chosen, manner="ink"):
    x, y = at(parts.places(count)[number_], RING)
    label = f"{parts.ATTRIBUTES[name]}, {ranks} of {most} ranks"
    return (f'<button type="button" class="augment-spot" aria-label="{label}" title="{label}" style="left:{number(50 + x / 4)}%;top:{number(50 + y / 4)}%;--number:{number_}">'
            f'{parts.spot(element, name, ranks, most, state, chosen, manner).svg(SPOT_BOX)}</button>')


def lit(element, kind, spots, manner="ink", css="", size=None):
    """`spots`: (attribute, ranks, most, state, chosen)."""
    layers = [(name, f"moves-{moves}", seconds, layer.svg()) for name, moves, seconds, layer in elements.circle(element, manner)]
    angles = parts.places(len(spots))
    layers.append(("ties", "moves-still", 0, parts.ties(element, [(angle, s[1]) for angle, s in zip(angles, spots)], manner).svg()))
    layers.append(("sign", "moves-still", 0, parts.medallion(element, kind, manner).svg()))
    drawn = "".join(f'<div class="circle-part" data-part="{name}">' + svg.replace("<svg ", f'<svg class="circle-layer {moves}" style="--seconds:{seconds}s" ', 1) + "</div>" for name, moves, seconds, svg in layers)
    return (f'<div class="augment-circle {css}" style="--tone:{TONES[element]["main"]}{f";width:{size}px" if size else ""}">{drawn}'
            + "".join(spot(element, i, len(spots), *s, manner) for i, s in enumerate(spots)) + "</div>")


def unlit(css="", size=None):
    whole = "".join(f'<div class="circle-part">{layer.svg(css="circle-layer")}</div>' for layer in (parts.empty_circle(), parts.slot()))
    return f'<div class="augment-circle {css}"{f" style={chr(34)}width:{size}px{chr(34)}" if size else ""}>{whole}</div>'


FOUR = [("power", 3, 5, "open", False), ("penetration", 0, 5, "open", False), ("duration", 2, 3, "open", False), ("mana", 0, 5, "open", False)]

# ---------- The sheets ----------

SHEET = """
body { margin: 0; padding: 26px 30px; color: #ece0c4; background: #0d0b14; font: 400 15px/1.4 Lato; }
h1 { margin: 0 0 4px; color: #f0e3c4; font: 400 27px/1.2 "STIX Two Text"; }
h2 { margin: 22px 0 10px; color: #dcb46c; font: 700 14px/1.3 Lato; letter-spacing: .06em; text-transform: uppercase; }
p { margin: 0 0 18px; color: #b8ae9a; }
figure { margin: 0; text-align: center; }
figcaption { margin-top: 6px; color: #d8ccb2; font: 400 14px/1.35 Lato; }
figcaption b { display: block; color: #fff6de; font: 700 17px/1.4 Lato; }
.row { display: flex; flex-wrap: wrap; align-items: flex-end; gap: 18px; }
.grid { display: grid; gap: 18px 26px; }
"""


def twelve():
    body = ('<h1>The twelve elements\' circles</h1><p>A damage spell with four spots: Power with 3 of 5 ranks, Effect duration with 2 of 3, two spots without a rank. As large as in the menu at 1440 × 900.</p>'
            f'<div class="grid" style="grid-template-columns:repeat(4, {LARGE}px)">'
            + "".join(f'<figure>{lit(name, "damage", FOUR, css="is-still", size=LARGE)}<figcaption><b>{NAMES[name]}</b></figcaption></figure>' for name in TONES) + "</div>")
    return page(body, SHEET), 1758, 1500


def two_tones():
    """Basic and Death, whose colour differs between the sources; and all twelve seals, to see what is alike in the lists."""
    ways = (("A", contextlib.nullcontext, {"basic": "steel blue, as its status Exposed and its colour in the texts", "death": "mauve and bone, as its status Withered and its colour in the texts"}),
            ("B", elements.stage_tones, {"basic": "violet, as its spells in the old game's battles", "death": "bone and green, as its spells in the old game's battles"}))
    circles, seals = {"basic": "", "death": ""}, ""
    for letter, tones, words in ways:
        with tones():
            for name, said in words.items():
                circles[name] += f'<figure>{lit(name, "damage", FOUR, css="is-still", size=LARGE)}<figcaption><b>{letter} · {NAMES[name]}</b>{said}</figcaption></figure>'
            seals += f'<div class="row" style="gap:22px;margin-bottom:12px"><b style="width:20px;font-size:20px">{letter}</b>' + "".join(f'<figure>{parts.seal(name).svg((-19, -19, 38, 38)).replace("<svg ", "<svg width=76 height=76 ", 1)}<figcaption>{NAMES[name]}</figcaption></figure>' for name in TONES) + "</div>"
    body = (f'<h1>Basic and Death: which colours?</h1><p>For these two the approved battle statuses and the old game\'s spells don\'t agree; for the other ten they nearly do.</p>'
            f'<div class="grid" style="grid-template-columns:repeat(4, {LARGE}px)">{circles["basic"]}{circles["death"]}</div><h2>All twelve side by side, twice as large as in the lists</h2>{seals}')
    return page(body, SHEET), 1758, 880


def signs():
    three = ("fire", "ice", "nature")
    words = {"damage": "Damage", "support": "Support", "summon": "Summon"}
    medal = lambda element, kind, size: f'<svg viewBox="-60 -60 120 120" width="{size}" height="{size}">' + parts.medallion(element, kind).svg(box=(-60, -60, 120, 120)).replace("<svg ", '<svg x="-60" y="-60" width="120" height="120" ', 1) + "</svg>"
    body = "<h1>The three signs</h1><p>In the middle of every circle, in the element's own tones: a sword on a burst, a shield with a heart, a paw that comes through a gate.</p>"
    for element in three:
        body += f'<h2>{NAMES[element]}</h2><div class="row" style="align-items:center;gap:26px">'
        body += "".join(f'<figure>{medal(element, kind, 230)}<figcaption><b>{words[kind]}</b></figcaption></figure>' for kind in parts.KINDS)
        body += '<figure style="margin-left:20px">' + "".join(medal(element, kind, of_circle(120, LARGE)) for kind in parts.KINDS) + "<figcaption>as large as in the menu at 1440 × 900</figcaption></figure>"
        body += "<figure>" + "".join(medal(element, kind, of_circle(120, SMALL)) for kind in parts.KINDS) + "<figcaption>at 820 × 600</figcaption></figure></div>"
    return page(body, SHEET), 1560, 1130


STATES = [
    ("Empty", "no rank yet", ("power", 0, 5, "rest", False)), ("Open", "its next rank can be bought", ("power", 0, 5, "open", False)),
    ("1 rank", "", ("power", 1, 5, "open", False)), ("2 ranks", "", ("power", 2, 5, "open", False)), ("3 ranks", "", ("power", 3, 5, "open", False)), ("4 ranks", "", ("power", 4, 5, "open", False)),
    ("5 ranks", "all there are", ("power", 5, 5, "open", False)), ("Chosen", "its details are shown", ("power", 3, 5, "open", True)), ("Not to be had", "too dear, or the spell holds ten", ("power", 0, 5, "shut", False)), ("Not to be had", "with 3 ranks", ("power", 3, 5, "shut", False))]


def states():
    svg = lambda element, s, size: f'<div style="width:{size}px;margin:0 auto">' + parts.spot(element, *s).svg(SPOT_BOX, css="shown") + "</div>"
    large, small = of_circle(80, LARGE), of_circle(80, SMALL)
    body = "<h1>The spots</h1><p>A gem for each rank, a rim that grows with them, and round beads on the line to the middle. All ranks close the rim in points.</p>"
    body += '<div class="grid" style="grid-template-columns:repeat(10, 158px);gap:14px 6px">' + "".join(f"<figure>{svg('fire', s, 150)}<figcaption><b>{title}</b>{words or '&nbsp;'}</figcaption></figure>" for title, words, s in STATES)
    for element, size in (("ice", large), ("dark", large), ("holy", large), ("lightning", large), ("blood", small), ("dark", small)):
        body += "".join(f"<figure>{svg(element, s, size)}</figure>" for *_, s in STATES)
    body += "</div><p style='margin-top:10px'>The four rows in Ice, Dark, Holy and Lightning: as large as in the menu at 1440 × 900. The two in Blood and Dark: at 820 × 600.</p>"

    def top(element, ranks, chosen, size):
        """The upper part of a circle, with the first spot and its line to the middle."""
        spots = [("power", ranks, 5, "open", chosen)] + [(name, 0, 5, "open", False) for name in ("penetration", "duration", "mana")]
        return f'<div style="position:relative;overflow:hidden;width:{size * .335:.0f}px;height:{size * .42:.0f}px"><div style="position:absolute;top:0;left:{size * (.335 - 1) / 2:.0f}px">{lit(element, "damage", spots, css="is-still", size=size)}</div></div>'
    body += "<h2>1 to 5 ranks on a circle, not chosen and chosen</h2>"
    for element, size, words in (("ice", LARGE, "at 1440 × 900"), ("dark", SMALL, "at 820 × 600")):
        body += f'<div class="row" style="gap:{12 if size == LARGE else 48}px;margin-bottom:12px">' + "".join(top(element, ranks, chosen, size) for chosen in (False, True) for ranks in range(1, 6)) + f"<span>{words}</span></div>"
    body += "<h2>What a spot raises</h2>"
    body += '<div class="grid" style="grid-template-columns:repeat(9, 174px);gap:0 4px">' + "".join(f"<figure>{svg('water', (name, 1, 3 if name == 'duration' else 5, 'rest', False), 120)}<figcaption>{title}</figcaption></figure>" for name, title in parts.ATTRIBUTES.items()) + "</div>"
    return page(body, SHEET + ".shown { display: block; width: 100%; }"), 1700, 1460


# Approved spells with one to six spots, each spell's in the order of its draft (samples.py --check compares them).
COUNTS = [
    ("Lesser Restoration", "holy", "support", [("mana", 1, 5, "open", False)]),
    ("Backwind", "wind", "support", [("strength", 1, 5, "open", False), ("mana", 0, 5, "open", False)]),
    ("Lightning Spear", "lightning", "damage", [("power", 5, 5, "open", False), ("penetration", 2, 5, "open", False), ("mana", 0, 5, "open", False)]),
    ("Summon - Water Spirit", "water", "summon", [("mana", 0, 5, "open", False), ("vitality", 1, 5, "open", False), ("might", 3, 5, "open", False), ("speed", 0, 5, "open", False)]),
    ("Death Bolt", "death", "damage", [("power", 2, 5, "open", False), ("penetration", 1, 5, "open", False), ("duration", 0, 3, "open", False), ("chance", 4, 5, "open", False), ("mana", 0, 5, "open", False)]),
    ("Nightpiercer", "dark", "damage", [("power", 5, 5, "shut", False), ("penetration", 0, 5, "shut", False), ("strength", 2, 5, "shut", False), ("duration", 3, 3, "shut", False), ("chance", 0, 5, "shut", False), ("mana", 0, 5, "shut", False)])]


def counts():
    body = "<h1>The empty circle, and one to six spots</h1><p>Left: before a spell lies in it, with its one open slot; the twelve elements' signs stand on the ring. Right: as large as in the menu at 820 × 600; the last spell holds its ten ranks.</p>"
    body += '<div class="row" style="align-items:center;gap:40px;flex-wrap:nowrap"><figure>' + unlit("is-still", LARGE) + "<figcaption><b>Empty</b></figcaption></figure>"
    body += '<div class="grid" style="grid-template-columns:repeat(3, ' + f'{SMALL}px)">' + "".join(f'<figure>{lit(element, kind, spots, css="is-still", size=SMALL)}<figcaption>{len(spots)} · {name}<br>{NAMES[element]}, {kind}</figcaption></figure>' for name, element, kind, spots in COUNTS) + "</div></div>"
    return page(body, SHEET), 1450, 850


def manners():
    body = "<h1>Two ways to draw them</h1><p>A: drawn with ink and flat tones, as everything a battle shows. B: nothing but lines of light.</p>" + f'<div class="grid" style="grid-template-columns:repeat(4, {LARGE}px)">'
    for element in ("basic", "fire"):
        for letter, manner in (("A", "ink"), ("B", "light")):
            body += f'<figure>{lit(element, "damage", FOUR, manner, "is-still", LARGE)}<figcaption><b>{letter} · {NAMES[element]}</b></figcaption></figure>'
    return page(body + "</div>", SHEET), 1758, 590


# ---------- The menu ----------

# Name, element, tier and kind as the approved drafts have them (samples.py --check compares them); the ranks are made up.
KNOWN = [("Fire Bolt", "fire", 1, "Damage", 4), ("Frost Shard", "ice", 1, "Damage", 0), ("Minor Ward", "holy", 2, "Support", 2), ("Arcane Missiles", "basic", 4, "Damage", 10), ("Undertow Spear", "water", 5, "Damage", 1), ("Summon - Stone Giant", "earth", 7, "Summon", 0)]
THEIRS = [("Tailwind", "wind", 1, "Support", 0, "Bjorn"), ("Spore Cloud", "nature", 3, "Damage", 3, "Bjorn"), ("Dark Slumber", "dark", 5, "Damage", 0, "Ysolde")]
MENU = [("power", 3, 5, "open", True), ("penetration", 1, 5, "open", False), ("strength", 0, 5, "open", False), ("duration", 0, 3, "open", False), ("chance", 0, 5, "open", False), ("mana", 0, 5, "open", False)]


def row(name, element, tier, kind, ranks, whose=None, placed=False):
    return (f'<article class="shop-row{" is-placed" if placed else ""}" tabindex="0" style="--rarity:{TONES[element]["main"]};--rarity-ink:var(--ink);--tone:{TONES[element]["main"]}"><span class="augment-seal" title="{NAMES[element]}">{parts.seal(element).svg((-19, -19, 38, 38))}</span>'
            f'<span class="shop-row-main"><strong>{name}</strong>{f'<b class="augment-ranks-short">{ranks}/10</b>' if ranks else ""}<small>{whose + " · " if whose else ""}<span class="augment-element">{NAMES[element]} · </span>Tier {tier} · {kind}</small></span>'
            f'<b class="shop-row-price">{f"{ranks} of 10<small>ranks</small>" if ranks else ""}</b><span class="shop-row-actions"><button type="button">{"Take out" if placed else "Place"}</button></span></article>')


def menu(width, height, dark, empty=False):
    tabs = ["Staffs & Wands", "Spells", "Augmentation", "Runes", "Rune Fitting", "Sell Runes"]
    t = TONES["fire"]
    side = ('<div class="augment-side"><div><h4>Fire Bolt</h4><p>Fire · Tier 1 · Damage</p><p class="augment-total">4 of 10 ranks</p></div>'
            '<div class="augment-attribute"><strong>Power</strong><p>3 of 5 ranks</p><p class="augment-change">Power 84 <span>→ 89</span></p><p>3 Gold · 25 Silver</p>'
            '<div class="augment-buttons"><button type="button" class="augment-button is-main">Upgrade</button></div></div>'
            '<div class="augment-buttons"><button type="button" class="augment-button">Reset</button></div></div>') if not empty else (
            '<div class="augment-side"><p>Choose a spell from the lists. It is laid into the circle.</p></div>')
    circle = unlit("is-still") if empty else lit("fire", "damage", MENU, css="is-still")
    body = f"""
<div class="modal-layer"><section class="spellbook-dialog shop-dialog shop-hall" role="dialog">
  <div class="shop-scene"></div>
  <header class="dialog-header shop-header"><div><p class="eyebrow">Lakespire · Magic Tower</p><h2>The Magic <em>Tower</em></h2></div>
    <div class="shop-purse"><span>Your purse</span><strong>14 Platinum · 88 Gold</strong></div><button class="modal-close" type="button">×</button></header>
  <div class="shop-toolbar"><div class="shop-mode-tabs">{"".join(f'<button type="button" aria-pressed="{"true" if tab == "Augmentation" else "false"}">{tab.replace("&", "&amp;")}</button>' for tab in tabs)}</div>
    <div class="shop-meta"><p>What you know can be made stronger, rank by rank.</p></div></div>
  <div class="shop-workspace" data-mode="augmentation">
    <section class="shop-list-panel augment-lists"><h3 class="shop-list-title">Your spells</h3><div class="shop-stock-list">{"".join(row(*spell, placed=spell[0] == "Fire Bolt" and not empty) for spell in KNOWN)}</div>
      <h3 class="shop-list-title">Your companions' spells</h3><div class="shop-stock-list">{"".join(row(*spell) for spell in THEIRS)}</div></section>
    <section class="augment-panel" style="{"" if empty else f"--tone:{t['main']};--light:{t['light']}"}">{circle}{side}</section>
  </div>
  <p class="shop-status"></p>
</section></div>"""
    return page(body, "", game=True, dark=dark), width, height


# ---------- The films ----------

FILM = "html { overflow: hidden; } body { margin: 0; background: #0d0b14; color: #d8ccb2; font: 700 15px/1 Lato; } figure { margin: 0; text-align: center; } .both > * { position: absolute; inset: 0; } .said { margin: 0; padding: 4px 0 8px; color: #9d947f; font: 400 13px/1.3 Lato; text-align: center; }"
LIGHTS = 1.4         # when the lighting up begins on the film's clock


def lights_up():
    """The empty circle, then Fire."""
    four = [(*s[:4], s[0] == "power") for s in FOUR]
    body = f'<div class="both" style="position:relative;width:480px;height:480px">{unlit("is-leaving", 480)}{lit("fire", "damage", four, css="is-lighting", size=480)}</div>'
    body += '<p class="said">The film ends by fading back to the empty circle; the menu has nothing like it.</p>'
    late = f".is-leaving {{ animation-delay: {LIGHTS - .1:.2f}s; }}" + "".join(f'.is-lighting > [data-part="{part}"] {{ animation-delay: {LIGHTS + late:.2f}s; }}' for part, late in (("light", 0), ("ring", .05), ("heart", .12), ("crown-back", .22), ("crown", .22), ("sparks", .22), ("ties", .45), ("sign", .1))) + f".is-lighting > .augment-spot {{ animation-delay: calc({LIGHTS + .42:.2f}s + var(--number) * .07s); }}"
    return page(body, FILM + late), 480, 510


def moving(names):
    body = '<div style="display:grid;grid-template-columns:repeat(3, 300px);gap:4px 6px;padding:4px">' + "".join(f'<figure>{lit(name, "damage", FOUR, size=300)}<figcaption>{NAMES[name]}</figcaption></figure>' for name in names) + "</div>"
    body += '<p class="said">In its last second the film fades into its own beginning; in the menu everything goes on.</p>'
    return page(body, FILM), 920, 672


ALL = list(TONES)
STILLS = {"circles-twelve": twelve, "circles-signs": signs, "circles-spots": states, "circles-empty-and-counts": counts, "circles-two-manners": manners, "circles-two-tones": two_tones,
          "menu-1440x900-light": lambda: menu(1440, 900, False), "menu-1440x900-dark": lambda: menu(1440, 900, True), "menu-820x600-light": lambda: menu(820, 600, False), "menu-820x600-dark": lambda: menu(820, 600, True),
          "menu-empty-1440x900-light": lambda: menu(1440, 900, False, empty=True)}
MEASURED = {name: LARGE if "1440" in name else SMALL for name in STILLS if name.startswith("menu-")}
# (page, seconds, seconds of fading into the beginning at the end). The moving ones are as long as the light's breath, the parts' turns are not:
# they take one to five minutes.
FILMS = {"film-fire-lights-up": (lights_up, 6, .6), "film-moving-1": (lambda: moving(ALL[:6]), 6, 1), "film-moving-2": (lambda: moving(ALL[6:]), 6, 1)}
