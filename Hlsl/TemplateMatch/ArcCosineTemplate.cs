using System;

namespace HlslDecompiler.Hlsl.TemplateMatch;

/// <summary>
/// Recovers acos(x) from the polynomial fxc expands it to. The approximation of
/// acos(|x|) is a cubic in |x| times sqrt(1 - |x|); for x below zero it is taken
/// from pi instead, `(pi - 2*acos(|x|)) * (x < 0) + acos(|x|)`. The polynomial is
/// checked by its values rather than its shape.
/// </summary>
public class ArcCosineTemplate : NodeTemplate<AddOperation>
{
    private const float Pi = 3.14159274f;

    /// <summary>Node budget: fxc's polynomial is a dozen, and the input may be dear.</summary>
    private const int Budget = 64;

    /// <summary>Tight: another cubic is another function.</summary>
    private const float Tolerance = 1e-3f;

    public override bool Match(HlslTreeNode node)
    {
        return node is AddOperation add && TryMatch(add) != null;
    }

    public override HlslTreeNode Reduce(AddOperation node)
    {
        return new ArcCosineOperation(TryMatch(node));
    }

    private static HlslTreeNode TryMatch(AddOperation add)
    {
        return TryMatch(add.Addend1, add.Addend2) ?? TryMatch(add.Addend2, add.Addend1);
    }

    /// <summary>
    /// `(pi - 2*t) * sign + t`, where t approximates acos(|x|) and sign tests x.
    /// </summary>
    private static HlslTreeNode TryMatch(HlslTreeNode term, HlslTreeNode product)
    {
        if (term is not MultiplyOperation multiply)
        {
            return null;
        }
        HlslTreeNode inner = multiply.Factor1;
        HlslTreeNode sign = multiply.Factor2;
        if (inner is not AddOperation)
        {
            (inner, sign) = (sign, inner);
        }
        if (inner is not AddOperation difference || !IsPiMinusTwice(difference, product))
        {
            return null;
        }
        if (TryGetSignTest(sign) is not HlslTreeNode value || !IsArcCosineProduct(product, value))
        {
            return null;
        }
        return value;
    }

    /// <summary>`pi - 2*t` as `t * -2 + pi`, either order.</summary>
    private static bool IsPiMinusTwice(AddOperation add, HlslTreeNode product)
    {
        return IsTwice(add.Addend1, add.Addend2, product) || IsTwice(add.Addend2, add.Addend1, product);
    }

    private static bool IsTwice(HlslTreeNode scaled, HlslTreeNode addend, HlslTreeNode product)
    {
        if (addend is not ConstantNode { Value: Pi })
        {
            return false;
        }
        if (scaled is not MultiplyOperation multiply)
        {
            return false;
        }
        if (multiply.Factor1 is ConstantNode { Value: -2f })
        {
            return ReferenceEquals(multiply.Factor2, product);
        }
        return multiply.Factor2 is ConstantNode { Value: -2f } && ReferenceEquals(multiply.Factor1, product);
    }

    /// <summary>
    /// The value the sign is taken of: `slt x, -x` in a vertex shader, and
    /// `cmp x, 0, 1` in a pixel shader, which has no slt.
    /// </summary>
    private static HlslTreeNode TryGetSignTest(HlslTreeNode node)
    {
        if (node is SignLessOperation less
            && less.Inputs[1] is NegateOperation negated
            && ReferenceEquals(less.Inputs[0], negated.Value))
        {
            return less.Inputs[0];
        }
        if (node is CompareOperation select
            && ConstantMatcher.IsZero(select.GreaterEqualValue)
            && ConstantMatcher.IsOne(select.LessValue))
        {
            return select.Value;
        }
        return null;
    }

    /// <summary>
    /// `poly(x) * sqrt(1 - |x|)` approximating acos(|x|), checked at sample |x|.
    /// </summary>
    private static bool IsArcCosineProduct(HlslTreeNode product, HlslTreeNode value)
    {
        if (product is not MultiplyOperation multiply)
        {
            return false;
        }
        HlslTreeNode polynomial = multiply.Factor1;
        HlslTreeNode root = multiply.Factor2;
        if (root is not SquareRootOperation)
        {
            (polynomial, root) = (root, polynomial);
        }
        if (root is not SquareRootOperation squareRoot
            || squareRoot.Value is not SubtractOperation oneMinus
            || oneMinus.Minuend is not ConstantNode { Value: 1f }
            || oneMinus.Subtrahend is not AbsoluteOperation absolute
            || !ReferenceEquals(absolute.Value, value))
        {
            return false;
        }
        for (int i = 0; i <= 4; i++)
        {
            float x = i / 4f;
            int budget = Budget;
            if (Evaluate(polynomial, value, x, ref budget) is not float actual
                || Math.Abs(actual - ArcCosinePolynomial(x)) > Tolerance)
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>The cubic fxc's acos takes of |x|, times sqrt(1 - |x|).</summary>
    private static float ArcCosinePolynomial(float x)
    {
        return ((-0.0187292993f * x + 0.0742610022f) * x - 0.212114394f) * x + 1.57072878f;
    }

    /// <summary>The node's value where |value| is x, if built of nothing else.</summary>
    private static float? Evaluate(HlslTreeNode node, HlslTreeNode value, float x, ref int budget)
    {
        if (--budget < 0)
        {
            return null;
        }
        if (node is AbsoluteOperation absolute && ReferenceEquals(absolute.Value, value))
        {
            return x;
        }
        float[] inputs = [];
        if (node is not ConstantNode)
        {
            inputs = new float[node.Inputs.Count];
            for (int i = 0; i < node.Inputs.Count; i++)
            {
                if (Evaluate(node.Inputs[i], value, x, ref budget) is not float input)
                {
                    return null;
                }
                inputs[i] = input;
            }
        }
        return node switch
        {
            ConstantNode constant => constant.Value,
            AddOperation => inputs[0] + inputs[1],
            SubtractOperation => inputs[0] - inputs[1],
            MultiplyOperation => inputs[0] * inputs[1],
            NegateOperation => -inputs[0],
            _ => null,
        };
    }
}
