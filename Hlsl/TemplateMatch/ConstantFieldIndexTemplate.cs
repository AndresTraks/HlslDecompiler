using HlslDecompiler.DirectXShaderModel;

namespace HlslDecompiler.Hlsl.TemplateMatch;

/// <summary>
/// A control point field picked by a constant is that field's own read. An
/// unrolled fork phase reads its instance as a constant, so `vicp[r0.y][r0.x + 1]`
/// with r0.x = (i < 2) & 1 picks one field per instance, and read as a field
/// it groups into a vector with its lanes.
/// </summary>
public class ConstantFieldIndexTemplate : NodeTemplate<RelativeAddressNode>
{
    public override bool Match(HlslTreeNode node)
    {
        return node is RelativeAddressNode
            {
                FieldIndex: ConstantNode { IntegerValue: >= 0 },
                RegisterComponentKey.RegisterKey: D3D10RegisterKey { GSVertex: not null },
            };
    }

    public override HlslTreeNode Reduce(RelativeAddressNode node)
    {
        var key = (D3D10RegisterKey)node.RegisterComponentKey.RegisterKey;
        int field = ((ConstantNode)node.FieldIndex).IntegerValue.Value;
        return new RelativeAddressNode(
            new RegisterComponentKey(key.WithAttribute(key.Number + field), node.ComponentIndex),
            node.Index)
        {
            IndexCountsElements = node.IndexCountsElements,
            IndexAddend = node.IndexAddend,
        };
    }
}
