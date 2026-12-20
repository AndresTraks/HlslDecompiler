using System.Collections.Generic;

namespace HlslDecompiler.Hlsl.TemplateMatch;

public class LengthTemplate : IGroupTemplate
{
    public IGroupContext Match(HlslTreeNode node)
    {
        if (node is SquareRootOperation sqrt)
        {
            // An rsq can carry its abs in the source modifier, so `rsqrt(dot(v, v))`
            // reaches here as sqrt(abs(dot)). A dot of a vector with itself is never
            // negative, so the abs says nothing.
            HlslTreeNode value = sqrt.Value is AbsoluteOperation { Value: DotProductOperation absDot }
                ? absDot
                : sqrt.Value;
            if (value is DotProductOperation dot && NodeGrouper.AreNodesEquivalent(dot.X, dot.Y))
            {
                return new LengthContext(new GroupNode(new List<HlslTreeNode>(dot.X.Inputs).ToArray()))
                {
                    IsReciprocalRoot = sqrt.IsReciprocalRoot,
                };
            }
        }
        return null;
    }

    public HlslTreeNode Reduce(HlslTreeNode node, IGroupContext groupContext)
    {
        var lengthContext = groupContext as LengthContext;
        return new LengthOperation(lengthContext.Value) { IsReciprocalRoot = lengthContext.IsReciprocalRoot };
    }
}
