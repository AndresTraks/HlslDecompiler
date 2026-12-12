namespace HlslDecompiler.Hlsl.TemplateMatch;

/// <summary>
/// Recovers exp(x) from `exp2(x * 1.4426950)`, and exp(-x) from that negated,
/// `exp2(-(x * 1.4426950))`, or with the negation folded into the constant.
/// </summary>
public class NaturalExponentialTemplate : NodeTemplate<ExponentialOperation>
{
    // 1 / ln 2, as fxc emits it.
    private const float InverseLogarithmOfTwo = 1.44269502f;

    public override bool Match(HlslTreeNode node)
    {
        return node is ExponentialOperation exponential && TryGetValue(exponential) != null;
    }

    public override HlslTreeNode Reduce(ExponentialOperation node)
    {
        return new NaturalExponentialOperation(TryGetValue(node));
    }

    private static HlslTreeNode TryGetValue(ExponentialOperation exponential)
    {
        if (exponential.Value is NegateOperation { Value: MultiplyOperation negated }
            && TryGetValue(negated) is HlslTreeNode value and not ConstantNode)
        {
            return new NegateOperation(value);
        }
        return exponential.Value is MultiplyOperation multiply ? TryGetValue(multiply) : null;
    }

    private static HlslTreeNode TryGetValue(MultiplyOperation multiply)
    {
        return TryGetValue(multiply.Factor1, multiply.Factor2)
            ?? TryGetValue(multiply.Factor2, multiply.Factor1);
    }

    private static HlslTreeNode TryGetValue(HlslTreeNode scale, HlslTreeNode value)
    {
        if (scale is not ConstantNode constant)
        {
            return null;
        }
        if (constant.Value == InverseLogarithmOfTwo)
        {
            return value;
        }
        return constant.Value == -InverseLogarithmOfTwo && value is not ConstantNode
            ? new NegateOperation(value)
            : null;
    }
}
