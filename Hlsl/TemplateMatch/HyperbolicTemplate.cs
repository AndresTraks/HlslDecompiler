namespace HlslDecompiler.Hlsl.TemplateMatch;

/// <summary>
/// Recovers sinh(x) from `(exp(x) - exp(-x)) * 0.5` and cosh(x) from
/// `(exp(x) + exp(-x)) * 0.5`, the definitions fxc compiles them to. fxc moves
/// the half about a product, so `y * sinh(x)` can also arrive as
/// `(0.5 * y) * (exp(x) - exp(-x))` or `0.5 * (y * (exp(x) - exp(-x)))`, and
/// that last one as the multiply of a mad.
/// </summary>
public class HyperbolicTemplate : INodeTemplate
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
        if (node is MultiplyOperation multiply)
        {
            return TryReduceProduct(multiply.Factor1, multiply.Factor2);
        }
        if (node is MultiplyAddOperation multiplyAdd
            && TryReduceProduct(multiplyAdd.Factor1, multiplyAdd.Factor2) is HlslTreeNode product)
        {
            return product is MultiplyOperation scaled
                ? new MultiplyAddOperation(scaled.Factor1, scaled.Factor2, multiplyAdd.Addend)
                : new AddOperation(product, multiplyAdd.Addend);
        }
        return null;
    }

    private static HlslTreeNode TryReduceProduct(HlslTreeNode factor1, HlslTreeNode factor2)
    {
        if (IsHalf(factor1) || IsHalf(factor2))
        {
            HlslTreeNode other = IsHalf(factor1) ? factor2 : factor1;
            return TryReduceHalved(other)
                ?? (other is MultiplyOperation product
                    ? TryReduceBeside(product.Factor1, product.Factor2) ?? TryReduceBeside(product.Factor2, product.Factor1)
                    : null);
        }
        return TryReduceScaled(factor1, factor2) ?? TryReduceScaled(factor2, factor1);
    }

    /// <summary>`(0.5 * y) * combined` as `y * hyperbolic`.</summary>
    private static HlslTreeNode TryReduceScaled(HlslTreeNode halved, HlslTreeNode combined)
    {
        if (halved is not MultiplyOperation multiply)
        {
            return null;
        }
        if (IsHalf(multiply.Factor1))
        {
            return TryReduceBeside(multiply.Factor2, combined);
        }
        return IsHalf(multiply.Factor2) ? TryReduceBeside(multiply.Factor1, combined) : null;
    }

    /// <summary>`y * combined`, the half already taken, as `y * hyperbolic`.</summary>
    private static HlslTreeNode TryReduceBeside(HlslTreeNode factor, HlslTreeNode combined)
    {
        return TryReduceHalved(combined) is HlslTreeNode hyperbolic
            ? new MultiplyOperation(factor, hyperbolic)
            : null;
    }

    /// <summary>The sum or difference of exponentials whose half was taken.</summary>
    private static HlslTreeNode TryReduceHalved(HlslTreeNode combined)
    {
        if (TryGetExponentials(combined, subtracted: true) is HlslTreeNode sinh)
        {
            return new HyperbolicSineOperation(sinh);
        }
        if (TryGetExponentials(combined, subtracted: false) is HlslTreeNode cosh)
        {
            return new HyperbolicCosineOperation(cosh);
        }
        return null;
    }

    private static bool IsHalf(HlslTreeNode node)
    {
        return node is ConstantNode { IntegerValue: null, Value: 0.5f };
    }

    /// <summary>
    /// x, if the node is `exp(x) - exp(-x)` (subtracted) or `exp(x) + exp(-x)`, the
    /// sum in either order.
    /// </summary>
    public static HlslTreeNode TryGetExponentials(HlslTreeNode node, bool subtracted)
    {
        if (subtracted)
        {
            return node is SubtractOperation subtract
                ? TryGetExponentials(subtract.Minuend, subtract.Subtrahend)
                : null;
        }
        return node is AddOperation add
            ? TryGetExponentials(add.Addend1, add.Addend2) ?? TryGetExponentials(add.Addend2, add.Addend1)
            : null;
    }

    private static HlslTreeNode TryGetExponentials(HlslTreeNode positive, HlslTreeNode negative)
    {
        return positive is NaturalExponentialOperation exp
            && negative is NaturalExponentialOperation { Value: NegateOperation negated }
            && NodeGrouper.AreNodesEquivalent(exp.Value, negated.Value)
            ? exp.Value
            : null;
    }
}
