using HlslDecompiler.DirectXShaderModel;

namespace HlslDecompiler.Hlsl.TemplateMatch;

/// <summary>
/// A lerp by an slt or sge result, always exactly 0 or 1, is a select:
/// `lerp(1 - t, t, (t < 0.5) ? 1 : 0)` is `t < 0.5 ? t : 1 - t`. vs_1_x has
/// no select, so fxc writes a ternary as such a mad.
/// </summary>
public class SetComparisonLerpTemplate : NodeTemplate<LinearInterpolateOperation>
{
    public override bool Match(HlslTreeNode node)
    {
        return node is LinearInterpolateOperation { Amount: SignLessOperation or SignGreaterOrEqualOperation };
    }

    public override HlslTreeNode Reduce(LinearInterpolateOperation node)
    {
        var set = (Operation)node.Amount;
        var comparison = set is SignLessOperation ? IfComparison.LT : IfComparison.GE;
        return new MoveConditionalOperation(
            new ComparisonNode(set.Inputs[0], set.Inputs[1], comparison), node.Value1, node.Value2);
    }
}
