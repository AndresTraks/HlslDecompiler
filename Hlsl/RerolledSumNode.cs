using System.Collections.Generic;

namespace HlslDecompiler.Hlsl;

/// <summary>
/// A loop fxc unrolled, rerolled: how many times it runs, and its counter.
/// </summary>
public class RerolledLoop
{
    public RerolledLoop(int count)
    {
        Count = count;
    }

    public int Count { get; }

    /// <summary>
    /// Where the counter starts: a kernel's taps run from -2, not from 0.
    /// </summary>
    public int Start { get; init; }

    /// <summary>
    /// The loop nested in this one, for a sum over a grid (a 3x3 kernel's rows
    /// and columns); null for one loop.
    /// </summary>
    public RerolledLoop Inner { get; init; }

    /// <summary>
    /// The uniform the loop runs up to, below Count, where fxc guarded each
    /// iteration; null for a loop of Count.
    /// </summary>
    public HlslTreeNode Bound { get; init; }

    /// <summary>
    /// Named when the loop is written, so counters go in writing order.
    /// </summary>
    public string Counter { get; set; }

    /// <summary>
    /// The body once written: the names it declares, then the term each variable
    /// adds. Written once, since naming in it rewires the terms.
    /// </summary>
    public (IList<string> Lines, IList<string> Terms)? Body { get; set; }
}

/// <summary>
/// One lane of a sum fxc unrolled from a loop over a constant array, written back
/// as the loop: `float4 t0 = 0; for (int i = 0; i &lt; 8; i++) { t0 += ...; }`.
/// The input is the initial value (the addends outside the loop, or 0). The term
/// is the first iteration's operations over reads indexed by the counter. It is
/// not an input, so nothing outside the loop names a node of it. The variables
/// named before the loop for what every iteration shares are inputs after the
/// initial value, so the loop is written after them.
/// </summary>
public class RerolledSumNode : HlslTreeNode
{
    public RerolledSumNode(HlslTreeNode initialValue, HlslTreeNode term, RerolledLoop loop,
        IEnumerable<HlslTreeNode> invariants)
    {
        AddInput(initialValue);
        foreach (HlslTreeNode invariant in invariants)
        {
            AddInput(invariant);
        }
        Term = term;
        Loop = loop;
    }

    public HlslTreeNode InitialValue => Inputs[0];

    public HlslTreeNode Term { get; }

    public RerolledLoop Loop { get; }

    /// <summary>
    /// The loop subtracts the term, `n -= ...`, as fxc's `-a - b - c`.
    /// </summary>
    public bool Subtracted { get; init; }

    /// <summary>
    /// The loop folds the term in with this intrinsic, `t0 = max(t0, ...)`, where
    /// fxc unrolled a max or min rather than a sum; "*" for a product, `t0 *= ...`;
    /// null for a sum.
    /// </summary>
    public string Fold { get; init; }

    public override string ToString()
    {
        return $"reroll({InitialValue}, {Term} x {Loop.Count})";
    }
}
