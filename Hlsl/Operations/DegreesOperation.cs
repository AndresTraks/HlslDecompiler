namespace HlslDecompiler.Hlsl;

/// <summary>
/// HLSL's `degrees`, which fxc writes as a multiply by 180 / pi.
/// </summary>
public class DegreesOperation : ConsumerOperation
{
    public DegreesOperation(HlslTreeNode value)
    {
        AddInput(value);
    }

    public override string Mnemonic => "degrees";
}
