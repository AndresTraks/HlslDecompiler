namespace HlslDecompiler.Hlsl.TemplateMatch;

/// <summary>
/// Recovers exp(x) from `exp2(x * 1.4426950)`, and exp(-x) from that negated,
/// `exp2(-(x * 1.4426950))`, or with the negation folded into the constant.
/// A scale folded in too, `exp(-0.1 * x)` as `exp2(-0.144269511 * x)`, is
/// taken back where a short decimal times 1 / ln 2 makes the constant exactly.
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
        if (constant.Value == -InverseLogarithmOfTwo)
        {
            return value is not ConstantNode ? new NegateOperation(value) : null;
        }
        return value is not ConstantNode && FoldedScale(constant.Value) is float factor
            ? new MultiplyOperation(new ConstantNode(factor), value)
            : null;
    }

    // The scale fxc multiplied by 1 / ln 2 in float, if one of at most four
    // significant digits gives the constant to the bit.
    private static float? FoldedScale(float folded)
    {
        if (folded == 0 || float.IsNaN(folded) || float.IsInfinity(folded))
        {
            return null;
        }
        double unscaled = folded / (double)InverseLogarithmOfTwo;
        for (int digits = 1; digits <= 4; digits++)
        {
            float scale = float.Parse(unscaled.ToString("G" + digits, System.Globalization.CultureInfo.InvariantCulture),
                System.Globalization.CultureInfo.InvariantCulture);
            if (scale != 0 && System.Math.Abs(scale) != 1 && scale * InverseLogarithmOfTwo == folded)
            {
                return scale;
            }
        }
        return null;
    }
}
