using HlslDecompiler.DirectXShaderModel;

namespace HlslDecompiler.Hlsl;

/// <summary>
/// A resource of an array picked at run time: shader model 5.1's `T0[r0.w + 1]`,
/// `cascades[index]`. Its register is the array's element at the immediate, so
/// what looks a resource up by register finds the array; the index is its input.
/// </summary>
public sealed class IndexedResourceNode : RegisterInputNode
{
    public IndexedResourceNode(RegisterComponentKey registerComponentKey, HlslTreeNode index)
        : base(registerComponentKey)
    {
        AddInput(index);
    }

    // A statement's destination (a store, an atomic): the statement holds the
    // index, so it is no graph edge, which would read it a second time.
    private IndexedResourceNode(RegisterComponentKey registerComponentKey, HlslTreeNode index, bool held)
        : base(registerComponentKey)
    {
        _heldIndex = index;
        _isHeld = held;
    }

    public static IndexedResourceNode Held(RegisterComponentKey registerComponentKey, HlslTreeNode index)
    {
        return new IndexedResourceNode(registerComponentKey, index, held: true);
    }

    private HlslTreeNode _heldIndex;
    private readonly bool _isHeld;

    public HlslTreeNode Index => _isHeld ? _heldIndex : Inputs[0];

    // Marked { nonuniform }: NonUniformResourceIndex(index).
    public bool IsNonUniform { get; set; }

    // As a held slot rewrites it: the index read elsewhere.
    public void SetIndex(HlslTreeNode index)
    {
        if (_isHeld)
        {
            _heldIndex = index;
            return;
        }
        Inputs[0].Outputs.Remove(this);
        Inputs[0] = index;
        index.Outputs.Add(this);
    }

    public override string ToString()
    {
        return $"{RegisterComponentKey}[{Index}]";
    }
}
