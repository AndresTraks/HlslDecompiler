namespace HlslDecompiler.Hlsl;

/// <summary>
/// HLSL's `fwidth`, which fxc writes as `abs(ddx(x)) + abs(ddy(x))`.
/// </summary>
public class FilterWidthOperation : ConsumerOperation
{
    public FilterWidthOperation(HlslTreeNode value)
    {
        AddInput(value);
    }

    public override string Mnemonic => "fwidth";
}
