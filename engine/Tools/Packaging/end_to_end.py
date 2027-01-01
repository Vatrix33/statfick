#!/usr/bin/env python3
"""The packages end to end (M12 step 8, made the game's by GM1 step 11; Docs/Packaging.md, "How it works", step 8, and
Docs/Game/Foundation.md, "How it works", step 11). Run through Tools/Scripts/end-to-end.sh, which says how; Linux only
(the Windows packages: Engine-Plan.md, "Windows check").

The two Linux archives unpacked into a scratch folder and their programs started as a player starts them, each in a
headless display (cage on wlroots' headless backend with a 2400 x 2400 output, else Xvfb; the user's displays unset),
on a scratch per-user folder (XDG_DATA_HOME, and the editor's --player-folder the same per-user folder), OpenAL Soft
on its null device; then every expectation below held, each a line "ok" or "FAIL" with its name, and the check fails
if any fails. Nothing of the player's real folders is read or written; they are compared before and after.

The game (stat-fick), in the order a player and a modder meet it: a first start (the splash, then the start screen with
Continue greyed, no mods, no theme started); the settings screen with the first start's values and no mods (--open
settings); About (--about); a crash on the main thread and on a thread of its own (--crash, --crash-thread: the crash
file, the crash window's picture, exit 1, nothing of .NET's own); a second start while the first runs (it ends with 0,
the first brings its window forward). Then the editor's mod mounted from the per-user mods folder ([Mods] ... loaded, the
file system's [Data] mod line) and shown in the mod list. Then what a player's own runs leave, made in-process by the
game's test PlayerFolderTests through the game's real parts (a character in its slot, a setting changed, the
character's file, a mod of a kind the game doesn't know): with that mod and one whose index has a byte flipped, both
left out (named in the log, in the start screen's line and in the mod list) and the good mod still loaded, Continue
enabled; Continue run (--run continue: the slot opened, given a world (GM4 step B3) and written back on quit; its hero,
with no race and no look, asks for the new hero's flow and gets no sheet, Q26); the character file loaded into a new slot (--run load-character=<file>,
the same); the good mod switched off in settings.json (not checked, not mounted, shown as off).
The editor (statventure-editor): its first start asking "Where is Stat Fick?", --game naming the unpacked game (its data
library loaded, the versions the same), the remembered folder (editor/game.json), a game of another version refused on
the command line (exit 2, both versions named) and as the remembered folder (the screen saying why). Every run's log:
one per run, its first line the program, the archives' version and the commit, the splash shown before anything else;
each program's eleventh run leaves ten logs, the oldest gone; no game run starts a theme ([Audio] theme). The editor's
mod: made in-process by the editor's test GameFolderModTests (step 14's flow and the game's own kind, through the UI)
with --game on the unpacked game, built from this tree with the packages' version so the versions match, which also
draws the editor's About dialog (the editor has no option of its own for it). The game never runs open-game-folder
here (it would open a file manager on the user's screen), and its character file lies in the run's scratch folder.
GM2's new hero's flow (GM2 step 13, `hero_runs`): on a per-user folder of its own, the packaged game driven by --do
(GM2-P48) through a new hero of every playable race with looks the shipped data has, every stage read from its log and
held to the plan the game's HeroFlowPlanTests makes of the unpacked packs (`hero_runs` says what it holds).
GM3's forge and equip (GM3 step 17, `gear_runs`): on a per-user folder of its own, a human hero made, then in Dev Mode a
longsword forged in the item catalogue and put in the hero's hand, the sheet's slot judged by the approved look's rarity
colours, the sword still worn when the hero is opened again, and an armour piece forged and put on (`gear_runs` says
what it holds).
GM6's day in a town (GM6 step D1, `town_runs`): on a per-user folder of its own, a human hero with money and arms buys at
every shop, sells a favorite after being asked, has the worn sword reforged, learns a recipe, brews a potion and drinks it,
begins a battle over an open shop, and is opened again with the same purse and pack (`town_runs` says what it holds).
GM5's battles (GM5 step C5, `battle_runs`): on a per-user folder of its own, a human hero made strong and quick in Dev Mode wins a
battle with one blow and runs from another, each to its last window; what was won is there when the hero is opened again.
Then a battle at its own pace (GM5 step E3, `battle_shown`): made weak, the hero lays a trap, throws a flask, shoots, is
raised once and falls; what is seen and heard of it is in the log.
"""
import datetime
import json
import os
import re
import shutil
import signal
import subprocess
import sys
import tarfile
import time

from PIL import Image

ENGINE = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
sys.path.insert(0, os.path.join(ENGINE, "Tools", "Packaging"))
import check_packages  # noqa: E402  (its archive names and the real folders' state)

MODE = "2400x2400"          # the headless output (the editor's screens are captured at this size too)
RUN_SECONDS = 240           # one program's run, at most (lavapipe draws 2400 x 2400 frames on the CPU)
KEPT = 10                   # logs kept per program (M12-8, Q21)
RUNS = KEPT + 1             # each program started at least this often: the oldest log removed at that start
TEST = "Statventure.Tests.Editor.EndToEnd.GameFolderModTests.AModMadeAgainstTheGameFolderNamedWithGameLoadsInThatGame"
GAME_TEST = "Statventure.Game.Tests.PlayerFolderTests.ACharacterASettingACharacterFileAndAModTheGameLeavesOutForThePackagedGame"
FIRST_FRAMES = 120          # the first of two starts on one folder draws this many frames (the second asks it meanwhile)
GROUND = (0x1a, 0x1c, 0x1a)         # the dark ground of the splash, the crash window and the editor (P4)
PANES = (0x29, 0x2c, 0x28)          # the editor's panes
STONE = (0x11, 0x0c, 0x09)          # the game's page: the game's document in its first start's dark theme (GM1 step 8: html.dark-mode's --paper)
ABOUT_GROUND = (0x25, 0x1c, 0x16)   # the game's windows' dialog in the first start's dark theme (GM1 step 9; About's, the settings screen's)
DARKENED = 14                       # a window's backdrop darkens the page under it: every channel at most this
BRUTAL_YELLOW = (0xf1, 0xc4, 0x0f)  # the BRUTAL logo's yellow
EMBER = (0xd7, 0x7a, 0x50)          # the editor's accent: a focused field's border, the main button
# A mod row's stripe in the dark theme (settings.css: --sage loaded, --soft off, --blood left out; the Gothic theme's),
# measured in the packaged game's pictures on 2026-11-15: a bar of one colour, 3 px wide, the row's height.
LOADED_STRIPE = (0x9c, 0xbc, 0xa1)
OFF_STRIPE = (0xa8, 0x97, 0x7a)
LEFT_OUT_STRIPE = (0xb0, 0x3a, 0x2e)
STRIPE_RUN = 60                     # a stripe's least height (px): a row is taller; nothing else on the screen is a bar of those colours
FIRST_VALUES = "master 100%, music 100%, effects 60%, battle pace Fast-paced, combat animations on, shop animations on, theme Dark, zoom 100%, full screen off, Dev Mode off"  # Q22, GM1-4, GM1-12, GM6-165
FORWARDED = "Stat Fick is already running for this player: its window was asked to come forward."
# What the game's test makes (PlayerFolderTests): the character, its slot, the setting, the files.
CHARACTER, SLOT, CHARACTER_FILE, ODD_MOD = "Ser Alrik", "ser-alrik", "stat-fick-character.json", "odd-charms.pak"
CHANGED_VALUES = FIRST_VALUES.replace("effects 60%", "effects 40%")
GOOD_MOD, BROKEN_MOD = "ember-rite.pak", "broken-index.pak"
# GM2 step 7 (Q26): the sheet opens only for a hero with a race and a look; PlayerFolderTests' character has neither (a new
# hero), so opening it asks for the new hero's flow and the sheet stays hidden: GM2 step 8's race carousel shows, on the
# first playable race in the races' order, which with the editor's mod loaded is the mod's Ember Folk (a race made in the
# editor, its order 0; no looks), among ten (the nine and the mod's). GM2 step 13's own flow makes heroes to the end.
NEW_HERO_FLOW = "the hero has no race: the new hero's flow asked for"
CAROUSEL_FOR_ALRIK = "the race carousel opened on ember-folk (10 races)"
LOADED = "[Mods] ember-rite.pak: loaded (Ember Rite 1.0 by Vatrix)"
BROKEN_PROBLEM = "the index doesn't match its hash (damaged)"
ODD_PROBLEM = "charms/lucky: a record of type e2e.charm, which isn't a record type known here"
LEFT_OUT_LINE = "2 mods were left out: broken-index and Odd Charms. Settings › Mods tells why."


class Flow:
    def __init__(self, work, version):
        self.work = work
        self.version = version
        self.results = []
        self.facts = []
        self.runs = 0

    def check(self, name, ok, detail=""):
        self.results.append((name, bool(ok)))
        print(("ok    " if ok else "FAIL  ") + name + (f" ({detail})" if detail else ""), flush=True)
        return bool(ok)

    def fact(self, text):
        self.facts.append(text)
        print("      " + text, flush=True)


# --- Running a program headless --------------------------------------------------------------------------------------

def launch(command, env, folder):
    """Starts a command in a headless display of its own (cage with a MODE output, else Xvfb at MODE), its output and exit
    code kept in `folder`; the handle for `finish`, or a reason it couldn't start."""
    env = {k: v for k, v in env.items() if k not in ("DISPLAY", "WAYLAND_DISPLAY")}
    output, code = os.path.join(folder, "output.txt"), os.path.join(folder, "exit-code.txt")
    env.update(E2E_OUTPUT=output, E2E_CODE=code, E2E_MODE=MODE)
    if shutil.which("cage"):
        env.update(WLR_BACKENDS="headless", WLR_LIBINPUT_NO_DEVICES="1", XDG_SESSION_TYPE="wayland")
        # The output made MODE first (cage makes its window the output's size), the command's end ending cage.
        inner = ('wlr-randr --output HEADLESS-1 --custom-mode "$E2E_MODE" >/dev/null 2>&1; sleep 0.3; '
                 '"$@" > "$E2E_OUTPUT" 2>&1; echo $? > "$E2E_CODE"; kill -TERM $PPID')
        line = ["cage", "--", "sh", "-c", inner, "sh"]
    elif shutil.which("xvfb-run"):
        line = ["xvfb-run", "-a", "-s", f"-screen 0 {MODE}x24", "sh", "-c",
                '"$@" > "$E2E_OUTPUT" 2>&1; echo $? > "$E2E_CODE"', "sh"]
    else:
        return "no headless display: cage or xvfb-run is needed"
    display = open(os.path.join(folder, "display.txt"), "wb")
    process = subprocess.Popen(line + command, env=env, stdout=display, stderr=subprocess.STDOUT, start_new_session=True)
    return process, display, output, code, time.monotonic()


def finish(handle):
    """Waits for a launched command (killed after RUN_SECONDS). (exit code or None, output, seconds)."""
    if isinstance(handle, str):
        return None, handle, 0
    process, display, output, code, start = handle
    try:
        process.wait(timeout=max(1, RUN_SECONDS - (time.monotonic() - start)))
    except subprocess.TimeoutExpired:
        os.killpg(process.pid, signal.SIGKILL)
        process.wait()
        display.close()
        return None, f"it didn't end within {RUN_SECONDS} s", RUN_SECONDS
    display.close()
    seconds = time.monotonic() - start
    text = open(output, encoding="utf-8", errors="replace").read() if os.path.exists(output) else ""
    if not os.path.exists(code):
        return None, "the headless display ended before it: " + text[-500:], seconds
    return int(open(code).read().strip() or "-1"), text, seconds


def headless(command, env, folder):
    """Runs a command in a headless display of its own and waits for it: (exit code or None, output, seconds)."""
    return finish(launch(command, env, folder))


LOG_LINE = re.compile(r"^\s*[0-9.]+ (INFO|WARN|ERROR|DEBUG)\s+\[([^\]]+)\] (.*)$")


def lines_of(log):
    """A log's lines as (level, category, message), in order."""
    found = []
    for line in log.splitlines():
        match = LOG_LINE.match(line)
        if match:
            found.append(match.groups())
    return found


def messages(log, category):
    """The messages of `category` in a log, in order."""
    return [message for _, c, message in lines_of(log) if c == category]


NEW_WORLD = re.compile(r"^(.+): a new world, its weather's seed \d+$")


def sessions(log):
    """The session's messages in a log, in order, and apart from them for whom a new world was made (GM4 step B3)."""
    lines = messages(log, "Session")
    return [m for m in lines if not NEW_WORLD.match(m)], [m.group(1) for m in map(NEW_WORLD.match, lines) if m]


class Programs:
    """The unpacked programs and the scratch per-user folder they share (as on a player's machine)."""

    def __init__(self, flow, run_folder, game, editor):
        self.flow = flow
        self.run_folder = run_folder
        self.game_folder = game
        self.game = os.path.join(game, "stat-fick")
        self.editor = os.path.join(editor, "statventure-editor")
        self.data_home = os.path.join(run_folder, "player")
        self.player = os.path.join(self.data_home, "stat-fick")
        self.logs = os.path.join(self.player, "logs")
        self.mods = os.path.join(self.player, "mods")
        self.saves = os.path.join(self.player, "saves")
        self.captures = os.path.join(run_folder, "captures")
        self.files = os.path.join(run_folder, "files")   # the character file's and the odd mod's (never the real Documents)
        os.makedirs(self.data_home)
        os.makedirs(self.captures)
        self.env = dict(os.environ, XDG_DATA_HOME=self.data_home, ALSOFT_DRIVERS="null")
        self.count = {"stat-fick": 0, "statventure-editor": 0}
        self.first_log = {}
        self.commits = set()
        self.game_logs = {}   # every game run's log text by its name, for the checks over all of them

    def capture(self, name):
        return os.path.join(self.captures, name + ".png")

    def logs_of(self, program):
        if not os.path.isdir(self.logs):
            return set()
        pattern = re.compile(rf"^{re.escape(program)}-\d{{4}}-\d\d-\d\d_\d\d-\d\d-\d\d(-\d+)?\.log$")
        return {name for name in os.listdir(self.logs) if pattern.match(name)}

    def crash_files(self):
        if not os.path.isdir(self.logs):
            return set()
        return {name for name in os.listdir(self.logs) if re.match(r"^crash-\d{4}-\d\d-\d\d_\d\d-\d\d-\d\d(-\d+)?\.txt$", name)}

    def folder(self, name):
        self.flow.runs += 1
        folder = os.path.join(self.run_folder, "runs", f"{self.flow.runs:02d}-{name}")
        os.makedirs(folder)
        return folder

    def executable(self, program):
        return self.game if program == "stat-fick" else self.editor

    def start(self, name, program, arguments, expect_code=0, log=True, handle=None, before=None):
        """Starts the program (stat-fick or statventure-editor) with `arguments` (or waits for one `launch`ed as
        `handle`, its logs and crash files before it `before`); checks its exit code and, for a run that opens its
        window (`log`), its one new log: the first line (the program, the version, the commit), the splash before
        anything else; at the program's 10th and 11th run, the logs kept. Gives (output, the log's text or "", the log's
        name)."""
        flow = self.flow
        other = "statventure-editor" if program == "stat-fick" else "stat-fick"
        if handle is None:
            before = (self.logs_of(program), self.crash_files(), self.logs_of(other))
            code, output, seconds = headless([self.executable(program)] + arguments, self.env, self.folder(name))
        else:
            code, output, seconds = finish(handle)
        logs, crashes, others = before
        flow.check(f"{name}: ended with {expect_code}", code == expect_code,
                   f"{code}: {output[-600:]}" if code != expect_code else f"{seconds:.1f} s")
        after = self.logs_of(program)
        new = sorted(after - logs)
        if not log:
            flow.check(f"{name}: no log (it ends before its window)", not new and self.crash_files() == crashes, ", ".join(new))
            return output, "", None
        self.count[program] += 1
        if not flow.check(f"{name}: one new log, {program}-<date>_<time>.log", len(new) == 1, ", ".join(new) or "none"):
            return output, "", None
        name_of_log = new[0]
        self.first_log.setdefault(program, name_of_log)
        text = open(os.path.join(self.logs, name_of_log), encoding="utf-8", errors="replace").read()
        if program == "stat-fick":
            self.game_logs[name_of_log] = text
        lines = text.splitlines()
        header = re.match(rf"^\s*[0-9.]+ INFO  \[Program\] {re.escape(program)} (\S+), commit ([0-9a-f]{{40}})$", lines[0] if lines else "")
        flow.check(f"{name}: the log's first line names {program} {flow.version} and its commit",
                   header is not None and header.group(1) == flow.version, lines[0].strip() if lines else "empty")
        if header:
            self.commits.add(header.group(2))
        flow.check(f"{name}: the log's next lines the start time and the system",
                   len(lines) > 2 and re.search(r"\[Program\] started \d{4}-\d\d-\d\d \d\d:\d\d:\d\d [+-]\d\d:\d\d$", lines[1])
                   and re.search(r"\[Program\] .+ X64, \.NET \d+\.\d+\.\d+$", lines[2]))
        splash = text.find("[Application] the splash shown (2 s)")
        loaded = min([i for i in (text.find("[Game]"), text.find("[Editor]"), text.find("[Application] captured")) if i >= 0] or [len(text)])
        if "--capture-splash" not in arguments:
            flow.check(f"{name}: the splash shown for its 2 s before the program's own", 0 <= splash < loaded)
        label = "game" if program == "stat-fick" else "editor"
        if self.count[program] == RUNS - 1:
            flow.check(f"{label}: after {RUNS - 1} runs {RUNS - 1} logs, the first one there",
                       len(after) == RUNS - 1 and self.first_log.get(program) in after, len(after))
        elif self.count[program] == RUNS:
            flow.check(f"{label}: after {RUNS} runs {KEPT} logs kept, the oldest gone, the newest there",
                       len(after) == KEPT and self.first_log.get(program) not in after and name_of_log in after,
                       f"{len(after)} kept; the first {self.first_log.get(program)}")
            flow.check(f"{label}: at its {RUNS}th run the crash files and the other program's logs untouched",
                       self.crash_files() == crashes and self.logs_of(other) == others)
        return output, text, name_of_log


# --- Pictures ---------------------------------------------------------------------------------------------------------

def colours(path):
    """A picture's colours by count (most first) and its size; ([], None) when there is none."""
    if not os.path.isfile(path):
        return [], None
    image = Image.open(path).convert("RGB")
    found = image.getcolors(image.width * image.height) or []
    return sorted(((count, colour) for count, colour in found), reverse=True), image.size


def share(found, test):
    total = sum(count for count, _ in found) or 1
    return sum(count for count, colour in found if test(colour)) / total


def near(colour, target, by=6):
    return all(abs(a - b) <= by for a, b in zip(colour, target))


def judged(flow, name, path, what, test, detail=lambda: ""):
    """An expectation on a picture judged by a function of its path (its regions' lettering, its stripes)."""
    if not os.path.isfile(path):
        return flow.check(f"{name}: {what}", False, f"no picture at {path}")
    return flow.check(f"{name}: {what}", test(path), detail())


def picture(flow, name, path, what, test):
    found, size = colours(path)
    if not found:
        return flow.check(f"{name}: {what}", False, f"no picture at {path}")
    return flow.check(f"{name}: {what}", test(found), f"{size[0]} x {size[1]}, most {found[0][1]} {found[0][0]}")


def light_text(found):
    """The share of light lettering (the buttons' and the credits' in the dark theme)."""
    return share(found, lambda c: min(c) > 180)


def window_over_start(found):
    """A window of the game's over the start screen (the settings screen, About): the page darkened by its backdrop over
    nearly half the picture (About in the game's own 1440 x 950, as under Xvfb: 49.97 %), the dialog's ground over a twelfth
    (the start screen alone: 11 % that dark)."""
    return share(found, lambda c: max(c) <= DARKENED) > 0.45 and share(found, lambda c: near(c, ABOUT_GROUND)) > 0.08


def stripes(path, colour):
    """How many mod rows a picture shows striped in `colour`: the bars of that colour exactly, at least STRIPE_RUN px tall,
    in the column holding the most of it."""
    if not os.path.isfile(path):
        return 0
    image = Image.open(path).convert("RGB")
    bands = image.split()
    mask = bands[0].point(lambda v: 255 if v == colour[0] else 0)
    for band, value in zip(bands[1:], colour[1:]):
        mask = Image.composite(band.point(lambda v, value=value: 255 if v == value else 0), Image.new("L", image.size, 0), mask)
    columns = list(mask.resize((image.width, 1), Image.Resampling.BOX).getdata())
    x = max(range(image.width), key=lambda i: columns[i])
    if columns[x] == 0:
        return 0
    column = list(mask.crop((x, 0, x + 1, image.height)).getdata())
    rows, run = 0, 0
    for value in column + [0]:
        if value:
            run += 1
            continue
        rows += run >= STRIPE_RUN
        run = 0
    return rows


def text_bands(image, box, bright=90):
    """The lines of lettering in `box` of a picture (left, top, right, bottom): each (top, bottom, leftmost, rightmost,
    peak brightness, warm), a band of rows holding pixels whose every channel is over `bright`, top to bottom. `warm`:
    the share of its lettering whose red is over its blue by 40 (gold or ember ink, not the light grey or cream)."""
    left, top, right, bottom = box
    region = image.crop(box)
    pixels = region.load()
    rows = []
    for y in range(region.height):
        lit = [(x, pixels[x, y]) for x in range(region.width) if min(pixels[x, y]) > bright]
        rows.append(lit)
    bands, start = [], None
    for y, lit in enumerate(rows + [[]]):
        if lit and start is None:
            start = y
        elif not lit and start is not None:
            letters = [p for row in rows[start:y] for p in row]
            xs = [x for x, _ in letters]
            peak = max(min(c) for _, c in letters)
            warm = sum(1 for _, c in letters if c[0] - c[2] > 40) / len(letters)
            bands.append((top + start, top + y, left + min(xs), left + max(xs), peak, warm))
            start = None
    return bands


def start_dialog(path):
    """The start screen's dialog in a picture of the game's window: its buttons' labels (the first six bands of lettering
    a line high and centred in the middle of the picture, in their order: Continue, New character, Load, Settings, Quit,
    About; the header's lines start further left, a button's edges are under a line high) and the lines under them (the
    left-out line); None without the six labels."""
    if not os.path.isfile(path):
        return None
    image = Image.open(path).convert("RGB")
    middle = image.width // 2
    bands = text_bands(image, (middle - 260, image.height // 2 - 420, middle + 260, image.height // 2 + 420))
    labels = [b for b in bands if b[2] >= middle - 120 and b[3] <= middle + 120 and 5 <= b[1] - b[0] <= 20]
    if len(labels) < 6:
        return None
    labels = labels[:6]
    under = [b for b in bands if b[0] > labels[-1][1] and b[1] - b[0] >= 5]
    return {"labels": labels, "under": under}


def start_screen(path):
    """The start screen in the first start's dark theme: the stone page most, the dialog's six buttons in the middle, no
    top bar's lettering along the top."""
    found, _ = colours(path)
    if not found or not near(found[0][1], STONE):
        return False
    image = Image.open(path).convert("RGB")
    return start_dialog(path) is not None and not text_bands(image, (0, 0, image.width, 120), bright=180)


def character_page(path):
    """The character's page: the stone page most, the top bar's lettering along the top ("Stat Fick", the clock, Menu), no
    dialog in the middle. (Since GM2 step 7 only a hero with a race and a look gets it: GM2 step 13's flow.)"""
    found, _ = colours(path)
    if not found or not near(found[0][1], STONE):
        return False
    image = Image.open(path).convert("RGB")
    return bool(text_bands(image, (0, 0, image.width, 120), bright=180)) and start_dialog(path) is None


def neither_start_nor_sheet(path):
    """Neither the start screen nor the character's page (Q26: a hero without a race and a look doesn't get the sheet;
    the new hero's flow shows instead, GM2 step 8's race carousel, which the log names): the stone page most, no start
    dialog, no top bar's lettering along the top."""
    found, _ = colours(path)
    if not found or not near(found[0][1], STONE):
        return False
    image = Image.open(path).convert("RGB")
    return not text_bands(image, (0, 0, image.width, 120), bright=180) and start_dialog(path) is None


def lettering(image, band):
    """A band's lettering colour: the most common of its brightest pixels (within 12 levels of its peak: the ink's core,
    the LCD text's coloured fringes aside)."""
    top, bottom, left, right, peak = band[:5]
    found = [c for c in image.crop((left, top, right + 1, bottom)).getdata() if min(c) >= peak - 12]
    return max(set(found), key=found.count) if found else None


def look(path):
    """The start screen's look in a picture, as the user approved it in its captures: the dialog's ground (the most common
    colour around its buttons), each button label's lettering (Continue first) and the lettering of each line under them
    (the left-out line); None without the start screen's dialog."""
    dialog = start_dialog(path)
    if dialog is None:
        return None
    image = Image.open(path).convert("RGB")
    middle, labels = image.width // 2, dialog["labels"]
    box = image.crop((middle - 230, labels[0][0] - 30, middle + 230, labels[-1][1] + 30))
    ground = max(box.getcolors(box.width * box.height))[1]
    return {"ground": ground, "labels": [lettering(image, b) for b in labels], "under": [lettering(image, b) for b in dialog["under"]]}


GOLDEN = os.path.join(ENGINE, "Tests", "Statventure.Tests", "Golden")
_approved = {}


def approved():
    """The approved look's colours, read from Chromium's captures of the start screen the user approved (GM1 step 9; the
    game's screen fixtures, the dark theme at 1): the dialog's ground and its labels' lettering (start-first-dark),
    Continue's lettering greyed (start-first-dark) and enabled (start-continue-dark), the left-out line's ink
    (start-left-out-one-dark)."""
    if not _approved:
        first, enabled, left_out = (look(os.path.join(GOLDEN, f"game-screen-start-{name}-dark@1.png")) for name in ("first", "continue", "left-out-one"))
        _approved.update(ground=first["ground"], label=first["labels"][1], greyed=first["labels"][0], enabled=enabled["labels"][0],
                         left_out=left_out["under"][0])
    return _approved


def grounds(path):
    """A window's picture's two grounds: the dialog's (the most common colour in a 400 × 600 px box at the middle, the
    darkest left out: a slider's track, a field) and the page's behind the window's backdrop (the most common colour of an
    80 px strip down the left edge)."""
    image = Image.open(path).convert("RGB")
    middle = image.crop((image.width // 2 - 200, image.height // 2 - 300, image.width // 2 + 200, image.height // 2 + 300))
    edge = image.crop((0, 0, 80, image.height))
    dialog = [(count, colour) for count, colour in middle.getcolors(middle.width * middle.height) if max(colour) > DARKENED]
    return max(dialog)[1], max(edge.getcolors(edge.width * edge.height))[1]


def order(colour):
    """A colour's channels' order (red against green, green against blue, red against blue): a dark ground within M12's 6
    levels of another can still have red and blue the other way round."""
    r, g, b = colour
    return ((r > g) - (r < g), (g > b) - (g < b), (r > b) - (r < b))


_approved_windows = {}


def approved_windows():
    """The approved windows' grounds, read from Chromium's captures of the fixtures the user approved (the dark theme at
    1): the settings window's dialog and the darkened page behind it (`settings-first-start-dark`, GM1 step 10), About's
    dialog (`about-top-dark`, step 9; its window is the fixture's width, so the page behind it is the settings one's)."""
    if not _approved_windows:
        settings = grounds(os.path.join(GOLDEN, "game-screen-settings-first-start-dark@1.png"))
        about = grounds(os.path.join(GOLDEN, "game-screen-about-top-dark@1.png"))
        _approved_windows.update(settings=settings[0], about=about[0], behind=settings[1])
    return _approved_windows


def window_look(flow, name, path, window):
    """A window of the game's (`window`: "settings" or "about") in the look approved for it: its dialog's ground and the
    page behind its backdrop, each within M12's 6 levels of Chromium's and the page's channels in the same order."""
    if not os.path.isfile(path):
        return flow.check(f"{name}: the window's grounds", False, f"no picture at {path}")
    want, (dialog, behind) = approved_windows(), grounds(path)
    flow.check(f"{name}: the window's dialog on the approved ground {want[window]}", near(dialog, want[window]), f"{dialog}")
    flow.check(f"{name}: the page behind the window darkened as approved {want['behind']} (its channels in that order)",
               near(behind, want["behind"]) and order(behind) == order(want["behind"]), f"{behind}")


def approved_look(flow, name, path, continued, left_out):
    """The start screen in the look the user approved (each colour within M12's 6 levels of Chromium's capture): the
    dialog's ground, the labels' lettering, Continue's lettering greyed or enabled (`continued`), the left-out line's ink
    (`left_out`: whether the line is there)."""
    want, seen = approved(), look(path)
    if not flow.check(f"{name}: the start screen's dialog found (its six buttons)", seen is not None):
        return
    flow.check(f"{name}: the dialog's ground the approved one {want['ground']}", near(seen["ground"], want["ground"]), f"{seen['ground']}")
    flow.check(f"{name}: the buttons' labels (New character to About) in the approved lettering {want['label']}",
               all(c is not None and near(c, want["label"]) for c in seen["labels"][1:]), f"{seen['labels'][1:]}")
    state, colour = ("enabled", want["enabled"]) if continued else ("greyed", want["greyed"])
    flow.check(f"{name}: Continue drawn {state} (its lettering the approved {colour})", seen["labels"][0] is not None and near(seen["labels"][0], colour),
               f"{seen['labels'][0]}")
    if left_out:
        flow.check(f"{name}: the left-out line under the buttons in the approved ink {want['left_out']}",
                   bool(seen["under"]) and all(c is not None and near(c, want["left_out"]) for c in seen["under"]), f"{seen['under']}")
    else:
        flow.check(f"{name}: no line under the buttons", not seen["under"], f"{seen['under']}")


def settings_picture(flow, name, path, rows):
    """The settings window over the start screen and its mod rows by their stripes: `rows` (loaded, off, left out)."""
    picture(flow, name, path, "the settings window over the start screen (the page darkened, the dialog's ground)", window_over_start)
    window_look(flow, name, path, "settings")
    found = tuple(stripes(path, colour) for colour in (LOADED_STRIPE, OFF_STRIPE, LEFT_OUT_STRIPE))
    words = ", ".join(f"{n} {state}" for n, state in zip(rows, ("loaded", "off", "left out")) if n) or "no row"
    flow.check(f"{name}: the mod list's rows by their stripes: {words}", found == rows, f"{found} (loaded, off, left out)")


# --- The flow ---------------------------------------------------------------------------------------------------------

def unpack(archive, into):
    os.makedirs(into)
    with tarfile.open(archive, "r:gz") as tar:
        tar.extractall(into, filter="data")


def other_version(version):
    """A release version that isn't `version`: the next release of its day, or for a dev build today's first."""
    if version == "dev":
        return datetime.datetime.now(datetime.timezone.utc).strftime("%Y.%-m.%-d") + ".1"
    year, month, day, n = version.split(".")
    return f"{year}.{month}.{day}.{int(n) + 1}"


def dotnet(arguments, log, env=None):
    """A dotnet command from the engine folder (MSBuild's nodes and server not kept), its output in `log`."""
    env = dict(env or os.environ, MSBUILDDISABLENODEREUSE="1", DOTNET_CLI_USE_MSBUILD_SERVER="0")
    with open(log, "w", encoding="utf-8") as out:
        return subprocess.run(["dotnet"] + arguments, cwd=ENGINE, env=env, stdout=out, stderr=subprocess.STDOUT).returncode


def one_test(flow, name, project, test, build, log, env):
    """One test of a test project built in `build` (the packages' version), run with the flow's variables."""
    code = dotnet(["test", project, "--no-build", "-c", "Debug", "--artifacts-path", build, "-v", "quiet", "-nologo",
                   "--filter", f"FullyQualifiedName={test}"], log, env)
    text = open(log, encoding="utf-8", errors="replace").read()
    return flow.check(name, code == 0 and re.search(r"Passed!\s+-\s+Failed:\s+0, Passed:\s+1, Skipped:\s+0, Total:\s+1", text), text.strip()[-600:])


def start_screen_lines(flow, name, log, continued, left_out):
    """The start screen's lines (GM1-P21): shown, then Continue's state (`continued`: the slot, or None for greyed), then
    the left-out line (`left_out`'s text, or none)."""
    game = messages(log, "Game")
    at = game.index("the start screen shown") if "the start screen shown" in game else -1
    want = "Continue greyed" if continued is None else f"Continue opens {continued}"
    flow.check(f"{name}: the start screen shown, " + ("Continue greyed" if continued is None else f"Continue enabled, opening {continued}") + " (the log)",
               at >= 0 and game[at + 1:at + 2] == [want], " | ".join(game[at:at + 3]) if at >= 0 else "no start screen")
    said = [m for m in game if m.startswith("the left-out line: ")]
    if left_out is None:
        flow.check(f"{name}: no mod left out, no left-out line (the log)", not said and not any(l == "WARN" and c == "Mods" for l, c, _ in lines_of(log)), " | ".join(said))
    else:
        flow.check(f"{name}: the start screen's line names the mods left out (the log)",
                   said == [f"the left-out line: {left_out}"] and game.index(said[0]) == at + 2, " | ".join(said) or "none")


def settings_lines(flow, name, log, values, mods):
    """The settings screen's lines (GM1-P21): opened, its values, then its mod list (`mods`: the rows' lines, or none)."""
    settings = messages(log, "Settings")
    at = settings.index("the settings screen opened") if "the settings screen opened" in settings else -1
    flow.check(f"{name}: the settings screen opened with " + ("the first start's values" if values == FIRST_VALUES else "the values kept") + " (the log)",
               at >= 0 and settings[at + 1:at + 2] == [values], " | ".join(settings[at:at + 2]) if at >= 0 else "not opened")
    want = ["the mod list: none"] if not mods else [f"mod {row}" for row in mods]
    flow.check(f"{name}: the mod list " + ("empty" if not mods else "showing " + ", ".join(row.split(":")[0] for row in mods)) + " (the log)",
               at >= 0 and settings[at + 2:] == want, " | ".join(settings[at + 2:]) if at >= 0 else "")


def mods_lines(flow, name, log, expected, mounted):
    """The mod check's lines at the start (each mod's, in mounting order, its level) and the file system's [Data] mod line
    after them for each mod `mounted`, and none for the others."""
    found = [(level, f"[Mods] {message}") for level, category, message in lines_of(log) if category == "Mods"]
    flow.check(f"{name}: each mod checked in mounting order: " + "; ".join(f"{text.split(':')[0][7:]} {'WARN' if level == 'WARN' else ''}".strip() for level, text in expected) + " (the log)",
               found == expected, " | ".join(f"{l} {t}" for l, t in found))
    parsed = lines_of(log)
    data = [message[4:] for _, category, message in parsed if category == "Data" and message.startswith("mod ")]
    last_mods = max((i for i, (_, c, _) in enumerate(parsed) if c == "Mods"), default=-1)
    first_data = min((i for i, (_, c, m) in enumerate(parsed) if c == "Data" and m.startswith("mod ")), default=len(parsed))
    flow.check(f"{name}: [Data] mod only for the mods mounted, after the check's lines (the log)",
               data == list(mounted) and last_mods < first_data, " | ".join(data) or "none")


def game_runs(flow, p):
    """The game's first runs: a first start, the settings screen, About, the two crashes, a second start (runs 1 to 6)."""
    output, log, _ = p.start("game first start", "stat-fick", ["--capture-splash", p.capture("game-splash"), "--capture", p.capture("game-start")])
    picture(flow, "game first start", p.capture("game-splash"), "the splash's first frame: the BRUTAL logo on the dark ground",
            lambda f: near(f[0][1], GROUND) and share(f, lambda c: near(c, BRUTAL_YELLOW, 12)) > 0.001
            and share(f, lambda c: min(c) > 240) > 0.003)
    judged(flow, "game first start", p.capture("game-start"), "--capture after the splash: the start screen on the stone page (its six buttons, no top bar)", start_screen)
    approved_look(flow, "game first start", p.capture("game-start"), continued=False, left_out=False)
    splash, captured = log.find("the splash shown (2 s)"), log.rfind("[Application] captured")
    flow.check("game first start: the start screen captured after the splash's 2 s", 0 <= splash < captured)
    start_screen_lines(flow, "game first start", log, None, None)
    flow.check("game first start: no mods, nothing checked or mounted (the log)",
               not messages(log, "Mods") and not [m for m in messages(log, "Data") if m.startswith("mod ")])
    flow.check("game first start: no theme started (no [Audio] theme line)", not [m for m in messages(log, "Audio") if m.startswith("theme ")])
    gpu = re.search(r"\[Graphics\] GPU (.+)", log)
    flow.fact(f"the GPU: {gpu.group(1) if gpu else 'not logged'}")

    output, log, _ = p.start("game settings", "stat-fick", ["--open", "settings", "--capture", p.capture("game-settings")])
    settings_lines(flow, "game settings", log, FIRST_VALUES, [])
    settings_picture(flow, "game settings", p.capture("game-settings"), (0, 0, 0))

    output, log, _ = p.start("game about", "stat-fick", ["--about", "--capture", p.capture("game-about")])
    flow.check("game about: the credits view opened (--about)", "[Game] the credits view opened" in log)
    # GM1 step 9: About is a window of the game's over the start screen, in the first start's dark theme: its dialog's
    # ground over a fifth of the picture (28 % on 2026-11-14; the start screen alone 7.6 %) and the credits' light
    # lettering (236, 224, 196) over 0.15 % (0.37 %; the start screen alone 0.014 %).
    picture(flow, "game about", p.capture("game-about"), "About's window: the credits' light lettering on its dark ground",
            lambda f: window_over_start(f) and share(f, lambda c: near(c, ABOUT_GROUND)) > 0.2 and light_text(f) > 0.0015)
    window_look(flow, "game about", p.capture("game-about"), "about")

    for kind, where, message in (("--crash", "on the main thread", "the game crashed on purpose (--crash)"),
                                 ("--crash-thread", 'on the thread "Game crash"',
                                  "the game crashed on purpose on a thread of its own (--crash-thread)")):
        name = "game " + kind[2:]
        crashes = p.crash_files()
        output, log, log_name = p.start(name, "stat-fick", [kind, "--capture", p.capture(name.replace(" ", "-"))], expect_code=1)
        new = sorted(p.crash_files() - crashes)
        if flow.check(f"{name}: one new crash file, crash-<date>_<time>.txt", len(new) == 1, ", ".join(new) or "none"):
            path = os.path.join(p.logs, new[0])
            lines = open(path, encoding="utf-8", errors="replace").read().splitlines()
            flow.check(f"{name}: the crash file's first line the program, version and commit",
                       bool(lines) and re.fullmatch(rf"stat-fick {re.escape(flow.version)}, commit [0-9a-f]{{40}}", lines[0]),
                       lines[0] if lines else "empty")
            flow.check(f"{name}: the crash file says when and where ({where})",
                       len(lines) > 1 and re.fullmatch(rf"crashed \d{{4}}-\d\d-\d\d \d\d:\d\d:\d\d [+-]\d\d:\d\d {re.escape(where)}", lines[1]),
                       lines[1] if len(lines) > 1 else "")
            flow.check(f"{name}: the crash file names the run's log and holds the exception",
                       len(lines) > 3 and lines[3] == f"log {os.path.join(p.logs, log_name or '?')}"
                       and f"System.InvalidOperationException: {message}" in lines)
            order = [log.find(f"crash file {path}"), log.find("the crash window opens"),
                     log.find(f"captured {p.capture(name.replace(' ', '-'))}"), log.find("the crash window closed")]
            flow.check(f"{name}: the log: the crash file, then the crash window opened, captured and closed",
                       all(i >= 0 for i in order) and order == sorted(order))
        flow.check(f"{name}: nothing of .NET's own (no \"Unhandled exception\")", "Unhandled exception" not in output)
        picture(flow, name, p.capture(name.replace(" ", "-")), "the crash window: the dark ground, the path's field and Close in ember",
                lambda f: near(f[0][1], GROUND) and share(f, lambda c: near(c, EMBER, 8)) > 0.0002)

    second_start(flow, p)


def second_start(flow, p):
    """A second start on the same per-user folder while the first runs (GM1-P14): it ends with 0 saying the first was
    asked forward, and the first logs the request and ends as it would."""
    before = (p.logs_of("stat-fick"), p.crash_files(), p.logs_of("statventure-editor"))
    first = launch([p.game, "--capture", p.capture("game-first-of-two"), "--frames", str(FIRST_FRAMES)], p.env, p.folder("game first of two"))
    # The first's start screen shown (its log says so), then the second started.
    shown, deadline = False, time.monotonic() + RUN_SECONDS
    while not shown and time.monotonic() < deadline and not isinstance(first, str) and first[0].poll() is None:
        for name in p.logs_of("stat-fick") - before[0]:
            shown = shown or "[Game] the start screen shown" in open(os.path.join(p.logs, name), encoding="utf-8", errors="replace").read()
        time.sleep(0.05)
    flow.check("game first of two: its start screen shown before the second starts (the log)", shown)
    second_before = (p.logs_of("stat-fick"), p.crash_files(), p.logs_of("statventure-editor"))
    output, _, _ = p.start("game second of two", "stat-fick", ["--capture", p.capture("game-second-of-two")], log=False, before=second_before,
                           handle=launch([p.game, "--capture", p.capture("game-second-of-two")], p.env, p.folder("game second of two")))
    flow.check("game second of two: it said the first was asked to come forward", output.strip() == FORWARDED, output.strip()[-300:])
    output, log, _ = p.start("game first of two", "stat-fick", [], handle=first, before=before)
    asked = [m for m in messages(log, "Game") if m.startswith("another start asked for the window: ")]
    flow.check("game first of two: it took the request, its window brought forward (the log)",
               len(asked) == 1 and "focused" in asked[0] and log.find(asked[0]) > log.find("the start screen shown"), " | ".join(asked) or "none")
    flow.check("game first of two: it ran on and captured after the request (the log)",
               log.find("[Application] captured") > log.find("another start asked for the window"))


def editor_runs(flow, p, other_game, other):
    """The editor's own expectations (its runs 1 to 4, and the refusal, which opens no window)."""
    game = p.game_folder
    v = flow.version
    output, log, _ = p.start("editor first start", "statventure-editor", ["--player-folder", p.player, "--capture", p.capture("editor-where")])
    flow.check("editor first start: no game known, \"Where is Stat Fick?\" (the log)", "[Editor] no game's folder known: \"Where is Stat Fick?\"" in log)
    picture(flow, "editor first start", p.capture("editor-where"), "\"Where is Stat Fick?\": the page on the dark ground with its ember accents",
            lambda f: near(f[0][1], GROUND) and share(f, lambda c: near(c, EMBER, 8)) > 0.0005)

    library = os.path.join(game, "Statventure.Game.Data.dll")
    output, log, _ = p.start("editor --game", "statventure-editor", ["--game", game, "--player-folder", p.player, "--capture", p.capture("editor-game")])
    loaded = re.search(rf"\[Editor\] the game's data library {re.escape(library)}: (\S+), commit ([0-9a-f]{{40}}), (\d+) record kinds", log)
    flow.check(f"editor --game: the game's data library loaded from the game's folder, its version {v} (the log)",
               loaded is not None and loaded.group(1) == v, loaded.group(0) if loaded else output[:300])
    if loaded:
        p.commits.add(loaded.group(2))
    flow.check("editor --game: the editor on the game (the log)", f"[Editor] the game in {game}\n" in log + "\n")
    picture(flow, "editor --game", p.capture("editor-game"), "the editor's shell (its panes)", lambda f: near(f[0][1], PANES))

    os.makedirs(os.path.join(p.player, "editor"), exist_ok=True)
    remembered = os.path.join(p.player, "editor", "game.json")

    def remember(folder):
        with open(remembered, "w", encoding="utf-8") as f:
            json.dump({"version": 1, "folder": folder}, f)

    remember(other_game)
    output, log, _ = p.start("editor remembers another version", "statventure-editor", ["--player-folder", p.player, "--capture", p.capture("editor-other-version")])
    said = f"[Editor] \"Where is Stat Fick?\": {other_game} holds Stat Fick {other}, and this editor works only with Stat Fick {v}"
    flow.check("editor remembers another version: \"Where is Stat Fick?\" saying both versions (the log)", said in log)
    picture(flow, "editor remembers another version", p.capture("editor-other-version"), "\"Where is Stat Fick?\" again",
            lambda f: near(f[0][1], GROUND) and share(f, lambda c: near(c, EMBER, 8)) > 0.0005)

    # (--capture too, so an editor that took the game would end by itself rather than wait for the time limit.)
    output, _, _ = p.start("editor --game of another version", "statventure-editor",
                           ["--game", other_game, "--player-folder", p.player, "--capture", p.capture("editor-not-refused")], expect_code=2, log=False)
    flow.check("editor --game of another version: refused naming both versions, with the usage",
               f"Statventure Editor: {other_game} holds Stat Fick {other}, and this editor works only with Stat Fick {v}\n" in output
               and "usage: statventure-editor [--repo <engine folder> | --game <game folder>]" in output, output.strip()[-400:])

    remember(game)
    output, log, _ = p.start("editor remembers the game", "statventure-editor", ["--player-folder", p.player, "--capture", p.capture("editor-remembered")])
    loaded = re.search(rf"\[Editor\] the game's data library {re.escape(library)}: (\S+), commit ([0-9a-f]{{40}}), (\d+) record kinds", log)
    flow.check(f"editor remembers the game: its data library loaded, {v}, the kinds counted (the log)",
               loaded is not None and loaded.group(1) == v, loaded.group(0) if loaded else "")
    if loaded:
        p.commits.add(loaded.group(2))
    flow.check("editor remembers the game: the editor on it (the log)", f"[Editor] the game in {game}\n" in log + "\n")
    picture(flow, "editor remembers the game", p.capture("editor-remembered"), "the editor's shell", lambda f: near(f[0][1], PANES))


def editor_mod(flow, p, build, logs):
    """The mod made by the editor in-process against the unpacked game (GameFolderModTests, built with the packages'
    version), then checked and mounted by the packaged game and shown in its mod list."""
    env = dict(os.environ, STATVENTURE_END_TO_END_GAME=p.game_folder, STATVENTURE_END_TO_END_VERSION=flow.version,
               STATVENTURE_END_TO_END_MODS=p.mods, STATVENTURE_END_TO_END_ABOUT=p.capture("editor-about"))
    one_test(flow, "the mod: the editor's flow against the unpacked game passed (GameFolderModTests, one test)",
             "Tests/Statventure.Tests", TEST, build, os.path.join(logs, "editor-test.log"), env)
    mod = os.path.join(p.mods, GOOD_MOD)
    flow.check("the mod: ember-rite.pak in the per-user folder's mods/", os.path.isfile(mod))
    picture(flow, "the editor's About (in-process)", p.capture("editor-about"), "the credits dialog over the editor",
            lambda f: len(f) > 100 and share(f, lambda c: min(c) > 200) > 0.002)

    output, log, _ = p.start("game with the mod", "stat-fick", ["--capture", p.capture("game-mod")])
    mods_lines(flow, "game with the mod", log, [("INFO", LOADED)], [mod])
    start_screen_lines(flow, "game with the mod", log, None, None)
    judged(flow, "game with the mod", p.capture("game-mod"), "the start screen drawn", start_screen)
    approved_look(flow, "game with the mod", p.capture("game-mod"), continued=False, left_out=False)

    output, log, _ = p.start("game with the mod: settings", "stat-fick", ["--open", "settings", "--capture", p.capture("game-mod-settings")])
    settings_lines(flow, "game with the mod: settings", log, FIRST_VALUES, ["ember-rite.pak: Loaded"])
    settings_picture(flow, "game with the mod: settings", p.capture("game-mod-settings"), (1, 0, 0))


def slot_times(p, slot):
    """A slot's save and backup files' modification times (ns), None when missing."""
    return tuple(os.stat(f).st_mtime_ns if os.path.exists(f) else None for f in (os.path.join(p.saves, slot + ".dat"), os.path.join(p.saves, slot + ".dat.bak")))


def player_runs(flow, p, build, logs):
    """What a player's own runs leave (the game's in-process test), then the packaged game on it: the broken mods left out
    and named, Continue enabled and run, the slot written back on quit, the character file loaded, a mod switched off."""
    env = dict(os.environ, STATVENTURE_END_TO_END_PLAYER=p.player, STATVENTURE_END_TO_END_FILES=p.files, STATVENTURE_END_TO_END_VERSION=flow.version)
    one_test(flow, "the player's folder: a character, a setting, a character file and a mod made through the game's parts (PlayerFolderTests, one test)",
             "Tests/Statventure.Game.Tests", GAME_TEST, build, os.path.join(logs, "game-test.log"), env)
    character_file = os.path.join(p.files, CHARACTER_FILE)
    flow.check("the player's folder: the slot saved with its backup, the character file in the run's own folder",
               all(slot_times(p, SLOT)) and os.path.isfile(character_file) and os.path.isfile(os.path.join(p.files, ODD_MOD)))

    # Two broken mods beside the good one: a kind the game doesn't know (the test's), a byte of an index flipped.
    shutil.copyfile(os.path.join(p.files, ODD_MOD), os.path.join(p.mods, ODD_MOD))
    broken = bytearray(open(os.path.join(p.mods, GOOD_MOD), "rb").read())
    broken[-1] ^= 0xFF   # the index ends the pack: its last byte is the last entry's hash, so the index's own hash fails
    open(os.path.join(p.mods, BROKEN_MOD), "wb").write(bytes(broken))
    checked = [("WARN", f"[Mods] {BROKEN_MOD}: left out: {BROKEN_PROBLEM}"), ("INFO", LOADED), ("WARN", f"[Mods] {ODD_MOD}: left out: {ODD_PROBLEM}")]
    rows = [f"{BROKEN_MOD}: Left out: {BROKEN_PROBLEM}", f"{GOOD_MOD}: Loaded", f"{ODD_MOD}: Left out: {ODD_PROBLEM}"]
    good = os.path.join(p.mods, GOOD_MOD)

    saved = slot_times(p, SLOT)
    output, log, _ = p.start("game with a character and broken mods", "stat-fick", ["--capture", p.capture("game-continue-enabled")])
    mods_lines(flow, "game with a character and broken mods", log, checked, [good])
    start_screen_lines(flow, "game with a character and broken mods", log, SLOT, LEFT_OUT_LINE)
    enabled = p.capture("game-continue-enabled")
    judged(flow, "game with a character and broken mods", enabled, "the start screen drawn", start_screen)
    approved_look(flow, "game with a character and broken mods", enabled, continued=True, left_out=True)
    flow.check("game with a character and broken mods: the slot not written (nothing opened)", slot_times(p, SLOT) == saved)

    output, log, _ = p.start("game settings with broken mods", "stat-fick", ["--open", "settings", "--capture", p.capture("game-broken-settings")])
    settings_lines(flow, "game settings with broken mods", log, CHANGED_VALUES, rows)
    settings_picture(flow, "game settings with broken mods", p.capture("game-broken-settings"), (1, 0, 2))

    saved = slot_times(p, SLOT)
    output, log, _ = p.start("game --run continue", "stat-fick", ["--run", "continue", "--capture", p.capture("game-continued")])
    session, worlds = sessions(log)
    flow.check(f"game --run continue: Continue opened {SLOT} (the log)",
               session == [f"opened {SLOT}"] and log.find(f"Continue opens {SLOT}") < log.find(f"opened {SLOT}") and "continue: not possible" not in log,
               " | ".join(session) or "nothing opened")
    flow.check(f"game --run continue: {SLOT}'s hero has no race, so the new hero's flow is asked for (the log; Q26)",
               NEW_HERO_FLOW in messages(log, "Game") and log.find(f"Continue opens {SLOT}") < log.find(NEW_HERO_FLOW) < log.find(f"opened {SLOT}"),
               " | ".join(messages(log, "Game")))
    flow.check(f"game --run continue: the race carousel shows for it, on the mod's race first (the log: {CAROUSEL_FOR_ALRIK})",
               messages(log, "Races") == [CAROUSEL_FOR_ALRIK] and log.find(NEW_HERO_FLOW) < log.find(CAROUSEL_FOR_ALRIK), " | ".join(messages(log, "Races")))
    judged(flow, "game --run continue", p.capture("game-continued"), "neither the start screen nor the character's page (Q26)", neither_start_nor_sheet)
    # The character was made without the game's data, so without a world: it gets one, written as it is opened, then again on quit.
    now = slot_times(p, SLOT)
    flow.check(f"game --run continue: {SLOT} had no world and gets one (the log)", worlds == [SLOT], " | ".join(worlds) or "no world made")
    flow.check(f"game --run continue: the slot written with its world and back on quit ({SLOT}.dat and its backup, the save with the world, both newer)",
               None not in now and now[0] > now[1] > saved[0], f"{saved} -> {now}")

    output, log, _ = p.start("game --run load-character", "stat-fick", ["--run", f"load-character={character_file}", "--capture", p.capture("game-loaded")])
    session, _ = sessions(log)
    flow.check(f"game --run load-character: the character file loaded into a new slot, {SLOT}-2 (the log)",
               session == [f"{character_file} loaded into {SLOT}-2"] and f"[Ui] status (Info): Loaded {CHARACTER_FILE}" in log, " | ".join(session) or "nothing loaded")
    settings = json.load(open(os.path.join(p.player, "settings.json"), encoding="utf-8"))
    flow.check(f"game --run load-character: {SLOT}-2 saved and the last character, the file's folder the first recent place (settings.json)",
               all(slot_times(p, SLOT + "-2")) and settings.get("lastCharacter") == f"{SLOT}-2" and (settings.get("recentPlaces") or [None])[0] == p.files,
               f"lastCharacter {settings.get('lastCharacter')}, recentPlaces {settings.get('recentPlaces')}")
    flow.check(f"game --run load-character: the file's hero has no race, so the new hero's flow is asked for (the log; Q26)",
               NEW_HERO_FLOW in messages(log, "Game") and log.find(f"loaded into {SLOT}-2") < log.find(NEW_HERO_FLOW), " | ".join(messages(log, "Game")))
    flow.check(f"game --run load-character: the race carousel shows for it (the log: {CAROUSEL_FOR_ALRIK})",
               messages(log, "Races") == [CAROUSEL_FOR_ALRIK] and log.find(NEW_HERO_FLOW) < log.find(CAROUSEL_FOR_ALRIK), " | ".join(messages(log, "Races")))
    judged(flow, "game --run load-character", p.capture("game-loaded"), "neither the start screen nor the character's page (Q26)", neither_start_nor_sheet)

    # The good mod switched off in settings.json (Q3; what the mod list's switch writes), at the next start.
    settings = json.load(open(os.path.join(p.player, "settings.json"), encoding="utf-8"))
    settings["mods"] = {GOOD_MOD: {"on": False}}
    with open(os.path.join(p.player, "settings.json"), "w", encoding="utf-8") as f:
        json.dump(settings, f, indent=2)
    output, log, _ = p.start("game with the mod switched off", "stat-fick", ["--open", "settings", "--capture", p.capture("game-mod-off")])
    mods_lines(flow, "game with the mod switched off", log, [checked[0], ("INFO", f"[Mods] {GOOD_MOD}: off"), checked[2]], [])
    start_screen_lines(flow, "game with the mod switched off", log, f"{SLOT}-2", LEFT_OUT_LINE)
    settings_lines(flow, "game with the mod switched off", log, CHANGED_VALUES, [rows[0], f"{GOOD_MOD}: Off", rows[2]])
    settings_picture(flow, "game with the mod switched off", p.capture("game-mod-off"), (0, 1, 2))


# --- The new hero's flow (GM2 step 13) ---------------------------------------------------------------------------------

PLAN_TEST = "Statventure.Game.Tests.HeroFlowPlanTests.TheShippedDataPlansTheNewHerosFlow"


class Heroes:
    """The new hero's runs (GM2 step 13; GM3 step 17's gear runs on `folder` "gear-player"): the packaged game on a
    per-user folder of their own (the player's runs' mods and characters aside), started as `Programs.start` starts it,
    each run's one new log read."""

    def __init__(self, flow, p, folder="hero-player"):
        self.flow = flow
        self.p = p
        self.data_home = os.path.join(p.run_folder, folder)
        self.player = os.path.join(self.data_home, "stat-fick")
        self.logs = os.path.join(self.player, "logs")
        os.makedirs(self.data_home)
        self.env = dict(os.environ, XDG_DATA_HOME=self.data_home, ALSOFT_DRIVERS="null")

    def logs_now(self):
        return set(os.listdir(self.logs)) if os.path.isdir(self.logs) else set()

    def run(self, name, arguments):
        """The game started with `arguments` and a capture two frames after its last --do step (the picture for a person
        to look at, not judged; it ends the run); its exit, one new log, the log's first line; gives the log's text (""
        without one). The log is kept in the run's folder as `game.log` too (the game keeps its last ten only)."""
        flow, before = self.flow, self.logs_now()
        capture = self.capture_of(name)
        folder = self.p.folder(name)
        code, output, seconds = headless([self.p.game] + arguments + ["--capture", capture, "--frames", "2"], self.env, folder)
        flow.check(f"{name}: ended with 0", code == 0, f"{code}: {output[-600:]}" if code != 0 else f"{seconds:.1f} s")
        new = sorted(n for n in self.logs_now() - before if n.startswith("stat-fick-"))
        if not flow.check(f"{name}: one new log", len(new) == 1, ", ".join(new) or "none"):
            return ""
        text = open(os.path.join(self.logs, new[0]), encoding="utf-8", errors="replace").read()
        with open(os.path.join(folder, "game.log"), "w", encoding="utf-8") as kept:
            kept.write(text)
        self.p.game_logs[new[0]] = text
        header = re.match(rf"^\s*[0-9.]+ INFO  \[Program\] stat-fick (\S+), commit ([0-9a-f]{{40}})$", text.splitlines()[0] if text else "")
        flow.check(f"{name}: the log's first line names stat-fick {flow.version}", header is not None and header.group(1) == flow.version)
        if header:
            self.p.commits.add(header.group(2))
        return text

    def capture_of(self, name):
        """Where the run `name` leaves its capture."""
        return self.p.capture(name.replace(" ", "-").replace(":", ""))

    def settings(self, **values):
        """settings.json with `values` set (what the settings screen's switches write: Dev Mode's `devMode`)."""
        path = os.path.join(self.player, "settings.json")
        if not os.path.isfile(path) and not any(values.values()):
            return   # a first start's defaults say so already
        settings = json.load(open(path, encoding="utf-8")) if os.path.isfile(path) else {}
        settings.update(values)
        with open(path, "w", encoding="utf-8") as f:
            json.dump(settings, f, indent=2)


def do(*steps):
    """The command line's --do steps (GM2-P48)."""
    return [argument for step in steps for argument in ("--do", step)]


def name_steps(name):
    """The new character's name: the prompt's field clicked, its text cleared, the empty name refused (Enter), the name
    typed and taken (Enter)."""
    return ["click=.game-prompt-field", "key=Control+a", "key=Backspace", "key=Enter", f"type={name}", "key=Enter"]


def said_as(step):
    """A --do value as the game logs its step given (InputStep's words): click <selector>, type "<text>", key <keys>."""
    kind, text = step.split("=", 1)
    if kind == "type":
        return 'type "' + text.replace("\\", "\\\\").replace('"', '\\"') + '"'
    return f"{kind} {text}"


def given(flow, name, log, steps):
    """Every --do step given, in order, none left (the log's [Game] --do lines)."""
    said = [m for m in messages(log, "Game") if m.startswith("--do ")]
    flow.check(f"{name}: its {len(steps)} --do steps given in order, none left (the log)",
               said == [f"--do {said_as(step)}" for step in steps], " | ".join(said[-3:]))


def in_order(flow, name, log, what, texts):
    """Each of `texts` in a line of the log after the one before it."""
    at, missing = 0, None
    for text in texts:
        found = log.find(text, at)
        if found < 0:
            missing = text
            break
        at = found + len(text)
    flow.check(f"{name}: {what} (the log, in order)", missing is None, f"not after the one before: {missing}" if missing else "")


UNDERRUN = re.compile(r"^underrun at [0-9.]+ s$")


def no_warnings(flow, name, log, allowed=()):
    """No warning or error in the log but those `allowed` (category, message), and OpenAL Soft's null device's underruns
    (`[Audio] underrun at <t> s`: the sound's output, which the runs send nowhere, falling behind while a start loads; a
    few in almost every run of the game, GM1's runs too, none of them the flow's)."""
    found = [f"{level} [{category}] {message}" for level, category, message in lines_of(log)
             if level in ("WARN", "ERROR") and (category, message) not in allowed
             and not (category == "Audio" and UNDERRUN.match(message))]
    flow.check(f"{name}: no warning or error (the log)", not found, " | ".join(found[:3]))


def hero_runs(flow, p, build, logs):
    """GM2 step 13's new hero's flow, for each playable race with looks the shipped data has (the human with each of its
    eight presets, the other races alternately a man with its first man's preset and a woman with its last woman's, the
    dwarf a man; the race and the preset are the plan's parameters): the plan of the
    shipped data made in-process (HeroFlowPlanTests, built with the packages' version, on the unpacked game's packs),
    then the packaged game driven by --do as a player drives it (GM2-P48), every stage read from its log: a new
    character, the empty name refused, the name taken; the race chosen in the carousel; in the maker a random roll, the
    preset, another build, each of the race's own parts (those a human isn't offered; else the hair), the beard where
    one is offered (a man of a race without beards: none in any look logged) and another colour, each the look the plan
    worked out; Begin, the hero's sheet with that look and its race's numbers, its figure; then,
    Continued in Dev Mode (nothing gives EXP in GM2: Dev Mode's levelling without EXP, Q27), a level up and a point spent;
    then Continued again outside Dev Mode: the same hero, look and points. Once at the end: Dev Mode's carousel through
    every race, each with looks its figure, each enemy-only one its empty panel (Q69), and the maker refusing an
    enemy-only race in Dev Mode and outside it (where the carousel lists the playable races only)."""
    plan_file = os.path.join(p.run_folder, "hero-plan.json")
    env = dict(os.environ, STATVENTURE_END_TO_END_GAME=p.game_folder, STATVENTURE_END_TO_END_PLAN=plan_file, STATVENTURE_END_TO_END_VERSION=flow.version)
    if not one_test(flow, "the new hero's plan: what the shipped data offers and the numbers its rules give (HeroFlowPlanTests, one test)",
                    "Tests/Statventure.Game.Tests", PLAN_TEST, build, os.path.join(logs, "plan-test.log"), env):
        return
    plan = json.load(open(plan_file, encoding="utf-8"))
    flow.fact(f"the new hero's flow: {len(plan['flows'])} flows over {len({f['race'] for f in plan['flows']})} races "
              f"({', '.join(sorted({f['race'] for f in plan['flows']}))}); {plan['playable']} playable races of {plan['races']}; "
              f"the other races' men: {', '.join(f['race'] for f in plan['flows'] if f['race'] != 'human' and f['sex'] == 'male')}, "
              f"women: {', '.join(f['race'] for f in plan['flows'] if f['race'] != 'human' and f['sex'] == 'female')}")
    h = Heroes(flow, p)
    attribute = plan["attribute"]
    last = None
    told = set()
    for number, f in enumerate(plan["flows"], 1):
        race, preset, hero_name = f["race"], f["preset"], f"Hero {number} {f['name']}"
        label = f"new hero {number} ({race}, {preset})"
        figure = f"#hero-view: the {race}'s figure, {f['figure']}"

        # Made: the name, the race, the maker's steps, Begin.
        parts = f["parts"]
        steps = name_steps(hero_name) + [
            f'click=.races-strip-item[data-race="{race}"]', "click=#races-choose", "click=#maker-random",
            f'click=.maker-preset[data-preset="{preset}"]', f'click=[data-key="build:{f["build"]}"]']
        for part in parts:
            # Each part's row opened, its option chosen, the row closed again (a long list would push the colours down).
            steps += [f'click=[data-key="head:part:{part["category"]}"]', f'click=[data-key="part:{part["category"]}:{part["option"]}"]',
                      f'click=[data-key="head:part:{part["category"]}"]']
        steps += [f'click=[data-key="head:colour:{f["slot"]}"]', f'click=[data-key="colour:{f["slot"]}:{f["swatch"]}"]', "click=#maker-begin"]
        if (race, f["sex"]) not in told:
            # What the maker offers the race's man or woman (its rows as the race has them: a part's options, a "none"
            # among them or not), once for each.
            told.add((race, f["sex"]))
            flow.fact(f"{label}: the maker offers the {f['sex']} " + "; ".join(
                f"{category} {len(options)}" + (" (one none)" if f"{category}-none" in options else " (no none)")
                for category, options in f["offered"].items()) + "; the flow changes " + ", ".join(p["category"] for p in parts))
        h.settings(devMode=False)
        log = h.run(f"{label}: made", ["--run", "new-character"] + do(*steps))
        given(flow, f"{label}: made", log, steps)
        session, worlds = sessions(log)
        slot = session[0][len("a new character in "):] if session and session[0].startswith("a new character in ") else None
        flow.check(f"{label}: made: the empty name refused with the bubble's words, the name taken into a new slot (the log)",
                   slot is not None and session == [f"a new character in {slot}"] and worlds == [slot]
                   and messages(log, "Ui").count('"Name your character" refused "": Your character needs a name.') == 1
                   and f"a new character, {slot}" in messages(log, "Game"), " | ".join(session + messages(log, "Ui")))
        flow.check(f"{label}: made: the race carousel on the first playable race of {plan['playable']}, {race} chosen (the log)",
                   messages(log, "Races") == [f"the race carousel opened on {plan['first']} ({plan['playable']} races)", f"{race} chosen: its look next"],
                   " | ".join(messages(log, "Races")))
        maker = messages(log, "Maker")
        flow.check(f"{label}: made: the maker on the race's first preset, a roll, then the preset, the build, "
                   f"{len(parts)} part{'s' if len(parts) > 1 else ''} ({', '.join(p['category'] for p in parts)}) and the colour each the planned look (the log)",
                   len(maker) == 5 + len(parts) and maker[0] == f"the maker opened for the {race} ({f['startBody']}, preset {f['start']})"
                   and maker[1].startswith("a random look: ") and maker[2:] == [f"preset {preset}: {f['presetLook']}", f"build {f['build']}: {f['buildLook']}"]
                   + [f"{p['category']} {p['option']}: {p['look']}" for p in parts] + [f"colour {f['slot']} {f['swatch']}: {f['look']}"],
                   " | ".join(m[:120] for m in maker))
        if f["sex"] == "male" and "beard" not in f["offered"]:
            # A man of a race without beards (Q76, the lizardman): no look of the race the run logged has a beard (a look
            # names every row the maker offers it; the carousel opens on another race's figure first).
            looks = messages(log, "Maker") + messages(log, "Sheet") + [m for m in messages(log, "Figures") if f" the {race}'s figure, " in m]
            bearded = [m for m in looks if re.search(r"[;,] beard ", m)]
            flow.check(f"{label}: made: a man of a race without beards: no beard in any look of the race the run logged (the log; Q76)",
                       not bearded, " | ".join(m[:100] for m in bearded[:2]))
        flow.check(f"{label}: made: Begin made the hero a {race}, {f['sex']}, body {f['body']} (the log)",
                   slot is not None and messages(log, "Hero") == [f"{slot}: the hero is a {race}, {f['sex']}, body {f['body']}"], " | ".join(messages(log, "Hero")))
        flow.check(f"{label}: made: the sheet shows the hero with its race's numbers and the look made (the log)",
                   messages(log, "Sheet") == [f"{slot} shown: {hero_name}, {race}; {f['begun']}; look {f['look']}"], " | ".join(messages(log, "Sheet")))
        figures = messages(log, "Figures")
        flow.check(f"{label}: made: the carousel's figure of the race, the maker's last figure the look made, the sheet's the same (the log)",
                   any(m.startswith(f"#races-figure: the {race}'s figure, ") for m in figures)
                   and [m for m in figures if m.startswith("#maker-figure: ")][-1:] == [f"#maker-figure: the {race}'s figure, {f['figure']}"]
                   and figures[-1:] == [figure], " | ".join(m[:100] for m in figures[-2:]))
        in_order(flow, f"{label}: made", log, "each step before what it set off", [
            "--do key Enter", '"Name your character" refused', f"--do type \"{hero_name}\"", "a new character in", "the race carousel opened",
            "--do click #races-choose", "chosen: its look next", "the maker opened", "--do click #maker-random", "a random look: ",
            f'--do click .maker-preset[data-preset="{preset}"]', f"preset {preset}: ", f'--do click [data-key="build:{f["build"]}"]', f"build {f['build']}: "]
            + [text for p in parts for text in (f'--do click [data-key="part:{p["category"]}:{p["option"]}"]', f"{p['category']} {p['option']}: ")]
            + [f'--do click [data-key="colour:{f["slot"]}:{f["swatch"]}"]', f"colour {f['slot']} {f['swatch']}: ", "--do click #maker-begin",
               "the hero is a", "shown: "])
        no_warnings(flow, f"{label}: made", log)
        if slot is None:
            continue
        last = (slot, hero_name, f)

        # Continued in Dev Mode (nothing gives EXP in GM2: Dev Mode levels up without it, Q27): a level up, a point spent.
        steps = ["click=#level-up-button", f'click=.stat-stepper[data-action="increase"][data-stat="{attribute}"]']
        h.settings(devMode=True)
        log = h.run(f"{label}: levelled", ["--run", "continue"] + do(*steps))
        given(flow, f"{label}: levelled", log, steps)
        flow.check(f"{label}: levelled: Continue opened {slot}, the same hero and look, then the level up and the point on {attribute} (the log)",
                   messages(log, "Session") == [f"opened {slot}"]
                   and messages(log, "Sheet") == [f"{slot} shown: {hero_name}, {race}; {f['begun']}; look {f['look']}",
                                                  f"level up: {f['levelled']}", f"a point spent on {attribute}: {f['spent']}"],
                   " | ".join(messages(log, "Session") + messages(log, "Sheet")))
        no_warnings(flow, f"{label}: levelled", log)

        # Continued again outside Dev Mode: the same hero, look and points.
        h.settings(devMode=False)
        log = h.run(f"{label}: continued", ["--run", "continue"])
        flow.check(f"{label}: continued: the same hero, look, level and points as saved, its figure the look (the log)",
                   messages(log, "Session") == [f"opened {slot}"]
                   and messages(log, "Sheet") == [f"{slot} shown: {hero_name}, {race}; {f['spent']}; look {f['look']}"]
                   and figure in messages(log, "Figures"), " | ".join(messages(log, "Sheet")))
        no_warnings(flow, f"{label}: continued", log)

    if last is None:
        return
    slot, hero_name, f = last
    enemy = plan["enemy"]
    refused = f"open-maker: the {enemy} is no playable race, nothing done"
    # Dev Mode's carousel (the seal): every race in turn by the arrow key (Q27, Q43), each race with looks its figure (its
    # first preset; the hero's own look for the hero's race), each enemy-only one its panel empty (Q69); then left, the
    # sheet again.
    order = plan["order"]
    steps = ["click=#race-select-button"] + ["key=ArrowRight"] * (len(order) - 1) + ["click=#races-leave"]
    h.settings(devMode=True)
    log = h.run("Dev Mode's carousel", ["--run", "continue"] + do(*steps))
    given(flow, "Dev Mode's carousel", log, steps)
    shown = [m for m in messages(log, "Figures") if m.startswith("#races-figure: ")]
    figured = [o["race"] for o in order if o["looks"]]
    empty = [o["race"] for o in order if not o["looks"]]
    flow.check(f"Dev Mode's carousel: the seal opened it on the hero's race with all {plan['races']} races (the log)",
               messages(log, "Races") == [f"the race carousel opened on {f['race']} ({plan['races']} races, Dev Mode)"], " | ".join(messages(log, "Races")))
    flow.check(f"Dev Mode's carousel: each of the {len(figured)} races with looks shown with its figure (the log)",
               all(any(m.startswith(f"#races-figure: the {r}'s figure, ") for m in shown) for r in figured),
               ", ".join(r for r in figured if not any(m.startswith(f"#races-figure: the {r}'s figure, ") for m in shown)))
    flow.check(f"Dev Mode's carousel: each of the {len(empty)} enemy-only races with its panel empty, each said once (the log; Q69)",
               sorted(m for m in shown if "no look" in m) == sorted(f"#races-figure: no look for the {r}: the panel stays empty" for r in empty),
               f"{sum(1 for m in shown if 'no look' in m)} said")
    flow.check("Dev Mode's carousel: left for the sheet again (the log)",
               len(messages(log, "Sheet")) == 2 and log.rfind("#races-figure: ") < log.rfind(f"{slot} shown: "), " | ".join(m[:60] for m in messages(log, "Sheet")))
    no_warnings(flow, "Dev Mode's carousel", log)
    log = h.run("Dev Mode's maker for an enemy-only race", ["--run", "continue", "--run", f"open-maker={enemy}"])
    flow.check(f"Dev Mode's maker for an enemy-only race: refused, nothing shown (the log: {refused})",
               messages(log, "Maker") == [refused], " | ".join(messages(log, "Maker")))
    no_warnings(flow, "Dev Mode's maker for an enemy-only race", log, allowed=[("Maker", refused)])
    # A new hero left in the carousel; continued, the maker refuses an enemy-only race as outside Dev Mode it must, and the
    # carousel lists the playable races only.
    h.settings(devMode=False)
    steps = name_steps("Unfinished")
    log = h.run("a hero left unfinished", ["--run", "new-character"] + do(*steps))
    given(flow, "a hero left unfinished", log, steps)
    flow.check("a hero left unfinished: the carousel shown, nothing chosen (the log)",
               messages(log, "Races") == [f"the race carousel opened on {plan['first']} ({plan['playable']} races)"] and not messages(log, "Maker"),
               " | ".join(messages(log, "Races")))
    log = h.run("the maker for an enemy-only race", ["--run", "continue", "--run", f"open-maker={enemy}"])
    flow.check(f"the maker for an enemy-only race: refused for the unfinished hero, the carousel of the {plan['playable']} playable races (the log)",
               messages(log, "Maker") == [refused]
               and messages(log, "Races") == [f"the race carousel opened on {plan['first']} ({plan['playable']} races)"],
               " | ".join(messages(log, "Maker") + messages(log, "Races")))
    no_warnings(flow, "the maker for an enemy-only race", log, allowed=[("Maker", refused)])


BAR_WIDTH, BAR_RUN = 5, 60   # a filled slot's rarity bar (its 5 px left border, Q101's look) and its least height at scale 1
_approved_bars = set()


def rarity_bars(path, colours=None):
    """The rarity bars a picture shows (colour, x, top, height): runs of one colour exactly BAR_WIDTH px wide (the pixels
    either side another colour) and at least BAR_RUN px tall; only those of `colours` when given."""
    image = Image.open(path).convert("RGB")
    width, height = image.size
    pixels = image.load()
    found = []
    for x in range(1, width - BAR_WIDTH):
        run, colour = 0, None
        for y in range(height + 1):
            c = pixels[x, y] if y < height else None
            inside = c is not None and pixels[x - 1, y] != c and pixels[x + BAR_WIDTH, y] != c \
                and all(pixels[x + i, y] == c for i in range(1, BAR_WIDTH))
            if inside and c == colour:
                run += 1
                continue
            if colour is not None and run >= BAR_RUN and (colours is None or colour in colours):
                found.append((colour, x, y - run, run))
            run, colour = (1, c) if inside else (0, None)
    return found


def approved_bars():
    """The rarities' bar colours as the approved captures show them (Chromium's, the dark theme at 1): the paper doll's
    filled slots (`doll-filled`: rare, epic, legendary; `doll-unknown`: common) and the inventory's rows, which wear the same
    bar (`inventory-armour`: uncommon); the dark runs among them (a tooltip's edge) left out."""
    if not _approved_bars:
        for name in ("doll-filled", "doll-unknown", "inventory-armour"):
            _approved_bars.update(colour for colour, *_ in rarity_bars(os.path.join(GOLDEN, f"game-screen-{name}-dark@1.png")) if max(colour) > 60)
    return _approved_bars


def slots_filled(flow, name, path, count):
    """The sheet's filled slots counted by their rarity bars in the approved colours: `count`, one above the other in the
    doll's left column (the primary hand, then the armour)."""
    if not os.path.isfile(path):
        return flow.check(f"{name}: {count} filled slot(s) by their rarity bars", False, f"no picture at {path}")
    colours = approved_bars()
    found = rarity_bars(path, colours)
    flow.check(f"{name}: the sheet shows {count} filled slot{'s' if count != 1 else ''}, each by its rarity bar in an approved colour "
               f"({', '.join('#%02x%02x%02x' % c for c in sorted(colours))}; the doll's and the inventory's captures)",
               len(found) == count and len({x for _, x, _, _ in found}) <= 1 and [y for _, _, y, _ in found] == sorted(y for _, _, y, _ in found),
               "; ".join(f"#{c[0]:02x}{c[1]:02x}{c[2]:02x} at {x},{y} ({n} px)" for c, x, y, n in found) or "none")


SWORD_HELD = "wearing models/humanoid/gear/sword on socket.hand.R"


def gear_runs(flow, p):
    """GM3 step 17's forge and equip (Docs/Game/Arms.md, "End to end" and "How it works", step 17), on a per-user folder
    of its own: a human hero made (its sheet's five slots empty: no rarity bar); in Dev Mode the inventory opened from
    the sheet's rail and its "+", the catalogue's first row (a longsword) forged ("<name> forged and added to your
    inventory (<id>)"), the catalogue closed (Escape) and the sword put in the primary hand by its row's button ("<name>
    equipped in Primary hand"), the inventory closed: the hero's figure holds the sword, the sheet shows one filled slot
    by its rarity bar in an approved colour; opened again outside Dev Mode: the sword still held, the slot still filled;
    in Dev Mode again the catalogue's Armor filter and its first row (full plate) forged and put on by its row's Armor
    button: two filled slots, the armour's below the sword's (its picture is step 21's)."""
    h = Heroes(flow, p, "gear-player")
    steps = name_steps("Gear Hero") + ['click=.races-strip-item[data-race="human"]', "click=#races-choose", "click=#maker-begin"]
    log = h.run("the gear's hero: made", ["--run", "new-character"] + do(*steps))
    given(flow, "the gear's hero: made", log, steps)
    session, _ = sessions(log)
    slot = session[0][len("a new character in "):] if session and session[0].startswith("a new character in ") else None
    flow.check("the gear's hero: made: a human hero in a new slot, its sheet shown (the log)",
               slot is not None and len(messages(log, "Hero")) == 1 and messages(log, "Hero")[0].startswith(f"{slot}: the hero is a human, ")
               and len(messages(log, "Sheet")) == 1 and messages(log, "Sheet")[0].startswith(f"{slot} shown: Gear Hero, human; "),
               " | ".join(session + messages(log, "Hero") + [m[:80] for m in messages(log, "Sheet")]))
    slots_filled(flow, "the gear's hero: made", h.capture_of("the gear's hero: made"), 0)
    no_warnings(flow, "the gear's hero: made", log)
    if slot is None:
        return

    # The longsword: forged in the catalogue, put in the hand from the inventory's row.
    name = "a longsword forged and equipped"
    steps = ["click=#inventory-open-button", "click=#item-add-button", 'click=[data-forge-type="longsword"]', "key=Escape",
             'click=.item-equip-button[data-item-id^="weapon-forged-longsword-"][data-equip-slot="primaryHand"]', "key=Escape"]
    h.settings(devMode=True)
    log = h.run(name, ["--run", "continue"] + do(*steps))
    given(flow, name, log, steps)
    forged = [re.match(r"^(.+) forged and added to your inventory \((weapon-forged-longsword-\S+)\)$", m) for m in messages(log, "Catalogue")]
    forged = [m for m in forged if m]
    sword = forged[0].group(1) if len(forged) == 1 else None
    flow.check(f"{name}: the inventory empty, the catalogue opened from its \"+\", one longsword forged into the pack (the log)",
               messages(log, "Inventory")[:1] == ["the inventory opened: 0 items, empty (filter all): No items owned yet.Use + to add one from the catalogue."]
               and len(messages(log, "Catalogue")) == 2 and messages(log, "Catalogue")[0].startswith("the item catalogue opened: ")
               and messages(log, "Catalogue")[0].endswith(" rows (filter all)") and sword is not None,
               " | ".join(messages(log, "Inventory")[:1] + messages(log, "Catalogue")))
    sheet = messages(log, "Sheet")
    flow.check(f"{name}: the sword put in the primary hand by its row's button (the log: \"{sword} equipped in Primary hand\")",
               sword is not None and len(sheet) == 2 and sheet[1].startswith(f"{sword} equipped in Primary hand: "), " | ".join(m[:90] for m in sheet))
    figures = [m for m in messages(log, "Figures") if m.startswith("#hero-view: ")]
    flow.check(f"{name}: the hero's figure holds the sword (the log: {SWORD_HELD})",
               bool(figures) and figures[-1].endswith(SWORD_HELD), " | ".join(m[-60:] for m in figures[-1:]))
    in_order(flow, name, log, "each step before what it set off", [
        "--do click #inventory-open-button", "the inventory opened", "--do click #item-add-button", "the item catalogue opened",
        '--do click [data-forge-type="longsword"]', "forged and added to your inventory", "--do key Escape",
        "--do click .item-equip-button", "equipped in Primary hand"])
    slots_filled(flow, name, h.capture_of(name), 1)
    no_warnings(flow, name, log)

    # Opened again outside Dev Mode: the sword still worn.
    name = "the gear's hero continued"
    h.settings(devMode=False)
    log = h.run(name, ["--run", "continue"])
    flow.check(f"{name}: the same hero opened, the sword still in its hand (the log: {SWORD_HELD})",
               messages(log, "Session") == [f"opened {slot}"]
               and any(m.startswith("#hero-view: ") and m.endswith(SWORD_HELD) for m in messages(log, "Figures")),
               " | ".join(messages(log, "Session") + [m[-60:] for m in messages(log, "Figures")[-1:]]))
    slots_filled(flow, name, h.capture_of(name), 1)
    no_warnings(flow, name, log)

    # An armour piece: the catalogue's Armor filter, its first row forged and put on.
    name = "an armour piece forged and equipped"
    steps = ["click=#inventory-open-button", "click=#item-add-button", 'click=[data-item-picker-filter="armor"]', 'click=[data-forge-type="full-plate"]',
             "key=Escape", 'click=.item-equip-button[data-item-id^="armor-forged-full-plate-"][data-equip-slot="armor"]', "key=Escape"]
    h.settings(devMode=True)
    log = h.run(name, ["--run", "continue"] + do(*steps))
    given(flow, name, log, steps)
    forged = [re.match(r"^(.+) forged and added to your inventory \((armor-forged-full-plate-\S+)\)$", m) for m in messages(log, "Catalogue")]
    forged = [m for m in forged if m]
    plate = forged[0].group(1) if len(forged) == 1 else None
    sheet = messages(log, "Sheet")
    flow.check(f"{name}: the inventory with the sword, one full plate forged and put on (the log: \"{plate} equipped in Armor\")",
               messages(log, "Inventory")[:1] == ["the inventory opened: 1 items, 1 rows (filter all)"] and plate is not None
               and len(sheet) == 2 and sheet[1].startswith(f"{plate} equipped in Armor: "),
               " | ".join(messages(log, "Inventory")[:1] + messages(log, "Catalogue")[1:] + [m[:90] for m in sheet[1:]]))
    slots_filled(flow, name, h.capture_of(name), 2)
    no_warnings(flow, name, log)


COINS = re.compile(r"(\d+) (Silver|Gold|Platinum)")
REFORGED_FOR = (360, 1800, 7200, 18000, 36000, 72000)   # what one changed part costs, by its rarity (Towns.md, GM6-20)


def silver(words):
    """A price or a purse as the game writes it ("98 Platinum · 39 Gold"), in silver; None without a coin in it."""
    coins = COINS.findall(words)
    return sum(int(count) * {"Silver": 1, "Gold": 100, "Platinum": 10000}[coin] for count, coin in coins) if coins else None


def town_visit(log, title):
    """A shop's lines in a run's log: what the purse held as the shop opened, in silver (None when the first line isn't
    that shop's), and what was said and done after."""
    said = messages(log, "Shops")
    opened = re.match(rf"^{title} in Nowhere: .+; the purse (.+)$", said[0]) if said else None
    return silver(opened.group(1)) if opened else None, said[1:]


def paid(message):
    """What a purchase took ("Tripwire purchased for 2 Gold · 50 Silver."), in silver; None for any other line."""
    price = re.match(r"^.+ purchased for (.+)\.$", message)
    return silver(price.group(1)) if price else None


def goods_kept(h, slot):
    """What the towns' shelves in a character's save hold that no two draws would give twice: the forged pieces' ids, which the
    file has as plain text (the hero's own are among them)."""
    with open(os.path.join(h.player, "saves", f"{slot}.dat"), "rb") as save:
        return sorted(set(re.findall(rb"(?:weapon|armor)-forged-[a-z0-9-]+", save.read())))


def room_seen(flow, p, name, log, room):
    """The painted room behind a shop's window (GM6 step C2), when the package has the rooms: loaded beside the frame, so
    asked only of a visit long enough for it."""
    if os.path.exists(os.path.join(p.game_folder, "packs", "rooms.pak")):
        seen = messages(log, "Rooms")
        flow.check(f"{name}: its room behind the window (the log)", len(seen) == 1 and re.match(rf"^behind the window: {room}-[a-z]+-(day|dusk|night)$", seen[0]) is not None, " | ".join(seen))


def town_runs(flow, p):
    """GM6 step D1's day in a town (Docs/Game/Towns.md, "How it works", step D1), on a per-user folder of its own. Without
    a map the shops open in Dev Mode only, in a town called Nowhere, so every run after the first is in Dev Mode. The goods
    are drawn, so what is bought is each shop's first ware; once drawn they are in the save. A human hero
    made; money typed into the sheet's purse, a longsword and a mace forged, the sword put in the hand, the mace made a
    favorite. The blacksmith's: a purchase; the favorite asked about, kept on "Cancel", sold on "Sell"; the worn sword laid on
    the anvil, its second part changed and paid for. A purchase at the tailor's and one in the general store. The
    Apothecary's: a potion and three ingredients bought, a recipe learnt, and the ingredients brewed by the recipe every
    hero knows. The potion drunk from the pack after some HP were lost. Opened again: the pack as it was left, and at the
    blacksmith's the same goods. A battle begun while a shop stood open: the shop
    has shut (the battle page's own button can be pressed). Opened once more: the hero is back in that battle, and no shop opens.
    At every shop's door the purse holds what the visits before left in it, to the silver: what is said to be paid is paid, and it is saved."""
    h = Heroes(flow, p, "town-player")
    name = "the town's hero: made"
    steps = name_steps("Town Hero") + ['click=.races-strip-item[data-race="human"]', "click=#races-choose", "click=#maker-begin"]
    log = h.run(name, ["--run", "new-character"] + do(*steps))
    given(flow, name, log, steps)
    session, _ = sessions(log)
    slot = session[0][len("a new character in "):] if session and session[0].startswith("a new character in ") else None
    if not flow.check(f"{name}: a hero in a new slot (the log)", slot is not None, " | ".join(session)):
        return
    h.settings(devMode=True)

    # Money and arms.
    name = "the town's hero: money and arms"
    steps = ["click=#currency-platinum", "key=Control+a", "type=99", "key=Tab", "click=#inventory-open-button", "click=#item-add-button",
             'click=[data-forge-type="longsword"]', "click=#item-catalogue-search", "type=mace", 'click=[data-forge-type="mace"]', "key=Escape",
             'click=.item-equip-button[data-item-id^="weapon-forged-longsword-"][data-equip-slot="primaryHand"]',
             'click=.item-favorite-button[data-favorite-item^="weapon-forged-mace-"]', "key=Escape"]
    log = h.run(name, ["--run", "continue"] + do(*steps))
    given(flow, name, log, steps)
    forged = [m.group(1) for m in (re.match(r"^(.+) forged and added to your inventory ", m) for m in messages(log, "Catalogue")) if m]
    flow.check(f"{name}: 99 Platinum set, a longsword and a mace forged, the sword in the hand, the mace a favorite (the log)",
               len(forged) == 2 and any(m.startswith("platinum set: ") for m in messages(log, "Sheet"))
               and any(m.startswith(f"{forged[0]} equipped in Primary hand: ") for m in messages(log, "Sheet"))
               and messages(log, "Inventory")[-1].startswith(f"{forged[1]} favorited."),
               " | ".join(messages(log, "Catalogue") + messages(log, "Inventory") + [m[:60] for m in messages(log, "Sheet")]))
    no_warnings(flow, name, log)
    if len(forged) != 2:
        return
    purse = silver("99 Platinum · 5 Gold")

    # The blacksmith's: a purchase, a sale that asks, a reforge.
    name = "the blacksmith"
    sell = 'click=[data-sell-item^="weapon-forged-mace-"]'
    steps = ["click=[data-buy-item]", "click=#shop-sell-mode", sell, "click=.game-dialog-cancel", sell, "click=.game-dialog-accept",
             "click=#shop-reforge-mode", "click=[data-reforge-slot]", 'click=[data-reforge-piece*="|weapon-forged-longsword-"]',
             'click=[data-reforge-part="1"]', "click=.reforge-option:not(.is-previewed) [data-reforge-choose]", "click=#reforge-button"]
    log = h.run(name, ["--run", "continue", "--run", "open-shop=blacksmith"] + do(*steps))
    given(flow, name, log, steps)
    held, said = town_visit(log, "Blacksmith")
    sold = re.match(r"^Sold 1 item for (.+)\.$", said[1]) if len(said) == 3 else None
    went = flow.check(f"{name}: a ware bought, the favorite sold, the worn sword reforged, and the money typed in the purse (the log)",
                      held == purse and sold is not None and paid(said[0]) is not None and said[2].startswith(f"{forged[0]} ") and " reforged" in said[2],
                      f"{held} | " + " | ".join(said))
    room_seen(flow, p, name, log, "armshall")
    in_order(flow, name, log, "the favorite kept on \"Cancel\", sold on \"Sell\"", ["--do click .game-dialog-cancel", "--do click .game-dialog-accept", "Sold 1 item for "])
    no_warnings(flow, name, log)
    if not went:
        return
    purse += silver(sold.group(1)) - paid(said[0])
    before_reforge = True
    goods = goods_kept(h, slot)
    flow.check(f"{name}: the goods of the smith and the tailor are in the save", len(goods) > 20, f"{len(goods)} forged pieces")

    for shop, title in (("tailor", "Tailor"), ("general", "General Store")):
        name = f"the {title.lower()}"
        steps = ["click=[data-buy-item]"]
        log = h.run(name, ["--run", "continue", "--run", f"open-shop={shop}"] + do(*steps))
        given(flow, name, log, steps)
        held, said = town_visit(log, title)
        bought = flow.check(f"{name}: its first ware bought (the log)", held is not None and len(said) == 1 and paid(said[0]) is not None, " | ".join(said))
        if before_reforge:
            flow.check(f"{name}: the purse as the blacksmith left it, less one part's price", held is not None and purse - held in REFORGED_FOR, f"{purse}, then {held}")
        else:
            flow.check(f"{name}: the purse as the last shop left it", held == purse, f"{purse}, then {held}")
        no_warnings(flow, name, log)
        if not bought:
            return
        purse, before_reforge = held - paid(said[0]), False

    # The Apothecary's: a potion, three ingredients, a recipe learnt, one known from the start brewed.
    name = "the apothecary"
    steps = ["click=[data-buy-item]", "click=#apothecary-ingredients-mode",
             *(f'click=[data-buy-item="ingredient-{herb}"]' for herb in ("meadowmint", "redcap-berry", "riverreed")),
             "click=#apothecary-recipes-mode", "click=[data-learn-recipe]", "click=#apothecary-brewing-mode",
             'click=[data-use-recipe="consumable-potion-of-lesser-health"]', "click=[data-cauldron-brew]"]
    log = h.run(name, ["--run", "continue", "--run", "open-apothecary"] + do(*steps))
    given(flow, name, log, steps)
    held, said = town_visit(log, "Apothecary")
    brewed = flow.check(f"{name}: a potion and three ingredients bought, a recipe learnt, a Potion of Lesser Health brewed (the log)",
                        len(said) == 7 and all(paid(m) is not None for m in said[:4]) and said[4].startswith("You learn to brew ")
                        and said[6] == "The cauldron bubbles: Potion of Lesser Health goes into your pack.", " | ".join(said))
    flow.check(f"{name}: the purse as the last shop left it", held == purse, f"{purse}, then {held}")
    room_seen(flow, p, name, log, "laboratory")
    no_warnings(flow, name, log)
    if not brewed:
        return
    purse = held - sum(paid(m) for m in said[:4])

    # A potion drunk; then a battle, and no shop.
    name = "a potion from the pack"
    steps = ["click=#hp-adjust", "type=20", 'click=.resource-adjust-button[data-resource="hp"][data-change="-1"]', "click=#inventory-open-button",
             'click=[data-item-filter="consumable"]', 'click=[data-use-item="consumable-potion-of-lesser-health"]']
    log = h.run(name, ["--run", "continue"] + do(*steps))
    given(flow, name, log, steps)
    pack = messages(log, "Inventory")
    flow.check(f"{name}: 20 HP lost, the potion drunk (the log: \"You drink Potion of Lesser Health: +… HP.\")",
               len(pack) == 2 and re.match(r"^You drink Potion of Lesser Health: \+\d+ HP\.$", pack[1]), " | ".join(pack))
    no_warnings(flow, name, log)

    # Opened again.
    name = "the town's hero continued"
    log = h.run(name, ["--run", "continue", "--run", "open-inventory", "--run", "open-shop=general"])
    kept = messages(log, "Inventory")
    held, _ = town_visit(log, "General Store")
    # Two forged and one of them sold, four purchases kept, three ingredients brewed into a potion, one potion drunk.
    flow.check(f"{name}: the same hero with five pieces in the pack (the log)",
               messages(log, "Session") == [f"opened {slot}"] and len(kept) == 1 and kept[0].startswith("the inventory opened: 5 items, "),
               " | ".join(messages(log, "Session") + kept))
    learnt = purse - held if held is not None else 0
    flow.check(f"{name}: the purse as the Apothecary left it, less the recipe's price (ten times a potion's)", learnt > 0 and learnt % 10 == 0, f"{purse}, then {held}")
    no_warnings(flow, name, log)

    name = "the blacksmith again"
    log = h.run(name, ["--run", "continue", "--run", "open-shop=blacksmith"])
    again, _ = town_visit(log, "Blacksmith")
    flow.check(f"{name}: the purse of the store (the log)", again is not None and again == held, f"{held}, then {again}")
    # (What was bought since is the hero's, and sold out on the shelf.)
    flow.check(f"{name}: the goods it had before, piece for piece (the save)", goods_kept(h, slot) == goods, f"{len(goods)} forged pieces, then {len(goods_kept(h, slot))}")
    no_warnings(flow, name, log)

    # (The shop's window lies over the setup's, so the keyboard begins the battle: Goblin is the list's fifth.)
    name = "a battle shuts the shop"
    steps = ["key=ArrowDown"] * 4 + ["key=Tab", "key=Tab", "key=Enter", "click=#combat-sheet-button", "click=#inventory-open-button"]
    log = h.run(name, ["--run", "continue", "--run", "open-shop=blacksmith", "--run", "open-battle-setup"] + do(*steps))
    given(flow, name, log, steps)
    fight = messages(log, "Battle")
    flow.check(f"{name}: a battle against a goblin begun from Dev Mode's test (the log)", fight[:1] == ["Town Hero against 1 × Goblin"], " | ".join(fight))
    no_warnings(flow, name, log)

    name = "the town's hero back in the battle"
    log = h.run(name, ["--run", "continue", "--run", "open-inventory", "--run", "open-shop=general"])
    kept, fight = messages(log, "Inventory"), messages(log, "Battle")
    flow.check(f"{name}: the battle gone on with, the pack as it was, and no shop open to a hero in it (the log)",
               fight[:1] == ["Town Hero is back in the battle"] and len(kept) == 1 and kept[0].startswith("the inventory opened: 5 items, ") and not messages(log, "Shops"),
               " | ".join(fight + kept + messages(log, "Shops")))
    no_warnings(flow, name, log)


def experience(words):
    """The EXP in what a battle's end says, "… 15 EXP earned. …"."""
    found = re.search(r"(\d+) EXP earned\.", words)
    return int(found.group(1)) if found else None


def pieces_in_the_pack(log):
    """How many items the inventory had when it was last opened in a run; None if it never was."""
    opened = [m for m in messages(log, "Inventory") if m.startswith("the inventory opened: ")]
    return int(opened[-1].split(": ")[1].split()[0]) if opened else None


def battle_runs(flow, p):
    """GM5's battles (Docs/Game/Combat.md, "How it works", steps C2 to C5), on a per-user folder of its own. A battle's course is
    drawn, so the hero's Strength, Dexterity and Speed are set so high in Dev Mode that chance has no say (at 900 a blow
    still misses one time in twenty): every blow hits and kills a goblin, the hero acts first, and running succeeds (100 %). A human hero made. Dev Mode's test
    against a goblin, begun from the sheet's Combat tool: "Speed up" switched on, one attack, the victory, its
    window's items kept, the sheet back. Opened again: the hero with the EXP, the money and the items won, and "Speed up"
    still on, so a second battle, against four goblins, needs no waiting: run from, the result's window closed, nothing won
    and nothing lost. A third, against two goblins: one felled and the game closed; opened again, the hero is back in the battle,
    fells the other, and has won against both."""
    h = Heroes(flow, p, "battle-player")
    name = "the battles' hero: made"
    steps = name_steps("Battle Hero") + ['click=.races-strip-item[data-race="human"]', "click=#races-choose", "click=#maker-begin"]
    log = h.run(name, ["--run", "new-character"] + do(*steps))
    given(flow, name, log, steps)
    # (The page small, so that all of the sheet is in the window: a click doesn't scroll. The keyboard chooses the enemy:
    # Goblin is the list's fifth.)
    h.settings(devMode=True, zoomLevel=-5)
    name = "a battle won"
    against = ["click=#combat-open-button"] + ["key=ArrowDown"] * 4
    steps = [step for stat in ("strength", "dexterity", "speed") for step in (f"click=#stat-{stat}", "key=Control+a", "type=99999", "key=Tab")] + against + [
        "click=#combat-start", "click=#battle-speed", 'click=[data-action="attack"]', "click=#combat-loot-keep", "click=#inventory-open-button"]
    log = h.run(name, ["--run", "continue"] + do(*steps))
    given(flow, name, log, steps)
    sheet, fight = messages(log, "Sheet"), [m for m in messages(log, "Battle") if " on the stage: " not in m]
    end, pack = fight[1] if len(fight) > 1 else "", pieces_in_the_pack(log)
    earned, found = experience(end), silver(end.split("earned.")[-1])
    flow.check(f"{name}: Strength, Dexterity and Speed set to 99999 (the log)", bool(sheet) and "; STR 99999 " in sheet[-1] and " DEX 99999 " in sheet[-1] and " SPD 99999 " in sheet[-1],
               sheet[-1][:160] if sheet else "")
    won = flow.check(f"{name}: a goblin met and felled with one blow, EXP and money for it (the log)",
                     fight[:1] == ["Battle Hero against 1 × Goblin"] and end.startswith("Victory — all enemies defeated. ")
                     and earned is not None and bool(found), " | ".join(fight))
    # (Its club and garb are left behind or not, each by chance.)
    flow.check(f"{name}: what the goblin left behind is in the pack, and nothing else (the log)",
               pack is not None and pack <= 2 and fight[2:] == ([f"{pack} items kept"] if pack else []), f"{pack} in the pack: " + " | ".join(fight[2:]))
    flow.check(f"{name}: both fighters' figures on the stage (the log)", len([m for m in messages(log, "Battle") if " on the stage: " in m]) == 2,
               " | ".join(messages(log, "Battle")))
    in_order(flow, name, log, "each step before what it set off, the sheet's tools usable again after the rewards", [
        "--do click #combat-open-button", "--do click #combat-start", "Battle Hero against 1 × Goblin", '--do click [data-action="attack"]', "Victory",
        "--do click #combat-loot-keep", "--do click #inventory-open-button", "the inventory opened: "])
    kept = json.load(open(os.path.join(h.player, "settings.json"), encoding="utf-8")).get("battleSpeed")
    flow.check(f"{name}: \"Speed up\" kept in settings.json", kept == "instant", str(kept))
    no_warnings(flow, name, log)
    if not won:
        return

    # Opened again; four goblins, and away.
    name = "a battle run from"
    steps = against + ["key=Tab", "key=Control+a", "type=4", "click=#combat-start", 'click=[data-action="run"]', "click=#combat-result-continue",
                       "click=#inventory-open-button"]
    log = h.run(name, ["--run", "continue"] + do(*steps))
    given(flow, name, log, steps)
    shown, fight = messages(log, "Sheet"), [m for m in messages(log, "Battle") if " on the stage: " not in m]
    flow.check(f"{name}: the hero as the won battle left it, with its {earned} EXP (the log)", bool(shown) and f"; level 1, EXP {earned}, " in shown[0], shown[0][:160] if shown else "")
    flow.check(f"{name}: four goblins met, the hero away (the log)",
               fight == ["Battle Hero against 4 × Goblin", "Escaped — you fled the battle (100% chance)."], " | ".join(fight))
    flow.check(f"{name}: the pack as the won battle left it (the log)", pieces_in_the_pack(log) == pack, f"{pack}, then {pieces_in_the_pack(log)}")
    no_warnings(flow, name, log)

    name = "the battles' hero continued"
    log = h.run(name, ["--run", "continue", "--run", "open-shop=general"])
    again = messages(log, "Sheet")
    held, _ = town_visit(log, "General Store")
    flow.check(f"{name}: the EXP and the money of the one battle won, nothing of the other (the log)",
               bool(again) and f"; level 1, EXP {earned}, " in again[0] and held == silver("5 Gold") + found, f"{held} | {again[0][:160] if again else ''}")
    no_warnings(flow, name, log)

    # The game closed in the middle of a battle, and opened again.
    name = "a battle left"
    steps = against + ["key=Tab", "key=Control+a", "type=2", "click=#combat-start", 'click=[data-action="attack"]']
    log = h.run(name, ["--run", "continue"] + do(*steps))
    given(flow, name, log, steps)
    fight = [m for m in messages(log, "Battle") if " on the stage: " not in m]
    flow.check(f"{name}: two goblins met, and no end of it (the log)", fight == ["Battle Hero against 2 × Goblin"], " | ".join(fight))
    no_warnings(flow, name, log)
    name = "a battle gone on with"
    steps = ['click=[data-action="attack"]', "click=#combat-loot-keep", "click=#inventory-open-button"]
    log = h.run(name, ["--run", "continue"] + do(*steps))
    given(flow, name, log, steps)
    fight = [m for m in messages(log, "Battle") if " on the stage: " not in m]
    end = fight[1] if len(fight) > 1 else ""
    flow.check(f"{name}: back in the battle, and with one blow more a victory over both (the log)",
               fight[:1] == ["Battle Hero is back in the battle"] and end.startswith("Victory — all enemies defeated. ") and (experience(end) or 0) > earned,
               " | ".join(fight))
    no_warnings(flow, name, log)
    battle_shown(flow, h)


def taken_from_the_catalogue(name, button):
    """Steps in the open catalogue: `name` searched, its row's button pressed."""
    return ["click=#item-catalogue-search", "key=Control+a", f"type={name}", f"click={button}"]


def used(item, on):
    """Steps of a battle: whoever it is for chosen on the stage, then the item from the picker."""
    return [f'click=.battle-actor[data-combat-target="{on}"]', "click=#combat-item-button", f'click=[data-combat-ability="{item}"]']


STAGE_GRASS = (132, 171, 95)


def iron_before_the_hero(path):
    """The share of a battle's picture before the feet of a hero who stands alone that is neither the stage's grass nor a
    shadow on it (both have more green than anything), as an open Spring Trap's jaws there; 0 without a stage."""
    image = Image.open(path).convert("RGB")
    pixels = image.load()
    grass = [(x, y) for y in range(image.height) for x in range(image.width) if near(pixels[x, y], STAGE_GRASS, 2)]
    if len(grass) < 10000:
        return 0
    left, right = min(x for x, _ in grass), max(x for x, _ in grass)
    top, bottom = min(y for _, y in grass), max(y for _, y in grass)
    patch = [pixels[x, y] for y in range(top + (bottom - top) * 38 // 100, top + (bottom - top) * 51 // 100)
             for x in range(left + (right - left) * 31 // 100, left + (right - left) * 37 // 100)]
    return sum(green <= max(red + 4, blue) for red, green, blue in patch) / len(patch)


def battle_shown(flow, h):
    """What a battle looks and sounds like (Docs/Game/Combat.md, "How it works", steps D1 to D5), in one that isn't sped up:
    the game's log says what is seen and heard the first time it is, and who falls or rises again (`[Stage]`). `h`'s hero,
    made weak but quick in Dev Mode, with a bow and items of its catalogue, against four wolves (their claws are the same
    each time; an enemy with a weapon comes with another one). First a trap laid, then Guard, and the picture. Then, the
    hero's save put back as it was before that battle, all of one: the hero drinks a Phoenix Tonic, lays a trap, throws a
    flask, shoots and waits; the first blow springs the trap, the tonic raises them once, a later blow fells them for good (so
    in each of 300 battles by the rules). Not here, since nothing in the game brings them yet: an element's status and a
    reaction (spells, GM7), the weather (GM4), a companion who falls and is raised (GM11)."""
    name = "a battle to be shown, made ready"
    h.settings(devMode=True, zoomLevel=-5, battleSpeed="normal", battlePace="fast")
    bow, trap, flask, tonic = "shortbow", "consumable-spring-trap", "consumable-toxic-vial", "consumable-phoenix-tonic"
    prepare = ["click=#inventory-open-button", "click=#item-add-button"] + taken_from_the_catalogue(bow, f'[data-forge-type="{bow}"]')
    for item, called in ((trap, "Spring Trap"), (trap, "Spring Trap"), (flask, "Toxic Vial"), (tonic, "Phoenix Tonic")):
        prepare += taken_from_the_catalogue(called, f'.available-spell-add[data-item-id="{item}"]')
    prepare += ["key=Escape", f'click=.item-equip-button[data-item-id^="weapon-forged-{bow}-"][data-equip-slot="primaryHand"]', "key=Escape"]
    for stat, value in (("strength", 1), ("dexterity", 1), ("vitality", 1), ("speed", 25)):
        prepare += [f"click=#stat-{stat}", "key=Control+a", f"type={value}", "key=Tab"]
    log = h.run(name, ["--run", "continue"] + do(*prepare))
    given(flow, name, log, prepare)
    no_warnings(flow, name, log)
    saves, ready = os.path.join(h.player, "saves"), os.path.join(h.data_home, "saves-made-ready")
    shutil.copytree(saves, ready)

    name = "a battle shown, its trap laid"
    # (The setup's first enemy is the Adult Wolf.)
    against = ["click=#combat-open-button", "key=Tab", "key=Control+a", "type=4", "click=#combat-start"]
    # The trap comes .38 s after the click and falls for .22 s, however long a frame takes: the hero takes Guard next, which is
    # shown only when the trap lies there, and the picture waits for its line in the log (opened; a click on a line does nothing).
    laid = ['click=[data-action="guard"]', "click=#battle-log-pin", "click=#battle-log-history .log-turn + .log-note + .log-note"]
    steps = against + used(trap, "player") + laid
    log = h.run(name, ["--run", "continue"] + do(*steps))
    given(flow, name, log, steps)
    no_warnings(flow, name, log)
    judged(flow, name, h.capture_of(name), "the stage's grass, and the open jaws on it before the hero's feet", lambda path: iron_before_the_hero(path) > .15,
           lambda: f"{iron_before_the_hero(h.capture_of(name)):.2f} of the patch")
    # (That battle isn't over: the hero would go on with it.)
    shutil.rmtree(saves)
    shutil.move(ready, saves)

    name = "a battle shown"
    steps = against + used(tonic, "player") + used(trap, "player") + used(flask, "enemy-1") + [
        'click=[data-action="attack"]', 'click=[data-action="end"]',
        # (The result's heading, which does nothing: the sounds of the end are played before the battle is left, however long a frame takes.)
        "click=#combat-result-title", "click=#combat-result-title", "click=#combat-result-continue", "click=#inventory-open-button"]
    log = h.run(name, ["--run", "continue"] + do(*steps))
    given(flow, name, log, steps)
    stage, fight = messages(log, "Stage"), [m for m in messages(log, "Battle") if " on the stage: " not in m]
    flow.check(f"{name}: four wolves met, the battle lost (the log)", fight == ["Battle Hero against 4 × Adult Wolf", "Defeat — your party has fallen."], " | ".join(fight))
    in_order(flow, name, log, "the trap waits, the flask flies and breaks, an arrow flies, the trap springs and catches", [
        f"[Stage] seen: {look}\n" for look in ("trap-spring", "flies-flask", "breaks", "flies-shot", "trap-spring-springs", "trap-spring-catches")])
    hero = [m for m in stage if m.endswith(": You")]
    flow.check(f"{name}: the hero raised once, then fallen, and lying there (the log)", hero == ["rises again: You", "falls: You"] and "seen: lies" in stage, " | ".join(hero))
    sounds = ["battle-begun", "potion-drunk", "trap-laid", "flask-broken", "bow-release", "trap-sprung", "fall", "defeat"]
    silent = [sound for sound in sounds if f"heard: {sound}" not in stage]
    flow.check(f"{name}: {len(sounds)} sounds of it heard (the log)", not silent, "not heard: " + ", ".join(silent) if silent else "")
    no_warnings(flow, name, log)


def rotation(flow, p):
    """Each program started until it has run RUNS times (the game has by now): at its 10th and 11th run `start` checks
    the logs kept."""
    for program, arguments in (("stat-fick", ["--capture", p.capture("game-again")]),
                               ("statventure-editor", ["--player-folder", p.player, "--capture", p.capture("editor-again")])):
        label = "game" if program == "stat-fick" else "editor"
        while p.count[program] < RUNS:
            p.start(f"{label} again ({p.count[program] + 1})", program, arguments)


def main(argv):
    work, archives, version = None, [], None
    i = 0
    while i < len(argv):
        if argv[i] == "--work":
            work = os.path.abspath(argv[i + 1])
            i += 2
        else:
            archives.append(os.path.abspath(argv[i]))
            i += 1
    names = [check_packages.ARCHIVE_NAME.match(os.path.basename(a)) for a in archives]
    if work is None or len(archives) != 2 or not all(names) or {n.group(1) for n in names} != {"stat-fick", "statventure-editor"} \
            or {n.group(3) for n in names} != {"linux.tar.gz"} or len({n.group(2) for n in names}) != 1:
        sys.exit("usage: end_to_end.py --work <folder> <stat-fick-<v>-linux.tar.gz> <statventure-editor-<v>-linux.tar.gz>")
    version = names[0].group(2)
    game_archive, editor_archive = sorted(archives, key=lambda a: "statventure-editor" in os.path.basename(a))
    flow = Flow(work, version)
    run_folder = os.path.join(work, "run")
    logs = os.path.join(run_folder, "build-logs")
    shutil.rmtree(run_folder, ignore_errors=True)
    os.makedirs(logs)
    started = time.monotonic()
    real_before = check_packages.real_folders()
    print(f"end to end: {os.path.basename(game_archive)} and {os.path.basename(editor_archive)}, in {run_folder}", flush=True)
    for archive in (game_archive, editor_archive):
        size = os.path.getsize(archive)
        flow.fact(f"{os.path.basename(archive)}: {size / 1048576:.1f} MB ({size} bytes)")

    # The programs unpacked as a player unpacks them.
    unpack(game_archive, os.path.join(run_folder, "game"))
    unpack(editor_archive, os.path.join(run_folder, "editor"))
    game = os.path.join(run_folder, "game", f"stat-fick-{version}")
    editor = os.path.join(run_folder, "editor", f"statventure-editor-{version}")
    if not flow.check(f"the archives unpacked: stat-fick-{version}/stat-fick and statventure-editor-{version}/statventure-editor",
                      os.path.isfile(os.path.join(game, "stat-fick")) and os.path.isfile(os.path.join(editor, "statventure-editor"))):
        return 1
    p = Programs(flow, run_folder, game, editor)

    # A game of another version: a copy of the unpacked game whose data library is built with another version (the
    # library's project as the publish builds it, -p:Version; the editor reads its version and never loads it).
    other = other_version(version)
    other_build = os.path.join(work, "other-build")
    built = dotnet(["build", "Game/Statventure.Game.Data/Statventure.Game.Data.csproj", "-c", "Release", f"-p:Version={other}",
                    "--artifacts-path", other_build, "-v", "quiet", "-nologo"], os.path.join(logs, "other-version.log"))
    other_game = os.path.join(run_folder, "other-game", f"stat-fick-{other}")
    shutil.copytree(game, other_game)
    other_library = os.path.join(other_build, "bin", "Statventure.Game.Data", "release", "Statventure.Game.Data.dll")
    if flow.check(f"the game of another version: the data library built as {other}", built == 0 and os.path.isfile(other_library)):
        shutil.copyfile(other_library, os.path.join(other_game, "Statventure.Game.Data.dll"))

    # The in-process parts, built from this tree with the packages' version (their own artifacts, the repo's builds
    # untouched): the editor's, so the editor and the unpacked game's library are of one version as a player's are; the
    # game's, so the program that makes the player's folder is the packages'.
    build = os.path.join(work, "build")
    version_property = [] if version == "dev" else [f"-p:Version={version}"]
    for project, what in (("Tests/Statventure.Tests", "the editor's"), ("Tests/Statventure.Game.Tests", "the game's")):
        built = dotnet(["build", project, "-c", "Debug", *version_property, "--artifacts-path", build, "-v", "quiet", "-nologo"],
                       os.path.join(logs, os.path.basename(project) + "-build.log"))
        flow.check(f"{what} in-process flow built with the version {version}", built == 0)

    # Each part in turn; one that stops (an exception of the flow's own) is a failure, and the rest still runs.
    for part, call in (("the game", lambda: game_runs(flow, p)), ("the editor", lambda: editor_runs(flow, p, other_game, other)),
                       ("the editor's mod", lambda: editor_mod(flow, p, build, logs)),
                       ("the player's runs", lambda: player_runs(flow, p, build, logs)),
                       ("the logs kept", lambda: rotation(flow, p)),
                       ("the new hero's flow", lambda: hero_runs(flow, p, build, logs)),
                       ("the forge and the equip", lambda: gear_runs(flow, p)),
                       ("a day in a town", lambda: town_runs(flow, p)),
                       ("the battles", lambda: battle_runs(flow, p))):
        try:
            call()
        except Exception as error:  # noqa: BLE001 (any of the flow's own problems is reported, not raised)
            flow.check(f"{part}: the flow went through", False, f"{type(error).__name__}: {error}")

    themes = {name: [m for m in messages(text, "Audio") if m.startswith("theme ")] for name, text in p.game_logs.items()}
    flow.check(f"no game run started a theme (no [Audio] theme line in its {len(themes)} logs; Q15)",
               len(themes) >= RUNS and not any(themes.values()), "; ".join(f"{n}: {t}" for n, t in themes.items() if t))
    flow.check("one commit in every log, crash file and the game's library", len(p.commits) == 1, ", ".join(sorted(p.commits)))
    flow.check("the player's real folders unchanged (this machine's game folder and the Documents folder's top level)",
               check_packages.real_folders() == real_before)
    for program in ("stat-fick", "statventure-editor"):
        for name in sorted(p.logs_of(program))[-1:]:
            first = open(os.path.join(p.logs, name), encoding="utf-8").readline().strip()
            flow.fact(f"the newest log {name}: {first}")
    flow.fact(f"commit {', '.join(sorted(p.commits))}; {flow.runs} program runs; captures in {p.captures}")
    failed = [name for name, ok in flow.results if not ok]
    print(f"end to end: {len(flow.results) - len(failed)} of {len(flow.results)} expectations held in "
          f"{time.monotonic() - started:.0f} s" + (f"; FAILED: {len(failed)}" if failed else "; ALL PASSED"), flush=True)
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
