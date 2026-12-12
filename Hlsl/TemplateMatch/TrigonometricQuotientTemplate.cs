namespace HlslDecompiler.Hlsl.TemplateMatch;

/// <summary>
/// Recovers the intrinsics fxc writes as a quotient: tan(x) is `sin(x) / cos(x)`
/// and tanh(x) is `(exp(x) - exp(-x)) / (exp(x) + exp(-x))`. Either may come as a
/// multiply by the reciprocal instead, `sin(x) * (1 / cos(x))` or rcp.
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
            MultiplyOperation multiply => (Reciprocated(multiply.Factor2) is HlslTreeNode divisor2
                    ? TryReduce(multiply.Factor1, divisor2) : null)
                ?? (Reciprocated(multiply.Factor1) is HlslTreeNode divisor1
                    ? TryReduce(multiply.Factor2, divisor1) : null),
            _ => null,
        };
    }

    /// <summary>x, if the node is rcp(x) or `1 / x`.</summary>
    private static HlslTreeNode Reciprocated(HlslTreeNode node)
    {
        return node switch
        {
            ReciprocalOperation reciprocal => reciprocal.Value,
            DivisionOperation { Dividend: ConstantNode { IntegerValue: null, Value: 1 } } division => division.Divisor,
            _ => null,
        };
    }

    private static HlslTreeNode TryReduce(HlslTreeNode dividend, HlslTreeNode divisor)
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
