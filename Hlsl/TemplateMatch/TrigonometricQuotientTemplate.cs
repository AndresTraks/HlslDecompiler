namespace HlslDecompiler.Hlsl.TemplateMatch;

/// <summary>
/// Recovers the intrinsics fxc writes as a quotient: tan(x) is `sin(x) / cos(x)`
/// and tanh(x) is `(exp(x) - exp(-x)) / (exp(x) + exp(-x))`. Either may come as a
/// multiply by the reciprocal instead, `sin(x) * (1 / cos(x))` or rcp.
/// At partial precision the casts between the steps go and one stays on the
/// result, so fxc computes it at partial precision again.
/// </summary>
public class TrigonometricQuotientTemplate : INodeTemplate
{
    public bool Match(HlslTreeNode node)
    {
        return TryReduce(node) != null;
    }

    public HlslTreeNode Reduce(HlslTreeNode node)
    {
        return TryReduce(node);
    }

    private static HlslTreeNode TryReduce(HlslTreeNode node)
    {
        return node switch
        {
            DivisionOperation division => TryReduce(division.Dividend, division.Divisor),
            MultiplyOperation multiply => TryReduceProduct(multiply.Factor1, multiply.Factor2)
                ?? TryReduceProduct(multiply.Factor2, multiply.Factor1),
            _ => null,
        };
    }

    private static HlslTreeNode TryReduceProduct(HlslTreeNode dividend, HlslTreeNode reciprocal)
    {
        bool half = false;
        return Reciprocated(reciprocal, ref half) is HlslTreeNode divisor
            ? TryReduce(dividend, divisor, half)
            : null;
    }

    /// <summary>x, if the node is rcp(x) or `1 / x`.</summary>
    private static HlslTreeNode Reciprocated(HlslTreeNode node, ref bool half)
    {
        return WithoutHalfCast(node, ref half) switch
        {
            ReciprocalOperation reciprocal => reciprocal.Value,
            DivisionOperation { Dividend: ConstantNode { IntegerValue: null, Value: 1 } } division => division.Divisor,
            _ => null,
        };
    }

    private static HlslTreeNode WithoutHalfCast(HlslTreeNode node, ref bool half)
    {
        if (node is ConvertOperation { TargetType: "half" } cast)
        {
            half = true;
            return cast.Value;
        }
        return node;
    }

    private static HlslTreeNode TryReduce(HlslTreeNode dividend, HlslTreeNode divisor, bool half = false)
    {
        HlslTreeNode reduced = TryReduceUncast(WithoutHalfCast(dividend, ref half), WithoutHalfCast(divisor, ref half));
        return half && reduced != null ? new ConvertOperation(reduced, "half") : reduced;
    }

    private static HlslTreeNode TryReduceUncast(HlslTreeNode dividend, HlslTreeNode divisor)
    {
        if (dividend is SineOperation sine && divisor is CosineOperation cosine
            && NodeGrouper.AreNodesEquivalent(sine.Value, cosine.Value))
        {
            return new TangentOperation(sine.Value);
        }
        if (HyperbolicTemplate.TryGetExponentials(dividend, subtracted: true) is HlslTreeNode difference
            && HyperbolicTemplate.TryGetExponentials(divisor, subtracted: false) is HlslTreeNode sum
            && NodeGrouper.AreNodesEquivalent(difference, sum))
        {
            return new HyperbolicTangentOperation(difference);
        }
        return null;
    }
}
