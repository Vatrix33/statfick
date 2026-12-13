using System.Numerics;
using Statventure.Game.Data.Actors;
using Statventure.Game.Screens.Sheet;
using Statventure.Game.Settings;
using Statventure.UI.Dom;

namespace Statventure.Game.Tests;

/// <summary>
/// The paper doll's filled slots (GM3 step 16, the user's compact slots, Q15) compared with Chromium: Ser Alrik (the played
/// human, <see cref="SheetHeroes.Played"/>) wearing gear in all five slots, with a two-handed weapon (the off hand
/// blocked), with a forged piece's tooltip open beside its slot (<c>.show-tip</c>, the old stylesheet's third way to show
/// it, placed as the pointer's entering places it), on the narrow page, and with ids the data doesn't know (Q11), in both
/// themes, the page scrolled to the doll. The slots' pictures are surfaces, masked as every view's box (GM2-P12); the
/// portrait's too. Chromium's references are captured inside a headless compositor whose pointer rests 1200 device px down
/// and right of the page's corner (<see cref="HeroScreenFixturesTests"/>: at 1.65 the page's 727 px, at 1 below every
/// fixture): each page is scrolled so that it rests where nothing lights (a slot's label, the gap between the right-hand
/// slots); the open tooltip, which covers that point at every scroll that shows it, takes no pointer in its fixture
/// (<see cref="ShowTip"/>), so the pointer rests on the slot's label under it (the slot not hovered, as <c>.show-tip</c>
/// shows the tooltip without the pointer).
/// </summary>
sealed class DollScreenFixtures : IGameScreenFixtures
{
    const int Width = 1440, Height = 960, Narrow = 820, NarrowHeight = 1000;

    /// <summary>
    /// The empty slots' rounded dashed borders, which Blink dashes as one path around the box and the engine side by side:
    /// masked, their borders alone, in GM2's three fixtures of the empty doll until the engine's step 24 (the user's Q111;
    /// <c>Docs/Engine-Plan.md</c>, "Rounded dashed borders dashed side by side").
    /// </summary>
    public const string EmptySlotBorders = ".equipment-slot-empty-button" + GameScreenFixtures.BorderOnly;

    /// <summary>
    /// The page's horizontal scrollbar, under whose transparent track the engine paints the page where Chromium shows the
    /// document's background: masked, its strip alone, in the narrow doll's fixtures until the engine's step 24 (the user's
    /// Q120; <c>Docs/Engine-Plan.md</c>, "The page's contents paint under its scrollbars").
    /// </summary>
    public const string PageBarStrip = GameScreenFixtures.PageHorizontalBar;

    /// <summary>A rare longsword with a rune and an empty slot (Hearthforge's main part).</summary>
    public const string Longsword = "weapon-forged-longsword-30-hfmoo-elbir-hmpin-s2pre";

    /// <summary>An epic kite shield.</summary>
    public const string KiteShield = "armor-forged-kite-shield-30-dwvul-rtste-hfsha-s1";

    /// <summary>A rare full plate, every part Roundtable's.</summary>
    public const string FullPlate = "armor-forged-full-plate-30-rtmoo-rtsca-rtiro-s1";

    /// <summary>A rare greatsword (two-handed).</summary>
    public const string Greatsword = "weapon-forged-greatsword-30-olbla-hfman-oldri-s1";

    /// <summary>An epic artifact with a long description (three lines and more).</summary>
    public const string Bell = "artifact-wardens-bell-artifact";

    /// <summary>A legendary artifact.</summary>
    public const string Plume = "artifact-phoenix-plume-artifact";

    /// <summary>Every slot filled.</summary>
    public static ActorGear Full { get; } = Gear(new ActorEquipment { PrimaryHand = Longsword, OffHand = KiteShield, Armor = FullPlate, Artifact1 = Bell, Artifact2 = Plume });

    /// <summary>A two-handed weapon (its id in both hands), the armour and one artifact.</summary>
    public static ActorGear TwoHanded { get; } = Gear(new ActorEquipment { PrimaryHand = Greatsword, OffHand = Greatsword, Armor = FullPlate, Artifact1 = Plume });

    /// <summary>Ids the data doesn't know in three slots (a mod switched off, Q11), the longsword and an artifact known.</summary>
    public static ActorGear Unknown { get; } = Gear(new ActorEquipment
    {
        PrimaryHand = Longsword, OffHand = "armor-tower-of-dawn-shield", Armor = "armor-starweave-robe-armor", Artifact1 = "artifact-lantern-of-ages-artifact", Artifact2 = Plume,
    });

    /// <summary>The gear wearing <paramref name="equipment"/>, each worn id carried once (a two-handed weapon's once).</summary>
    public static ActorGear Gear(ActorEquipment equipment) =>
        new() { Items = [.. Data.Actors.EquipmentSlots.All.Select(slot => equipment[slot]).OfType<string>().Distinct()], Equipment = equipment };

    /// <summary>Ser Alrik wearing <paramref name="gear"/>, opened.</summary>
    public static string OpenWearing(ScreensHarness s, ActorGear gear) =>
        SheetHeroes.Open(s, "Ser Alrik", SheetHeroes.Played(SheetHeroes.Context(s.H), "human") with { Gear = gear }, SheetHeroes.Look("human"));

    public IEnumerable<GameScreenFixture> Fixtures
    {
        get
        {
            foreach (var theme in new[] { GameTheme.Dark, GameTheme.Light })
            {
                var t = theme.ToString().ToLowerInvariant();
                yield return Doll($"doll-filled-{t}", Width, Height, theme, Full, 870);
                yield return Doll($"doll-two-handed-{t}", Width, Height, theme, TwoHanded, 870);
                yield return Doll($"doll-tooltip-{t}", Width, Height, theme, Full, 870, then: s => ShowTip(s, EquipmentSlot.PrimaryHand));
                // The doll whole, the gap below it under the page's horizontal bar (the hidden tooltips overflow the page,
                // in Chromium too), where the engine paints the slots' shadows that Chromium clips: the bar's strip masked
                // until the engine's step 24 (Q120, PageBarStrip).
                yield return Doll($"doll-narrow-{t}", Narrow, NarrowHeight, theme, Full, 1198, pageBar: true);
                yield return Doll($"doll-unknown-{t}", Width, Height, theme, Unknown, 870);
            }
        }
    }

    /// <summary>
    /// A slot's tooltip shown (<c>.show-tip</c>) and placed beside it, as the pointer entering the slot places it; taking no
    /// pointer (its style says so), so the compositor's resting pointer, which it covers at every scroll that shows it,
    /// falls through to what lies under it.
    /// </summary>
    public static void ShowTip(ScreensHarness s, EquipmentSlot slot)
    {
        var control = s.Q($"[data-unequip-slot=\"{Data.Actors.EquipmentSlots.Key(slot)}\"]");
        control.AddClass("show-tip");
        s.H.Frame();
        DollSlots.PlaceTooltip(control);
        control.Descendants().Single(e => e.HasClass("forged-tooltip")).SetStyle("pointer-events", "none");
    }

    static GameScreenFixture Doll(string name, int width, int height, GameTheme theme, ActorGear gear, float scroll, Action<ScreensHarness>? then = null, bool pageBar = false) =>
        new(name, width, height, theme, Masks: pageBar ? [SheetScreenFixtures.SealMask, PageBarStrip] : [SheetScreenFixtures.SealMask], Setup: h =>
        {
            var s = new ScreensHarness(h);
            h.Frame();
            OpenWearing(s, gear);
            h.Frame();
            h.Move(new Vector2(2, 2));
            s.Document.Root.ScrollTo(0, scroll, ScrollMode.Instant);
            h.Frame();
            then?.Invoke(s);
            h.Frame();
        });
}
