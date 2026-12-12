namespace HlslDecompiler.Hlsl;

/// <summary>
/// HLSL's tanh, which fxc writes as (exp(x) - exp(-x)) / (exp(x) + exp(-x)).
/// </summary>
public class HyperbolicTangentOperation : ConsumerOperation
{
    public HyperbolicTangentOperation(HlslTreeNode value)
    {
        AddInput(value);
    }

    public override string Mnemonic => "tanh";
}
