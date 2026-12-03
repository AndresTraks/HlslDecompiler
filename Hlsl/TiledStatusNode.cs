using System.Collections.Generic;

namespace HlslDecompiler.Hlsl;

/// <summary>
/// The status a tiled-resource access (`sample_l_s`, `ld_s`, ...) writes beside its
/// texel, HLSL's `out uint status` argument. Its inputs are the access's components,
/// so the call is reached through it, named first and ordered before its readers.
/// </summary>
public class TiledStatusNode : HlslTreeNode
{
    public TiledStatusNode(IEnumerable<HlslTreeNode> access, int number)
    {
        Number = number;
        foreach (HlslTreeNode component in access)
        {
            AddInput(component);
        }
    }

    /// <summary>Which status of the shader, in instruction order.</summary>
    public int Number { get; }

    /// <summary>The out variable, set where the call is named.</summary>
    public TempVariableNode NamedAs { get; set; }

    /// <summary>The status an access component writes, or null.</summary>
    public static TiledStatusNode Of(HlslTreeNode node)
    {
        return node switch
        {
            TextureLoadOutputNode sample => sample.Status,
            ResourceLoadNode load => load.Status,
            LoadStructuredNode load => load.Status,
            _ => null,
        };
    }

    public override string ToString()
    {
        return "status(" + string.Join(", ", Inputs) + ")";
    }
}
