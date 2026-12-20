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
    /// Named when the loop is written, so counters go in writing order.
    /// </summary>
    public string Counter { get; set; }

    /// <summary>
    /// The body once written: the names it declares, then the term each lane adds.
    /// Written once, since naming in it rewires the term.
    /// </summary>
    public (IList<string> Lines, string Term)? Body { get; set; }
}

/// <summary>
/// One lane of a sum fxc unrolled from a loop over a constant array, written back
/// as the loop: `float4 t0 = 0; for (int i = 0; i &lt; 8; i++) { t0 += ...; }`.
/// The input is the initial value (the addends outside the loop, or 0). The term
/// is the first iteration's operations over reads indexed by the counter. It is
/// not an input, so nothing outside the loop names a node of it.
/// </summary>
public class RerolledSumNode : HlslTreeNode
{
    public RerolledSumNode(HlslTreeNode initialValue, HlslTreeNode term, RerolledLoop loop)
    {
        AddInput(initialValue);
        Term = term;
        Loop = loop;
    }

    public HlslTreeNode InitialValue => Inputs[0];

    public HlslTreeNode Term { get; }

    public RerolledLoop Loop { get; }

    public override string ToString()
    {
        return $"reroll({InitialValue}, {Term} x {Loop.Count})";
    }
}
