namespace HlslDecompiler.Hlsl.TemplateMatch;

/// <summary>
/// Recovers sign and trunc from shader model 3 pixel shaders, where fxc builds
/// both from cmp, which selects on a value being at least zero:
/// sign(x) is `(-x >= 0 ? 0 : 1) + (x >= 0 ? 0 : -1)`, one where x is positive
/// and minus one where it is negative, and trunc(x) is
/// `(x >= 0 ? 0 : (-frac(x) >= 0 ? 0 : 1)) + floor(x)`, floor moved up by one
/// where x is negative and not whole, the tests in either order. Vertex shaders' slt forms are
/// SignTemplate's and TruncateTemplate's.
/// </summary>
public class CompareSignTruncateTemplate : NodeTemplate<AddOperation>
{
    public override bool Match(HlslTreeNode node)
    {
        return node is AddOperation add && TryReduce(add) != null;
    }

    public override HlslTreeNode Reduce(AddOperation node)
    {
        return TryReduce(node);
    }

    private static HlslTreeNode TryReduce(AddOperation add)
    {
        return TryReduce(add.Addend1, add.Addend2) ?? TryReduce(add.Addend2, add.Addend1);
    }

    private static HlslTreeNode TryReduce(HlslTreeNode first, HlslTreeNode second)
    {
        // sign: one where -x is negative, minus one where x is.
        if (IsSelect(first, out HlslTreeNode negated, ConstantMatcher.IsZero, ConstantMatcher.IsOne)
            && negated is NegateOperation { Value: var positive }
            && IsSelect(second, out HlslTreeNode value, ConstantMatcher.IsZero, ConstantMatcher.IsNegativeOne)
            && NodeGrouper.AreNodesEquivalent(positive, value))
        {
            return new SignOperation(value);
        }
        // The mirror, sign(-x): one where x is not negative, minus one where -x is.
        if (IsSelect(first, out HlslTreeNode mirrored, ConstantMatcher.IsZero, ConstantMatcher.IsOne)
            && IsSelect(second, out HlslTreeNode mirrorNegated, ConstantMatcher.IsZero, ConstantMatcher.IsNegativeOne)
            && mirrorNegated is NegateOperation { Value: var mirrorPositive }
            && NodeGrouper.AreNodesEquivalent(mirrored, mirrorPositive))
        {
            return new SignOperation(new NegateOperation(mirrored));
        }
        // trunc: one where x is negative and its fraction is not zero, the two
        // tests nested either way round.
        if (second is FloorOperation floor
            && first is CompareOperation { LessValue: CompareOperation inner } outer
            && ConstantMatcher.IsZero(outer.GreaterEqualValue)
            && IsSelect(inner, out HlslTreeNode innerTested, ConstantMatcher.IsZero, ConstantMatcher.IsOne)
            && ((IsNegativeTest(outer.Value, floor.Value) && IsFractionTest(innerTested, floor.Value))
                || (IsFractionTest(outer.Value, floor.Value) && IsNegativeTest(innerTested, floor.Value))))
        {
            return new TruncateOperation(floor.Value);
        }
        // trunc from two multiplied selects: fxc's ps_3_0 writes the two tests as
        // `(x >= 0 ? 0 : 1) * (-frac(x) >= 0 ? 0 : 1) + floor(x)`.
        if (second is FloorOperation multipliedFloor
            && first is MultiplyOperation multiply
            && IsSelect(multiply.Factor1, out HlslTreeNode factor1, ConstantMatcher.IsZero, ConstantMatcher.IsOne)
            && IsSelect(multiply.Factor2, out HlslTreeNode factor2, ConstantMatcher.IsZero, ConstantMatcher.IsOne)
            && ((IsNegativeTest(factor1, multipliedFloor.Value) && IsFractionTest(factor2, multipliedFloor.Value))
                || (IsFractionTest(factor1, multipliedFloor.Value) && IsNegativeTest(factor2, multipliedFloor.Value))))
        {
            return new TruncateOperation(multipliedFloor.Value);
        }
        return null;
    }

    /// <summary>
    /// x tested `x >= 0`: zero where x is not negative. fxc tests y in place of
    /// x = c * y where c is a positive constant, which has y's sign.
    /// </summary>
    private static bool IsNegativeTest(HlslTreeNode tested, HlslTreeNode value)
    {
        return NodeGrouper.AreNodesEquivalent(tested, value)
            || (value is MultiplyOperation multiply
                && ((IsPositiveConstant(multiply.Factor1) && NodeGrouper.AreNodesEquivalent(tested, multiply.Factor2))
                    || (IsPositiveConstant(multiply.Factor2) && NodeGrouper.AreNodesEquivalent(tested, multiply.Factor1))));
    }

    private static bool IsPositiveConstant(HlslTreeNode node)
    {
        return node is ConstantNode constant && constant.Value > 0;
    }

    /// <summary>-frac(x), tested `>= 0`: zero where x is whole.</summary>
    private static bool IsFractionTest(HlslTreeNode tested, HlslTreeNode value)
    {
        return tested is NegateOperation { Value: FractionalOperation frac }
            && (NodeGrouper.AreNodesEquivalent(frac.Value, value) || ParsedIdioms.DifferByWholeNumber(frac.Value, value));
    }

    /// <summary>`v >= 0 ? a : b`, with the branches as given.</summary>
    private static bool IsSelect(HlslTreeNode node, out HlslTreeNode tested,
        System.Func<HlslTreeNode, bool> atLeastZero, System.Func<HlslTreeNode, bool> belowZero)
    {
        if (node is CompareOperation select && atLeastZero(select.GreaterEqualValue) && belowZero(select.LessValue))
        {
            tested = select.Value;
            return true;
        }
        tested = null;
        return false;
    }
}
