using HlslDecompiler.DirectXShaderModel;

namespace HlslDecompiler.Hlsl.TemplateMatch;

/// <summary>
/// A select on a comparison of two constants is the side it always takes. An
/// unrolled fork phase reads its instance as a constant, so fxc's
/// `ult r0.w, vForkInstanceID.x, l(1)` came out as `patch[3 < 1 ? 1 : 0]`.
/// </summary>
public class SelectConstantConditionTemplate : NodeTemplate<MoveConditionalOperation>
{
    public override bool Match(HlslTreeNode node)
    {
        return node is MoveConditionalOperation { Condition: ComparisonNode condition }
            && Evaluate(condition) != null;
    }

    public override HlslTreeNode Reduce(MoveConditionalOperation node)
    {
        return Evaluate((ComparisonNode)node.Condition).Value ? node.Source1 : node.Source2;
    }

    private static bool? Evaluate(ComparisonNode condition)
    {
        if (condition is not { Left: ConstantNode left, Right: ConstantNode right, IsBitsTest: false })
        {
            return null;
        }
        if (condition.IsInteger)
        {
            if (left.IntegerValue is not int a || right.IntegerValue is not int b)
            {
                return null;
            }
            int order = condition.IsUnsigned ? ((uint)a).CompareTo((uint)b) : a.CompareTo(b);
            return Holds(condition.Comparison, order);
        }
        if (float.IsNaN(left.Value) || float.IsNaN(right.Value))
        {
            return null;
        }
        return Holds(condition.Comparison, left.Value.CompareTo(right.Value));
    }

    private static bool? Holds(IfComparison comparison, int order)
    {
        return comparison switch
        {
            IfComparison.GT => order > 0,
            IfComparison.GE => order >= 0,
            IfComparison.LT => order < 0,
            IfComparison.LE => order <= 0,
            IfComparison.EQ => order == 0,
            IfComparison.NE => order != 0,
            _ => null,
        };
    }
}
