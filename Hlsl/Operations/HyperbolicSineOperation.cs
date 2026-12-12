namespace HlslDecompiler.Hlsl;

/// <summary>
/// HLSL's sinh, which fxc writes as (exp(x) - exp(-x)) * 0.5.
/// </summary>
public class HyperbolicSineOperation : ConsumerOperation
{
    public HyperbolicSineOperation(HlslTreeNode value)
    {
        AddInput(value);
    }

    public override string Mnemonic => "sinh";
}
