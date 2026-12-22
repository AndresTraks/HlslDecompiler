using HlslDecompiler.DirectXShaderModel;

namespace HlslDecompiler.Hlsl.TemplateMatch;

/// <summary>
/// A select of a nonzero constant by a condition, tested against zero, `(c ? 1
/// : 0) != 0`, is the condition: a shader model 3 loop breaks on the mask
/// select ShaderModel3LogicalMaskTemplate reads, as `break_ne r, -r`. Only
/// `!= 0`, as SetComparisonTestedTemplate.
/// </summary>
public class SelectTestedTemplate(TemplateMatcher templateMatcher) : NodeTemplate<ComparisonNode>
{
    public override bool Match(HlslTreeNode node)
    {
        return node is ComparisonNode { Comparison: IfComparison.NE, IsInteger: false } comparison
            && Select(comparison.Left) is MoveConditionalOperation select
            && (ConstantMatcher.IsZero(comparison.Right)
                || comparison.Right is NegateOperation { Value: HlslTreeNode negated }
                    && (ReferenceEquals(negated, comparison.Left) || NodeGrouper.AreNodesEquivalent(negated, comparison.Left)));
    }

    public override HlslTreeNode Reduce(ComparisonNode node)
    {
        return Select(node.Left).Condition;
    }

    private MoveConditionalOperation Select(HlslTreeNode node)
    {
        HlslTreeNode value = templateMatcher.TempResolver is { } resolver ? resolver.Resolve(node) : node;
        // A variable's value is as it was assigned, before any template.
        if (value is CompareOperation mask)
        {
            value = ShaderModel3LogicalMaskTemplate.TryReduce(mask) ?? value;
        }
        return value is MoveConditionalOperation
        {
            Condition: LogicalAndOperation or LogicalOrOperation,
            Source1: ConstantNode { Value: not 0 and not float.NaN },
            Source2: ConstantNode { Value: 0 },
        } select
            ? select
            : null;
    }
}
