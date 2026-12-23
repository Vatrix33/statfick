namespace Statventure.Animation;

/// <summary>
/// The part of a skeleton a stack layer plays on (GM5 step B1; Docs/Animation.md, "Bone masks"): the bones named and
/// everything under each (a shoulder: its arm, hand, fingers and the hand's socket). A layer with a mask
/// (<see cref="StackLayer.Mask"/>) leaves every other node exactly as the layers below give it, whatever its clips key
/// there. A bone the skeleton lacks is left out, as a clip's track for it is: a machine serves every body of its family.
/// </summary>
public sealed class BoneMask
{
    readonly bool[] _covered;

    public BoneMask(Skeleton skeleton, IReadOnlyList<string> bones)
    {
        Bones = bones;
        _covered = new bool[skeleton.Count];
        foreach (var bone in bones)
            if (skeleton.Find(bone) is var node && node >= 0)
                Cover(skeleton, node);
    }

    /// <summary>The bones named, each the top of a part.</summary>
    public IReadOnlyList<string> Bones { get; }

    /// <summary>Whether the layer plays on this node of the skeleton.</summary>
    public bool Covers(int node) => _covered[node];

    void Cover(Skeleton skeleton, int node)
    {
        if (_covered[node])
            return;
        _covered[node] = true;
        foreach (var child in skeleton[node].Children)
            Cover(skeleton, child);
    }
}
