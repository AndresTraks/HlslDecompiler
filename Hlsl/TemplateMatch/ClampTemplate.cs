namespace HlslDecompiler.Hlsl.TemplateMatch;

/// <summary>
/// min(max(x, low), high) as clamp.
/// </summary>
public class ClampTemplate : NodeTemplate<MinimumOperation>
{
    public override bool Match(HlslTreeNode node)
    {
        return node is MinimumOperation minimum && GetMaximum(minimum) != null;
    }

    public override HlslTreeNode Reduce(MinimumOperation node)
    {
        MaximumOperation maximum = GetMaximum(node);
        HlslTreeNode high = ReferenceEquals(node.Value1, maximum) ? node.Value2 : node.Value1;
        // [0, 1] is saturate; SM2/3 vertex shaders lack the modifier and use max/min.
        if (ConstantMatcher.IsOne(high))
        {
            if (ConstantMatcher.IsZero(maximum.Value2))
            {
                return new SaturateOperation(maximum.Value1);
            }
            if (ConstantMatcher.IsZero(maximum.Value1))
            {
                return new SaturateOperation(maximum.Value2);
            }
        }
        return new ClampOperation(maximum.Value1, maximum.Value2, high, node.IsUnsigned);
    }

    // Of the same signedness: umin(imax(x, a), b) is no clamp. Of two maxima, not
    // one of maxima, which reads as the high bound: `clamp(v, mn, max(max(a, b),
    // max(c, d)))`, not `clamp(max(a, b), max(c, d), max(v, mn))`.
    private static MaximumOperation GetMaximum(MinimumOperation minimum)
    {
        MaximumOperation maximum = minimum.Value1 as MaximumOperation ?? minimum.Value2 as MaximumOperation;
        if (minimum.Value1 is MaximumOperation first && minimum.Value2 is MaximumOperation second
            && IsMaximumOfMaxima(first) && !IsMaximumOfMaxima(second)
            && second.IsUnsigned == minimum.IsUnsigned)
        {
            maximum = second;
        }
        // The larger of two lanes of one value (`min(max(q.x, q.y), 0)` of a box's
        // distance) is no value held between bounds.
        if (maximum != null && maximum.Value1 is not ConstantNode && maximum.Value2 is not ConstantNode
            && HlslTreeNode.IsSameInstruction(maximum.Value1, maximum.Value2)
            && maximum.Value1.SourceComponent != maximum.Value2.SourceComponent)
        {
            return null;
        }
        return maximum?.IsUnsigned == minimum.IsUnsigned ? maximum : null;
    }

    private static bool IsMaximumOfMaxima(MaximumOperation maximum)
    {
        return maximum.Value1 is MaximumOperation && maximum.Value2 is MaximumOperation;
    }
}
