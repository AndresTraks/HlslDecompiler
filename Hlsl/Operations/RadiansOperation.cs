namespace HlslDecompiler.Hlsl;

/// <summary>
/// HLSL's `radians`, which fxc writes as a multiply by pi / 180.
/// </summary>
public class RadiansOperation : ConsumerOperation
{
    public RadiansOperation(HlslTreeNode value)
    {
        AddInput(value);
    }

    public override string Mnemonic => "radians";
}
