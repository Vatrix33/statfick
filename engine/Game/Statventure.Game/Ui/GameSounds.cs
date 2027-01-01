using Statventure.Audio;
using Statventure.Core;
using Statventure.Game.Sounds;
using Statventure.UI.Dom;

namespace Statventure.Game.Ui;

/// <summary>
/// The interface sounds by name (GM1-11, Q13; Docs/Game/Foundation.md, "The sounds", Wiring), one per action: every sound
/// asked for while the document handles one action (an input event's dispatch, the tasks and microtasks it runs, until
/// the event loop's next task) is held, and when the action ends the one that says most is played: one of the hero's
/// seven (GM2's, <see cref="SoundNames.Hero"/>; GM2-P17, Docs/Game/Hero.md, "How it works", step 12) or the gear's five
/// (GM3's, <see cref="SoundNames.Gear"/>; Docs/Game/Arms.md, "How it works", step 17) or the towns' eight (GM6's,
/// <see cref="SoundNames.Towns"/>; Docs/Game/Towns.md, "How it works", step C7), else an event sound
/// (<c>game-saved</c>, <c>game-opened</c>, <c>game-deleted</c>, <c>ui-refused</c>), else a window opening, else one
/// closing, else a switch changed, else a press; of equal weight the first asked. So a click that opens a window sounds
/// only <c>ui-open</c>, Cancel only <c>ui-close</c>, a confirmed Delete only <c>game-deleted</c>, a "+" spending a point
/// only <c>point-spent</c>, "Begin as …" only <c>hero-confirmed</c>. A new input event ends the
/// action before it. The sounds go through the effects bus at their patches' own level (dry); a name with no patch in
/// the data is logged once and skipped. No music is ever started here (Q15).
/// </summary>
sealed class GameSounds(UiDocument document, SoundEffects? effects)
{
    readonly List<string> _asked = [];
    readonly HashSet<string> _missing = new(StringComparer.Ordinal);
    int _flush;

    /// <summary>A sound was played (its name), after the action's sounds were weighed; with or without a sound device.</summary>
    public event Action<string>? Played;

    /// <summary>How much a sound says: the one of an action that says most is played.</summary>
    public static int Weight(string name) => name switch
    {
        SoundNames.RaceChosen or SoundNames.MakerChoice or SoundNames.MakerRandom or SoundNames.PointSpent or SoundNames.LevelUp
            or SoundNames.Respec or SoundNames.HeroConfirmed => 5,
        SoundNames.WeaponEquipped or SoundNames.ArmorEquipped or SoundNames.ArtifactEquipped or SoundNames.ItemUnequipped or SoundNames.ItemForged => 5,
        SoundNames.Coins or SoundNames.PieceLaid or SoundNames.IngredientAdded or SoundNames.PotionBrewed or SoundNames.ShopDoor
            or SoundNames.ItemSold or SoundNames.RecipeLearnt or SoundNames.PotionUncorked => 5,
        SoundNames.Saved or SoundNames.Opened or SoundNames.Deleted or SoundNames.Refused => 4,
        SoundNames.Open => 3,
        SoundNames.Close => 2,
        SoundNames.Toggle => 1,
        _ => 0,
    };

    /// <summary>Asks for <paramref name="name"/> in the action going on (one begins if none is).</summary>
    public void Ask(string name)
    {
        _asked.Add(name);
        if (_flush == 0)
            _flush = document.SetTimeout(EndAction);
    }

    /// <summary>A new action begins (an input event reaches the document): the one before it ends now.</summary>
    public void BeginAction()
    {
        if (_asked.Count > 0)
            EndAction();
    }

    /// <summary>The action ended: the sound of it that says most plays.</summary>
    public void EndAction()
    {
        if (_flush != 0)
            document.ClearTimeout(_flush);
        _flush = 0;
        if (_asked.Count == 0)
            return;
        var chosen = _asked[0];
        foreach (var name in _asked)
            if (Weight(name) > Weight(chosen))
                chosen = name;
        _asked.Clear();
        Play(chosen);
    }

    /// <summary>
    /// Plays <paramref name="name"/> now, outside the action going on, <paramref name="volume"/> times as loud as its patch:
    /// what happens on the stage (GM5 step D5) isn't what the player did.
    /// </summary>
    public void Play(string name, double volume = 1)
    {
        if (_missing.Contains(name))
            return;
        if (effects is not null)
        {
            try
            {
                effects.Play(name, volume);
            }
            catch (ArgumentException)
            {
                // No patch of that name in the data (SoundEffects registers every audio/effects/<name> at the start).
                _missing.Add(name);
                Log.Warning("Ui", $"sound {name}: no patch at {SoundNames.PatchPath(name)} in the data, skipped");
                return;
            }
            catch (InvalidOperationException problem)
            {
                // A mod made it a held one, which nothing here would end.
                _missing.Add(name);
                Log.Warning("Ui", $"sound {name}: {problem.Message}, skipped");
                return;
            }
        }
        Played?.Invoke(name);
    }
}
