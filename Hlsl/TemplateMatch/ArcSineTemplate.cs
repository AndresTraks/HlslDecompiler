using System;

namespace HlslDecompiler.Hlsl.TemplateMatch;

/// <summary>
/// Recovers asin(x) from `pi/2 - acos(x)`, which is how fxc expands it: the acos
/// polynomial, negated and moved by a quarter turn. The acos template runs first,
/// the children being reduced before the node.
/// </summary>
public class ArcSineTemplate : NodeTemplate<SubtractOperation>
{
    private const float HalfPi = 1.57079637f;

    public override bool Match(HlslTreeNode node)
    {
        return node is SubtractOperation subtract && TryGetValue(subtract) != null;
    }

    public override HlslTreeNode Reduce(SubtractOperation node)
    {
        return new ArcSineOperation(TryGetValue(node));
    }

    private static HlslTreeNode TryGetValue(SubtractOperation subtract)
    {
        return subtract.Minuend is ConstantNode { Value: HalfPi }
            && subtract.Subtrahend is ArcCosineOperation acos
                ? acos.Inputs[0]
                : null;
    }
}
