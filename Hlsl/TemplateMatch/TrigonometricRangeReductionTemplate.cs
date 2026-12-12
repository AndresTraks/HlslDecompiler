using System;

namespace HlslDecompiler.Hlsl.TemplateMatch;

/// <summary>
/// Removes the [-pi, pi) range reduction fxc puts before SM3 sincos
/// (`frac(x / 2pi + 0.5) * 2pi - pi`); fxc would otherwise reduce twice.
/// A partial precision reduction has half casts between its steps; the angle
/// keeps one, so fxc's own reduction of it is partial precision again.
/// </summary>
public class TrigonometricRangeReductionTemplate : INodeTemplate
{
    private const float Pi = 3.14159274f;
    private const float TwoPi = 6.28318548f;
    private const float OverTwoPi = 0.159154937f;

    /// <summary>Tight: a hand-written reduction with another pi is left alone.</summary>
    private const float Tolerance = 1e-6f;

    public bool Match(HlslTreeNode node)
    {
        return TryGetAngle(node) != null;
    }

    public HlslTreeNode Reduce(HlslTreeNode node)
    {
        HlslTreeNode angle = TryGetAngle(node);
        return node is SineOperation
            ? new SineOperation(angle)
            : new CosineOperation(angle);
    }

    private static HlslTreeNode TryGetAngle(HlslTreeNode node)
    {
        if (node is not SineOperation and not CosineOperation)
        {
            return null;
        }

        return TryGetReducedAngle(node.Inputs[0], 0.5f);
    }

    /// <summary>
    /// x in `frac(x / 2pi + phase) * 2pi - pi`, the angle reduced to [-pi, pi)
    /// and moved by a whole turn times (phase - 0.5): at 0.5 it is x itself, at
    /// 0.25 x less a quarter turn, where cos gives sin(x).
    /// </summary>
    public static HlslTreeNode TryGetReducedAngle(HlslTreeNode reduced, float phase)
    {
        bool half = false;
        HlslTreeNode scaled = TryRemoveAddend(WithoutHalfCast(reduced, ref half), -Pi);
        if (scaled == null)
        {
            return null;
        }

        if (TryRemoveFactor(scaled, TwoPi) is not HlslTreeNode wrapped
            || WithoutHalfCast(wrapped, ref half) is not FractionalOperation fraction)
        {
            return null;
        }

        HlslTreeNode shifted = TryRemoveAddend(WithoutHalfCast(fraction.Value, ref half), phase);
        if (shifted is not MultiplyOperation inner)
        {
            return null;
        }

        // 1/2pi, or a multiple where fxc folded a scale in: cos(x * 0.5) uses 0.5/2pi.
        ConstantNode scale = inner.Factor1 as ConstantNode ?? inner.Factor2 as ConstantNode;
        if (scale == null)
        {
            return null;
        }
        HlslTreeNode angle = ReferenceEquals(scale, inner.Factor1) ? inner.Factor2 : inner.Factor1;
        float factor = scale.Value / OverTwoPi;
        if (!float.IsFinite(factor) || factor == 0)
        {
            return null;
        }
        if (Math.Abs(factor - 1) >= Tolerance)
        {
            angle = new MultiplyOperation(new ConstantNode(factor), angle);
        }
        return half ? new ConvertOperation(angle, "half") : angle;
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

    /// <returns>The other side of the sum, or null if this is not that sum.</returns>
    private static HlslTreeNode TryRemoveAddend(HlslTreeNode node, float addend)
    {
        if (node is AddOperation add)
        {
            if (IsConstant(add.Addend1, addend))
            {
                return add.Addend2;
            }
            if (IsConstant(add.Addend2, addend))
            {
                return add.Addend1;
            }
        }
        // The negative addend is as likely to have become a subtraction.
        if (node is SubtractOperation subtract && IsConstant(subtract.Subtrahend, -addend))
        {
            return subtract.Minuend;
        }
        return null;
    }

    /// <returns>The other factor, or null if this is not that product.</returns>
    private static HlslTreeNode TryRemoveFactor(HlslTreeNode node, float factor)
    {
        if (node is not MultiplyOperation multiply)
        {
            return null;
        }
        if (IsConstant(multiply.Factor1, factor))
        {
            return multiply.Factor2;
        }
        return IsConstant(multiply.Factor2, factor) ? multiply.Factor1 : null;
    }

    private static bool IsConstant(HlslTreeNode node, float value)
    {
        return node is ConstantNode constant && Math.Abs(constant.Value - value) < Tolerance;
    }
}
