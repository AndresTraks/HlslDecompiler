using HlslDecompiler.DirectXShaderModel;

namespace HlslDecompiler.Hlsl.TemplateMatch;

/// <summary>
/// `a < b && c < d` in shader model 2 and 3, which has no booleans: fxc builds
/// a mask of 0 and -1 out of cmps, `cmp m, a - b, 0, -1` for a < b, then
/// `cmp m, c - d, 0, m` to and another test into it (or `cmp m, x, -1, m` to or
/// one in), and selects by the mask at the end, `cmp r, m, 1, 0`. That last
/// select over a mask of two tests or more is the select by the condition:
/// `(a >= b || c >= d) ? 1 : 0`, which an if or a loop then reads as a test.
/// </summary>
public class ShaderModel3LogicalMaskTemplate : NodeTemplate<CompareOperation>
{
    public override bool Match(HlslTreeNode node)
    {
        return node is CompareOperation select && TryReduce(select) != null;
    }

    public override HlslTreeNode Reduce(CompareOperation node)
    {
        return TryReduce(node);
    }

    internal static HlslTreeNode TryReduce(CompareOperation select)
    {
        // Taken where the mask is 0, where the condition fails, or where it is -1.
        bool takenWhereFalse;
        HlslTreeNode taken;
        if (IsZero(select.LessValue) && select.GreaterEqualValue is ConstantNode whereFalse && !IsZero(whereFalse))
        {
            (takenWhereFalse, taken) = (true, whereFalse);
        }
        else if (IsZero(select.GreaterEqualValue) && select.LessValue is ConstantNode whereTrue && !IsZero(whereTrue))
        {
            (takenWhereFalse, taken) = (false, whereTrue);
        }
        else
        {
            return null;
        }
        if (float.IsNaN(((ConstantNode)taken).Value)
            || Condition(select.Value) is not HlslTreeNode condition
            || condition is not (LogicalAndOperation or LogicalOrOperation))
        {
            return null;
        }
        return new MoveConditionalOperation(
            takenWhereFalse ? Inverted(condition) : condition, taken, new ConstantNode(0));
    }

    // The condition a mask of 0 and -1 is true for, or null.
    private static HlslTreeNode Condition(HlslTreeNode mask)
    {
        if (mask is not CompareOperation cmp)
        {
            return null;
        }
        HlslTreeNode atLeastZero = cmp.GreaterEqualValue;
        HlslTreeNode belowZero = cmp.LessValue;
        if (IsMinusOne(atLeastZero) && IsZero(belowZero))
        {
            return Test(cmp.Value, IfComparison.GE);
        }
        if (IsZero(atLeastZero) && IsMinusOne(belowZero))
        {
            return Test(cmp.Value, IfComparison.LT);
        }
        if (IsZero(atLeastZero) && Condition(belowZero) is HlslTreeNode andBelow)
        {
            return new LogicalAndOperation(Test(cmp.Value, IfComparison.LT), andBelow);
        }
        if (IsZero(belowZero) && Condition(atLeastZero) is HlslTreeNode andAtLeast)
        {
            return new LogicalAndOperation(Test(cmp.Value, IfComparison.GE), andAtLeast);
        }
        if (IsMinusOne(atLeastZero) && Condition(belowZero) is HlslTreeNode orBelow)
        {
            return new LogicalOrOperation(Test(cmp.Value, IfComparison.GE), orBelow);
        }
        if (IsMinusOne(belowZero) && Condition(atLeastZero) is HlslTreeNode orAtLeast)
        {
            return new LogicalOrOperation(Test(cmp.Value, IfComparison.LT), orAtLeast);
        }
        return null;
    }

    // `v >= 0` or `v < 0`, as the comparison fxc made the difference of.
    private static ComparisonNode Test(HlslTreeNode value, IfComparison comparison)
    {
        return value switch
        {
            SubtractOperation difference => new ComparisonNode(difference.Minuend, difference.Subtrahend, comparison),
            NegateOperation negated => new ComparisonNode(negated.Value, new ConstantNode(0),
                comparison == IfComparison.GE ? IfComparison.LE : IfComparison.GT),
            _ => new ComparisonNode(value, new ConstantNode(0), comparison),
        };
    }

    /// <summary>
    /// The opposite of a comparison, or of ands and ors of them by De Morgan;
    /// null for anything else. As ComparisonNode.Inverted, for float
    /// comparisons that fxc compiled from either spelling.
    /// </summary>
    internal static HlslTreeNode Inverted(HlslTreeNode condition)
    {
        return condition switch
        {
            ComparisonNode comparison => comparison.Inverted(),
            LogicalAndOperation both when Inverted(both.Inputs[0]) is HlslTreeNode a && Inverted(both.Inputs[1]) is HlslTreeNode b
                => new LogicalOrOperation(a, b),
            LogicalOrOperation either when Inverted(either.Inputs[0]) is HlslTreeNode a && Inverted(either.Inputs[1]) is HlslTreeNode b
                => new LogicalAndOperation(a, b),
            _ => null,
        };
    }

    private static bool IsZero(HlslTreeNode node) => node is ConstantNode { Value: 0 };

    private static bool IsMinusOne(HlslTreeNode node) => node is ConstantNode { Value: -1 };
}
