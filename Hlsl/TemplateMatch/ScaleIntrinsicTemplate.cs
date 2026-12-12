namespace HlslDecompiler.Hlsl.TemplateMatch;

/// <summary>
/// Recovers the intrinsics fxc writes as one multiply by a constant of its own:
/// `x * 57.2957802` is degrees(x), `x * 0.0174532924` is radians(x) and
/// `log2(x) * 0.301030010` is log10(x). The constants are fxc's float roundings
/// of 180 / pi, pi / 180 and log10(2), so a recompile gives the same multiply.
/// </summary>
public class ScaleIntrinsicTemplate : NodeTemplate<MultiplyOperation>
{
    private const float DegreesPerRadian = 57.2957802f;
    private const float RadiansPerDegree = 0.0174532924f;
    private const float Log10OfTwo = 0.301030010f;

    public override bool Match(HlslTreeNode node)
    {
        return node is MultiplyOperation multiply && TryReduce(multiply) != null;
    }

    public override HlslTreeNode Reduce(MultiplyOperation node)
    {
        return TryReduce(node);
    }

    private static HlslTreeNode TryReduce(MultiplyOperation multiply)
    {
        return TryReduce(multiply.Factor1, multiply.Factor2)
            ?? TryReduce(multiply.Factor2, multiply.Factor1);
    }

    private static HlslTreeNode TryReduce(HlslTreeNode scale, HlslTreeNode value)
    {
        // An integer multiply is not a unit conversion, and a constant value is
        // folded by fxc before it gets here.
        if (scale is not ConstantNode { IntegerValue: null } constant || value is ConstantNode)
        {
            return null;
        }
        return constant.Value switch
        {
            DegreesPerRadian => new DegreesOperation(value),
            RadiansPerDegree => new RadiansOperation(value),
            Log10OfTwo when value is LogOperation log => new Log10Operation(log.Value),
            Log10OfTwo when value is MultiplyOperation multiply => TryReduceScaledLog(multiply),
            _ => null,
        };
    }

    /// <summary>
    /// fxc moves the scale out past a factor, so `log10(x) * y` reaches here as
    /// `0.301030010 * (log2(x) * y)`.
    /// </summary>
    private static MultiplyOperation TryReduceScaledLog(MultiplyOperation multiply)
    {
        if (multiply.Factor1 is LogOperation log1)
        {
            return new MultiplyOperation(new Log10Operation(log1.Value), multiply.Factor2);
        }
        if (multiply.Factor2 is LogOperation log2)
        {
            return new MultiplyOperation(multiply.Factor1, new Log10Operation(log2.Value));
        }
        return null;
    }
}
