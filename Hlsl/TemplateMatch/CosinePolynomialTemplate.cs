using System;
using System.Collections.Generic;

namespace HlslDecompiler.Hlsl.TemplateMatch;

/// <summary>
/// Recovers sin and cos that shader model 3 fxc computes lane by lane rather than
/// with sincos, which takes one lane: a vector's. Each lane reduces its angle,
/// `t = frac(x / 2pi + phase) * 2pi - pi`, and evaluates cos(t) as a polynomial
/// in t * t. At phase 0.5 that is cos(x), and at 0.25 it is sin(x).
/// The polynomial is checked by its values rather than its shape: it must be
/// within <see cref="Tolerance"/> of cos(t) across [-pi, pi]. Partial
/// precision puts half casts between the steps, which change no value here.
/// </summary>
public class CosinePolynomialTemplate : INodeTemplate
{
    private const float Tolerance = 1e-3f;

    /// <summary>Nodes the polynomial may take; fxc's is a dozen.</summary>
    private const int Budget = 64;

    public bool Match(HlslTreeNode node)
    {
        return TryMatch(node) != null;
    }

    public HlslTreeNode Reduce(HlslTreeNode node)
    {
        (HlslTreeNode angle, bool sine) = TryMatch(node).Value;
        return sine ? new SineOperation(angle) : new CosineOperation(angle);
    }

    private static (HlslTreeNode Angle, bool Sine)? TryMatch(HlslTreeNode node)
    {
        if (node is not (AddOperation or SubtractOperation or MultiplyAddOperation)
            || FindSquare(node, Budget) is not MultiplyOperation square)
        {
            return null;
        }
        HlslTreeNode reduced = square.Factor1;
        bool sine;
        HlslTreeNode angle;
        if (TrigonometricRangeReductionTemplate.TryGetReducedAngle(reduced, 0.5f) is HlslTreeNode cosine)
        {
            (angle, sine) = (cosine, false);
        }
        else if (TrigonometricRangeReductionTemplate.TryGetReducedAngle(reduced, 0.25f) is HlslTreeNode shifted)
        {
            (angle, sine) = (shifted, true);
        }
        else
        {
            return null;
        }
        for (int i = 0; i <= 32; i++)
        {
            float t = MathF.PI * (i / 16f - 1);
            int budget = Budget;
            float? value = Evaluate(node, square, t * t, ref budget);
            if (value is not float v || MathF.Abs(v - MathF.Cos(t)) > Tolerance)
            {
                return null;
            }
        }
        return (angle, sine);
    }

    // The square t * t the polynomial is in, searched through its arithmetic.
    private static HlslTreeNode FindSquare(HlslTreeNode node, int depth)
    {
        if (depth == 0)
        {
            return null;
        }
        if (node is MultiplyOperation multiply
            && (ReferenceEquals(multiply.Factor1, multiply.Factor2)
                || NodeGrouper.AreNodesEquivalent(multiply.Factor1, multiply.Factor2)))
        {
            return multiply;
        }
        if (node is AddOperation or SubtractOperation or MultiplyOperation or MultiplyAddOperation or NegateOperation
            or ConvertOperation { TargetType: "half" })
        {
            foreach (HlslTreeNode input in node.Inputs)
            {
                if (FindSquare(input, depth - 1) is HlslTreeNode found)
                {
                    return found;
                }
            }
        }
        return null;
    }

    // The node's value where the square is the given one, if it is built of
    // nothing else but constants and arithmetic.
    private static float? Evaluate(HlslTreeNode node, HlslTreeNode square, float squared, ref int budget)
    {
        if (--budget < 0)
        {
            return null;
        }
        if (ReferenceEquals(node, square))
        {
            return squared;
        }
        List<float> inputs = [];
        if (node is not ConstantNode)
        {
            foreach (HlslTreeNode input in node.Inputs)
            {
                if (Evaluate(input, square, squared, ref budget) is not float value)
                {
                    return null;
                }
                inputs.Add(value);
            }
        }
        return node switch
        {
            ConstantNode constant => constant.Value,
            AddOperation => inputs[0] + inputs[1],
            SubtractOperation => inputs[0] - inputs[1],
            MultiplyOperation => inputs[0] * inputs[1],
            MultiplyAddOperation => inputs[0] * inputs[1] + inputs[2],
            NegateOperation => -inputs[0],
            // Partial precision casts between the steps.
            ConvertOperation { TargetType: "half" } => inputs[0],
            _ => null,
        };
    }
}
