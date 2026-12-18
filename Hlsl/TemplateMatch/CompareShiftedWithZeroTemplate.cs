using HlslDecompiler.DirectXShaderModel;

namespace HlslDecompiler.Hlsl.TemplateMatch;

/// <summary>
/// `x - c op 0` is `x op c`, `x + c op 0` is `x op -c`, and `c - x op 0` is
/// `x` with the comparison reversed against `c`. Integer ordering comparisons
/// stay as they are, since the offset wraps, and an infinite offset stays
/// because `inf - inf` is not zero while `inf == inf` is true.
/// </summary>
public class CompareShiftedWithZeroTemplate : NodeTemplate<ComparisonNode>
{
    public override bool Match(HlslTreeNode node)
    {
        return node is ComparisonNode comparison
            && ConstantMatcher.IsZero(comparison.Right)
            && IsSupported(comparison)
            && !IsSignMaskPart(comparison)
            && TryGetShifted(comparison.Left, out _, out _, out _);
    }

    public override HlslTreeNode Reduce(ComparisonNode node)
    {
        if (!TryGetShifted(node.Left, out HlslTreeNode value, out ConstantNode offset, out bool reversed))
        {
            return null;
        }
        var comparison = reversed ? Flip(node.Comparison) : node.Comparison;
        return new ComparisonNode(value, offset, comparison, node.IsInteger, node.IsUnsigned)
        {
            IsBitsTest = node.IsBitsTest,
        };
    }

    // Equality survives integer wrapping: subtraction is a bijection modulo 2^32.
    private static bool IsSupported(ComparisonNode node)
    {
        return node.Comparison is IfComparison.EQ or IfComparison.NE
            || (!node.IsInteger && !node.IsUnsigned);
    }

    private static bool TryGetShifted(HlslTreeNode node, out HlslTreeNode value,
        out ConstantNode offset, out bool reversed)
    {
        value = null;
        offset = null;
        reversed = false;
        switch (node)
        {
            case SubtractOperation subtract when subtract.Subtrahend is ConstantNode subtrahend
                && IsFinite(subtrahend) && !ConstantMatcher.IsConstant(subtract.Minuend):
                value = subtract.Minuend;
                offset = subtrahend;
                return true;
            case SubtractOperation subtract when subtract.Minuend is ConstantNode minuend
                && IsFinite(minuend) && !ConstantMatcher.IsConstant(subtract.Subtrahend):
                value = subtract.Subtrahend;
                offset = minuend;
                reversed = true;
                return true;
            case AddOperation add when add.Addend1 is ConstantNode addend1
                && IsFinite(addend1) && !ConstantMatcher.IsConstant(add.Addend2):
                value = add.Addend2;
                offset = addend1.Negated();
                return true;
            case AddOperation add when add.Addend2 is ConstantNode addend2
                && IsFinite(addend2) && !ConstantMatcher.IsConstant(add.Addend1):
                value = add.Addend1;
                offset = addend2.Negated();
                return true;
            default:
                return false;
        }
    }

    private static bool IsFinite(ConstantNode constant)
    {
        return constant.IntegerValue != null || float.IsFinite(constant.Value);
    }

    /// <summary>
    /// `(x &lt; 0) - (x &gt; 0)` is sign(x), so its comparisons must keep their
    /// zero for SignTemplate to see them. Before AddNegateTemplate makes that
    /// subtraction, fxc's `iadd` still has the negated mask as an AddOperation's
    /// second addend, so one side of the pair may sit under a NegateOperation.
    /// </summary>
    private static bool IsSignMaskPart(ComparisonNode comparison)
    {
        if (!TryGetSignComparison(comparison, out HlslTreeNode value, out IfComparison kind)
            || kind is not (IfComparison.LT or IfComparison.GT))
        {
            return false;
        }
        IfComparison siblingKind = kind == IfComparison.LT ? IfComparison.GT : IfComparison.LT;
        foreach (HlslTreeNode output in comparison.Outputs)
        {
            if (IsSignPartner(output, comparison, value, siblingKind))
            {
                return true;
            }
            if (output is NegateOperation { Value: var inner } negate
                && ReferenceEquals(inner, comparison))
            {
                foreach (HlslTreeNode next in negate.Outputs)
                {
                    if (IsSignPartner(next, negate, value, siblingKind))
                    {
                        return true;
                    }
                }
            }
        }
        return false;
    }

    private static bool IsSignPartner(HlslTreeNode parent, HlslTreeNode child,
        HlslTreeNode value, IfComparison siblingKind)
    {
        HlslTreeNode sibling;
        switch (parent)
        {
            case SubtractOperation subtract:
                sibling = ReferenceEquals(subtract.Minuend, child)
                    ? subtract.Subtrahend
                    : subtract.Minuend;
                if (sibling is NegateOperation)
                {
                    return false;
                }
                break;
            case AddOperation add:
                sibling = ReferenceEquals(add.Addend1, child)
                    ? add.Addend2
                    : add.Addend1;
                if (child is NegateOperation == sibling is NegateOperation)
                {
                    return false;
                }
                if (sibling is NegateOperation negated)
                {
                    sibling = negated.Value;
                }
                break;
            default:
                return false;
        }
        return sibling is ComparisonNode other
            && TryGetSignComparison(other, out HlslTreeNode otherValue, out IfComparison otherKind)
            && otherKind == siblingKind
            && ReferenceEquals(value, otherValue);
    }

    private static bool TryGetSignComparison(ComparisonNode comparison,
        out HlslTreeNode value, out IfComparison kind)
    {
        if (ConstantMatcher.IsZero(comparison.Right))
        {
            value = comparison.Left;
            kind = comparison.Comparison;
            return true;
        }
        if (ConstantMatcher.IsZero(comparison.Left))
        {
            value = comparison.Right;
            kind = Flip(comparison.Comparison);
            return true;
        }
        value = null;
        kind = comparison.Comparison;
        return false;
    }

    private static IfComparison Flip(IfComparison comparison)
    {
        return comparison switch
        {
            IfComparison.GT => IfComparison.LT,
            IfComparison.GE => IfComparison.LE,
            IfComparison.LT => IfComparison.GT,
            IfComparison.LE => IfComparison.GE,
            IfComparison.EQ => IfComparison.EQ,
            IfComparison.NE => IfComparison.NE,
            _ => comparison,
        };
    }
}
