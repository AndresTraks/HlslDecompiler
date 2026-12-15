using HlslDecompiler.DirectXShaderModel;

namespace HlslDecompiler.Hlsl.TemplateMatch;

/// <summary>
/// Recovers fmod(x, 1) from the sign select shader model 3 writes for it,
/// `x >= 0 ? frac(abs(x)) : -frac(abs(x))`, as SM3 cmp and ps_2_0 lrp. The
/// division by one is folded away, so the quotient is the value itself;
/// fmod(x, y) for a variable y keeps the quotient and is FloatingModuloTemplate's.
/// The shader model 4 movc form is left as the select: naming it fmod splits the
/// quotient off the expression the writer groups a vector read for.
/// </summary>
public class FloatingModuloOneTemplate : NodeTemplate<Operation>
{
    private readonly TemplateMatcher _templateMatcher;

    public FloatingModuloOneTemplate(TemplateMatcher templateMatcher)
    {
        _templateMatcher = templateMatcher;
    }

    public override bool Match(HlslTreeNode node)
    {
        return node is Operation operation && TryReduce(operation) != null;
    }

    public override HlslTreeNode Reduce(Operation node)
    {
        return TryReduce(node);
    }

    private HlslTreeNode TryReduce(Operation operation)
    {
        // SM3 cmp: cmp x, frac(abs(x)), -frac(abs(x)).
        if (operation is CompareOperation compare
            && IsNegationOf(compare.LessValue, compare.GreaterEqualValue)
            && compare.GreaterEqualValue is FractionalOperation cmpFraction
            && cmpFraction.Value is AbsoluteOperation cmpAbsolute
            && SameSignAs(cmpAbsolute.Value, compare.Value)
            && !IsVisibleQuotient(compare.Value))
        {
            return new FloatingModuloOperation(cmpAbsolute.Value, new ConstantNode(1f));
        }

        // SM3 lrp: lrp dst, step(-q, q), frac(abs(q)), -frac(abs(q)).
        if (operation is LinearInterpolateOperation interpolate
            && interpolate.Value2 is NegateOperation lerpNegated
            && ReferenceEquals(lerpNegated.Value, interpolate.Value1)
            && interpolate.Value1 is FractionalOperation lerpFraction
            && lerpFraction.Value is AbsoluteOperation lerpAbsolute
            && IsNotNegative(interpolate.Amount, lerpAbsolute.Value)
            && !IsVisibleQuotient(lerpAbsolute.Value))
        {
            return new FloatingModuloOperation(lerpAbsolute.Value, new ConstantNode(1f));
        }

        return null;
    }

    /// <summary>
    /// x / y or x * rcp(y): a visible quotient means the select belongs to
    /// fmod(x, y), whose scale FloatingModuloTemplate reads.
    /// </summary>
    private bool IsVisibleQuotient(HlslTreeNode node)
    {
        return Resolve(node) switch
        {
            DivisionOperation => true,
            MultiplyOperation multiply =>
                Resolve(multiply.Factor1) is ReciprocalOperation
                || Resolve(multiply.Factor2) is ReciprocalOperation,
            _ => false,
        };
    }

    private HlslTreeNode Resolve(HlslTreeNode node) =>
        _templateMatcher.TempResolver is { } resolver ? resolver.Resolve(node) : node;

    /// <summary>
    /// The cmp tests the quotient, or a positive multiple of it (fxc tests `vpos`
    /// for `0.125 * vpos`, whose sign is the quotient's).
    /// </summary>
    private static bool SameSignAs(HlslTreeNode value, HlslTreeNode quotient)
    {
        return ReferenceEquals(value, quotient)
            || (value is MultiplyOperation multiply
                && ((IsPositiveConstant(multiply.Factor1) && NodeGrouper.AreNodesEquivalent(multiply.Factor2, quotient))
                    || (IsPositiveConstant(multiply.Factor2) && NodeGrouper.AreNodesEquivalent(multiply.Factor1, quotient))));
    }

    private static bool IsPositiveConstant(HlslTreeNode node)
    {
        return node is ConstantNode constant && constant.Value > 0;
    }

    private static bool IsNegationOf(HlslTreeNode node, HlslTreeNode value)
    {
        return node is NegateOperation negated && ReferenceEquals(negated.Value, value);
    }

    private static bool IsNotNegative(HlslTreeNode condition, HlslTreeNode value)
    {
        // sge q, -q: the value is at least its own negation.
        if (condition is SignGreaterOrEqualOperation greaterOrEqual)
        {
            return ReferenceEquals(greaterOrEqual.Inputs[0], value)
                && (IsNegationOf(greaterOrEqual.Inputs[1], value)
                    || ConstantMatcher.IsZero(greaterOrEqual.Inputs[1]));
        }
        // The sge spelling, already reduced to step(-q, q) or step(0, q).
        if (condition is StepOperation step)
        {
            return ReferenceEquals(step.Value, value)
                && (IsNegationOf(step.Edge, value) || ConstantMatcher.IsZero(step.Edge));
        }
        if (condition is GreaterEqualOperation greaterEqual)
        {
            return ReferenceEquals(greaterEqual.Source0, value)
                && (IsNegationOf(greaterEqual.Source1, value)
                    || ConstantMatcher.IsZero(greaterEqual.Source1));
        }
        return condition is ComparisonNode compare
            && compare.Comparison == IfComparison.GE
            && ReferenceEquals(compare.Left, value)
            && (IsNegationOf(compare.Right, value)
                || ConstantMatcher.IsZero(compare.Right));
    }
}
