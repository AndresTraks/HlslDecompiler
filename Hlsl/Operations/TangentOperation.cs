namespace HlslDecompiler.Hlsl;

/// <summary>
/// HLSL's tan, which fxc writes as sin(x) / cos(x).
/// </summary>
public class TangentOperation : ConsumerOperation
{
    public TangentOperation(HlslTreeNode value)
    {
        AddInput(value);
    }

    public override string Mnemonic => "tan";
}
