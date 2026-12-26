using HlslDecompiler.DirectXShaderModel;

namespace HlslDecompiler.Hlsl.TemplateMatch;

/// <summary>
/// `x == 0`, which vertex shader model 3 writes as `-abs(x) >= abs(x)`: sge
/// yields 1 or 0 and if_ge branches. `x != 0` is `-abs(x) < abs(x)`, by slt
/// and if_lt. The absolute value may sit in a temp,
/// read through the matcher's TempResolver; the two abs modifiers of a direct
/// operand read are separate nodes, compared by equivalence.
/// </summary>
public class CompareAbsoluteEqualityTemplate : INodeTemplate
{
    private readonly TemplateMatcher _templateMatcher;

    public CompareAbsoluteEqualityTemplate(TemplateMatcher templateMatcher)
    {
        _templateMatcher = templateMatcher;
    }

    public bool Match(HlslTreeNode node)
    {
        return TryGetValue(node, out _, out _) != null;
    }

    public HlslTreeNode Reduce(HlslTreeNode node)
    {
        HlslTreeNode value = TryGetValue(node, out bool isSelect, out IfComparison test);
        if (value == null)
        {
            return null;
        }
        var comparison = new ComparisonNode(value, new ConstantNode(0), test);
        if (isSelect)
        {
            return new MoveConditionalOperation(comparison, new ConstantNode(1f), new ConstantNode(0f));
        }
        return comparison;
    }

    /// <summary>
    /// The x of `x == 0` (or `!=`, or a sign test), for sge(-abs(x), abs(x)),
    /// if_ge(-abs(x), abs(x)) and the like; null for anything else.
    /// </summary>
    private HlslTreeNode TryGetValue(HlslTreeNode node, out bool isSelect, out IfComparison test)
    {
        HlslTreeNode left;
        HlslTreeNode right;
        bool less;
        switch (node)
        {
            case SignGreaterOrEqualOperation or SignLessOperation:
                isSelect = true;
                less = node is SignLessOperation;
                left = node.Inputs[0];
                right = node.Inputs[1];
                break;
            case ComparisonNode { Comparison: IfComparison.GE or IfComparison.LT, IsInteger: false } comparison:
                isSelect = false;
                less = comparison.Comparison == IfComparison.LT;
                left = comparison.Left;
                right = comparison.Right;
                break;
            default:
                isSelect = false;
                test = IfComparison.None;
                return null;
        }
        test = less ? IfComparison.NE : IfComparison.EQ;
        if (left is not NegateOperation negated)
        {
            return null;
        }
        if (TryGetAbsolute(negated.Value, out AbsoluteOperation abs1) is false
            || TryGetAbsolute(right, out AbsoluteOperation abs2) is false
            || !NodeGrouper.AreNodesEquivalent(abs1.Value, abs2.Value))
        {
            return null;
        }
        return abs1.Value;
    }

    private bool TryGetAbsolute(HlslTreeNode node, out AbsoluteOperation absolute)
    {
        HlslTreeNode resolved = _templateMatcher.TempResolver is { } resolver
            ? resolver.Resolve(node) : node;
        absolute = resolved as AbsoluteOperation;
        return absolute != null;
    }
}
