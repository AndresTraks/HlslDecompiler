namespace HlslDecompiler.Hlsl.TemplateMatch;

/// <summary>
/// A set comparison of a value with its negation is its sign: `(-a < a) ? 1 :
/// 0` is `slt 0, a`, `a > 0 ? 1 : 0`, and `-a >= a` is `sge 0, a`, `a <= 0`. Not of a fraction:
/// `slt -frc, frc` is part of a truncation, which an earlier pass over the
/// statement may not yet see whole.
/// </summary>
public class SetComparisonSignTemplate : INodeTemplate
{
    public bool Match(HlslTreeNode node)
    {
        return node is SignLessOperation or SignGreaterOrEqualOperation
            && node.Inputs[0] is NegateOperation { Value: not (AbsoluteOperation or FractionalOperation) } negated
            && NodeGrouper.AreNodesEquivalent(negated.Value, node.Inputs[1])
            && !HasMirror(node.Inputs[1]) && !HasMirror(negated.Value);
    }

    // `slt a, -a` beside it: the pair is sign(a), or part of a truncation.
    private static bool HasMirror(HlslTreeNode value)
    {
        foreach (HlslTreeNode reader in value.Outputs)
        {
            if (reader is SignLessOperation mirror && ReferenceEquals(mirror.Inputs[0], value)
                && mirror.Inputs[1] is NegateOperation negated
                && NodeGrouper.AreNodesEquivalent(negated.Value, value))
            {
                return true;
            }
        }
        return false;
    }

    public HlslTreeNode Reduce(HlslTreeNode node)
    {
        // The constant first, as fxc writes `a > 0 ? 1 : 0` back: `slt 0, a`.
        return node is SignLessOperation
            ? new SignLessOperation(new ConstantNode(0f), node.Inputs[1])
            : new SignGreaterOrEqualOperation(new ConstantNode(0f), node.Inputs[1]);
    }
}
