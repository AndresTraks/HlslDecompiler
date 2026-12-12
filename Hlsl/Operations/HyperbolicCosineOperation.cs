namespace HlslDecompiler.Hlsl;

/// <summary>
/// HLSL's cosh, which fxc writes as (exp(x) + exp(-x)) * 0.5.
/// </summary>
public class HyperbolicCosineOperation : ConsumerOperation
{
    public HyperbolicCosineOperation(HlslTreeNode value)
    {
        AddInput(value);
    }

    public override string Mnemonic => "cosh";
}
