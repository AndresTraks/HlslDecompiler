namespace HlslDecompiler.Hlsl;

/// <summary>
/// HLSL's base-10 `log10`, which fxc writes as `log2(x) * log10(2)`.
/// </summary>
public class Log10Operation : ConsumerOperation
{
    public Log10Operation(HlslTreeNode value)
    {
        AddInput(value);
    }

    public override string Mnemonic => "log10";
}
