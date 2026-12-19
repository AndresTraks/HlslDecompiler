using HlslDecompiler.DirectXShaderModel;
using System;
using System.Collections.Generic;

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
            && !comparison.IsBitsTest
            && IsSupported(comparison)
            && !IsSignMaskPart(comparison)
            && TryGetShifted(comparison.Left, out _, out ConstantNode offset, out _)
            && IsSameArithmetic(comparison, comparison.Left, offset)
            && (comparison.IsInteger || comparison.IsUnsigned
                || (comparison.Left.MinPrecision == 0 && IsSafeFromFlushing(offset)));
    }

    /// <summary>
    /// Hardware may flush a subnormal difference to zero, which `x op c` would
    /// not see. With |c| at least 2^-102, every nonzero `x - c` is at least
    /// 2^-126, the least normal float: a difference within one exponent is a
    /// multiple of ulp(c), at least 2^-125, and one across a power of two is
    /// at least half that. A min precision sum is left alone: its subnormals
    /// start at 2^-14, and the hardware may flush those too. A D3D9 _pp sum is
    /// left alone as well, since it reaches the comparison under its (half)
    /// cast, which TryGetShifted does not look through.
    /// </summary>
    private static bool IsSafeFromFlushing(ConstantNode offset)
    {
        return MathF.Abs(offset.Value) >= MathF.ScaleB(1f, -102);
    }

    // add and iadd are one node, told apart by what the instruction read. An
    // integer comparison of a float sum tests its bits, which `x == -c` would
    // compare against a float constant's value; a float comparison of an integer
    // sum reads it as a float. A sum no instruction made falls back on the
    // offset, which the parser types as its instruction reads it; a mov'd one
    // read by both kinds keeps its register's type, so it is only a fallback.
    private static bool IsSameArithmetic(ComparisonNode comparison, HlslTreeNode shifted,
        ConstantNode offset)
    {
        bool integerSum = shifted.ConsumesInteger ?? shifted.Types?.Reads ?? offset.IntegerValue != null;
        return integerSum == (comparison.IsInteger || comparison.IsUnsigned);
    }

    public override HlslTreeNode Reduce(ComparisonNode node)
    {
        if (!TryGetShifted(node.Left, out HlslTreeNode value, out ConstantNode offset, out bool reversed))
        {
            return null;
        }
        var comparison = reversed ? Flip(node.Comparison) : node.Comparison;
        return new ComparisonNode(value, offset, comparison, node.IsInteger, node.IsUnsigned);
    }

    // An if_z/if_nz bit test is not shifted: add and iadd are the same node, so
    // `x + c` might be float arithmetic, and `x != -c` against a non-zero constant
    // would compare a converted value where the original tested raw bits.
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
    /// Children reduce before their parents, so a mask under a move or a double
    /// negation is seen here before those wrappers are stripped; both sides are
    /// read through them, counting negations.
    /// </summary>
    private static bool IsSignMaskPart(ComparisonNode comparison)
    {
        if (!TryGetSignComparison(comparison, out HlslTreeNode value, out IfComparison kind)
            || kind is not (IfComparison.LT or IfComparison.GT))
        {
            return false;
        }
        IfComparison siblingKind = kind == IfComparison.LT ? IfComparison.GT : IfComparison.LT;
        return IsSignMaskPart(comparison, false, value, siblingKind, HlslTreeNode.NewNodeSet());
    }

    private static bool IsSignMaskPart(HlslTreeNode child, bool childNegated,
        HlslTreeNode value, IfComparison siblingKind, HashSet<HlslTreeNode> seen)
    {
        if (!seen.Add(child))
        {
            return false;
        }
        foreach (HlslTreeNode output in child.Outputs)
        {
            if (IsSignPartner(output, child, childNegated, value, siblingKind))
            {
                return true;
            }
            if (output is MoveOperation or NegateOperation
                && ReferenceEquals(output.Inputs[0], child)
                && IsSignMaskPart(output, childNegated ^ output is NegateOperation,
                    value, siblingKind, seen))
            {
                return true;
            }
        }
        return false;
    }

    // `m1 - m2` and `m1 + -m2` pair the masks, with any moves and an even number
    // of further negations around either side.
    private static bool IsSignPartner(HlslTreeNode parent, HlslTreeNode child,
        bool childNegated, HlslTreeNode value, IfComparison siblingKind)
    {
        HlslTreeNode sibling;
        bool subtracts;
        switch (parent)
        {
            case SubtractOperation subtract:
                sibling = ReferenceEquals(subtract.Minuend, child)
                    ? subtract.Subtrahend
                    : subtract.Minuend;
                subtracts = true;
                break;
            case AddOperation add:
                sibling = ReferenceEquals(add.Addend1, child)
                    ? add.Addend2
                    : add.Addend1;
                subtracts = false;
                break;
            default:
                return false;
        }
        bool siblingNegated = false;
        while (sibling is MoveOperation or NegateOperation)
        {
            siblingNegated ^= sibling is NegateOperation;
            sibling = sibling.Inputs[0];
        }
        if ((childNegated == siblingNegated) != subtracts)
        {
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
