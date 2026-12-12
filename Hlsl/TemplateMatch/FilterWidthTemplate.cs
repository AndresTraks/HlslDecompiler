using System.Linq;

namespace HlslDecompiler.Hlsl.TemplateMatch;

/// <summary>
/// Recovers fwidth(x) from `abs(ddx(x)) + abs(ddy(x))`, in either order. Shader
/// model 5 compiles fwidth's derivatives as coarse ones, as it does ddx's, so a
/// coarse pair is fwidth too; a fine pair is not, and stays as written. Not
/// where the derivatives are read besides: fxc does not merge a derivative with
/// another of the same value, so fwidth(x) beside ddx(x) costs it the
/// derivative twice and the moves to pack them.
/// </summary>
public class FilterWidthTemplate : NodeTemplate<AddOperation>
{
    public override bool Match(HlslTreeNode node)
    {
        return node is AddOperation add && TryGetValue(add) != null;
    }

    public override HlslTreeNode Reduce(AddOperation node)
    {
        return new FilterWidthOperation(TryGetValue(node));
    }

    private static HlslTreeNode TryGetValue(AddOperation add)
    {
        return TryGetValue(add.Addend1, add.Addend2) ?? TryGetValue(add.Addend2, add.Addend1);
    }

    // Read only on the way to this sum. A reader list can still hold a node a
    // template replaced, which only makes this refuse.
    private static bool IsReadOnlyBy(HlslTreeNode node, HlslTreeNode reader)
    {
        return node.Outputs.All(output => ReferenceEquals(output, reader));
    }

    private static HlslTreeNode TryGetValue(HlslTreeNode horizontal, HlslTreeNode vertical)
    {
        return horizontal is AbsoluteOperation { Value: PartialDerivativeXOperation x }
            && vertical is AbsoluteOperation { Value: PartialDerivativeYOperation y }
            && x.Precision == y.Precision
            && x.Precision != DerivativePrecision.Fine
            && IsReadOnlyBy(x, horizontal) && IsReadOnlyBy(y, vertical)
            && NodeGrouper.AreNodesEquivalent(x.Value, y.Value)
            ? x.Value
            : null;
    }
}
