namespace Statventure.Game.Data.Battles;

// Who is called what (GM5-133): the one place where somebody joins a battle, and gets a number beside others of the same name.
public sealed partial class Battle
{
    /// <summary>
    /// <paramref name="fighter"/> comes in, last in the order. Everybody of one name on either side has a number, in the order they came: alone
    /// "Grey Wolf"; as a second one comes, the first is "Grey Wolf 1" from then on and the new one "Grey Wolf 2". Nobody's number
    /// ever changes, and the fallen keep theirs, so none comes twice. A hero's or companion's name is the player's: it stays, and counts for nobody.
    /// </summary>
    void Join(Fighter fighter)
    {
        // (A fighter may have been in another battle.)
        fighter.Number = null;
        if (!fighter.IsHero)
        {
            var others = _fighters.Where(other => !other.IsHero && other.PlainName == fighter.PlainName).ToList();
            if (others is [var first])
                first.Number = 1;
            if (others.Count > 0)
                fighter.Number = others.Count + 1;
        }
        _fighters.Add(fighter);
    }
}
