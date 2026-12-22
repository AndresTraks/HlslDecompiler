namespace HlslDecompiler.Hlsl.TemplateMatch;

/// <summary>
/// A structured load at a byte offset fxc computed with another lane's offset
/// in one instruction, `ishl r0.yz, gt.xxyx, l(0, 2, 2, 0)`, and that the
/// finalizer named because it is read past a barrier: the load reads the
/// shift itself, so the offset reads as the index it scales, `g0[x][gt.y]`,
/// not `int t0 = gt.y * 4; g0[x][t0 / 4]`. The resolver lets only a value
/// through that nothing between could change.
/// </summary>
public class ScaledOffsetReadTemplate(TemplateMatcher templateMatcher) : NodeTemplate<LoadStructuredNode>
{
    public override bool Match(HlslTreeNode node)
    {
        return node is LoadStructuredNode { ByteOffset: TempVariableNode, VectorLane: < 0 } load
            && Scaled(load.ByteOffset) != null;
    }

    public override HlslTreeNode Reduce(LoadStructuredNode node)
    {
        // A copy: the variable's own value read here would keep its assignment.
        HlslTreeNode scaled = Scaled(node.ByteOffset);
        return node.CloneReading([node.Address, scaled.CloneReading(scaled.Inputs), node.Value]);
    }

    private HlslTreeNode Scaled(HlslTreeNode offset)
    {
        HlslTreeNode value = templateMatcher.TempResolver is { } resolver ? resolver.Resolve(offset) : offset;
        // Only a dword index, which the offset decodes to whole; `k * 8` reads
        // `/ 4` anyway, and copying it beside the variable names it twice.
        return value is ShiftLeftOperation { Amount: ConstantNode { IntegerValue: 2 } }
            or MultiplyOperation { Factor1: ConstantNode { IntegerValue: 4 } }
            or MultiplyOperation { Factor2: ConstantNode { IntegerValue: 4 } }
            ? value
            : null;
    }
}
