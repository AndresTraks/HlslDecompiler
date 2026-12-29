namespace HlslDecompiler.Hlsl;

public class AddOperation : Operation
{
    public AddOperation(HlslTreeNode addend1, HlslTreeNode addend2)
    {
        AddInput(addend1);
        AddInput(addend2);
    }

    public HlslTreeNode Addend1 => Inputs[0];
    public HlslTreeNode Addend2 => Inputs[1];

    /// <summary>
    /// One lane of a register read with a value added, named with the read's other
    /// lanes as one vector: `v + float3(0, h, 0)`, fxc's zeros folded away.
    /// </summary>
    public bool IsLaneOfARead { get; set; }

    public override string Mnemonic => "add";
}
