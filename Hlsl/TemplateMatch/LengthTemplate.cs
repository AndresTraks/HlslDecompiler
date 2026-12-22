using System;
using System.Collections.Generic;
using System.Linq;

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
            // A `dp3_pp` is a half dot: the half vector's length, as `normalize(v)`
            // of a half3 v is half.
            if (value is ConvertOperation { TargetType: "half", Value: DotProductOperation halfDot })
            {
                value = halfDot;
            }
            if (value is DotProductOperation dot && NodeGrouper.AreNodesEquivalent(dot.X, dot.Y))
            {
                return new LengthContext(new GroupNode(new List<HlslTreeNode>(dot.X.Inputs).ToArray()))
                {
                    IsReciprocalRoot = sqrt.IsReciprocalRoot,
                };
            }
            // A constant lane's square folded out of the dot: `normalize(float3(v,
            // 1))` is `dp3` of (v, 1), read as `dot(v, v) + 1`. Only a lane whose
            // square gives the constant back exactly, and read by this root alone:
            // fxc's sqrt and rsq of one sum (face_forward) would each copy it.
            if (value is AddOperation add && add.Outputs.Distinct(ReferenceEqualityComparer.Instance).Count() == 1)
            {
                for (int side = 0; side < 2; side++)
                {
                    if (add.Inputs[side] is DotProductOperation partial
                        && NodeGrouper.AreNodesEquivalent(partial.X, partial.Y)
                        && add.Inputs[1 - side] is ConstantNode { Value: > 0 } squared
                        && MathF.Sqrt(squared.Value) is float lane && lane * lane == squared.Value)
                    {
                        return new LengthContext(new GroupNode([.. partial.X.Inputs, new ConstantNode(lane)]))
                        {
                            IsReciprocalRoot = sqrt.IsReciprocalRoot,
                            FoldedRadicand = add,
                        };
                    }
                }
            }
        }
        return null;
    }

    public HlslTreeNode Reduce(HlslTreeNode node, IGroupContext groupContext)
    {
        var lengthContext = groupContext as LengthContext;
        return new LengthOperation(lengthContext.Value)
        {
            IsReciprocalRoot = lengthContext.IsReciprocalRoot,
            FoldedRadicand = lengthContext.FoldedRadicand,
        };
    }
}
