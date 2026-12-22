namespace HlslDecompiler.Hlsl;

public class LengthOperation : Operation
{
    public LengthOperation(GroupNode node)
    {
        AddInput(node);
    }

    public GroupNode X => Inputs[0] as GroupNode;

    /// <summary>Recovered from an rsq's sqrt: a division by it not taken as normalize is an rsq too.</summary>
    public bool IsReciprocalRoot { get; init; }

    /// <summary>
    /// The sum a constant lane's square was folded into, `dot(v, v) + 1`, for a
    /// length read with that lane: a normalize of `float3(v, 1)` takes it, and
    /// any other reader goes back to the root of the sum, which costs no mov for
    /// the constant lane.
    /// </summary>
    public HlslTreeNode FoldedRadicand { get; init; }

    /// <summary>
    /// The length of a difference nothing else reads, written as distance(a, b).
    /// </summary>
    public bool IsDistance { get; set; }

    public override string Mnemonic => "length";
}
