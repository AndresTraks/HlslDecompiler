namespace HlslDecompiler.Hlsl;

/// <summary>
/// SM5 coarse (per quad) or fine (per pixel) derivative; SM4 leaves it unspecified.
/// SM5's ddx is the coarse one (fxc emits deriv_rtx_coarse for both spellings),
/// so coarse is written plain.
/// </summary>
public enum DerivativePrecision
{
    Unspecified,
    Coarse,
    Fine,
}

public class PartialDerivativeXOperation : ConsumerOperation
{
    public PartialDerivativeXOperation(HlslTreeNode value,
        DerivativePrecision precision = DerivativePrecision.Unspecified)
    {
        AddInput(value);
        Precision = precision;
    }

    public DerivativePrecision Precision { get; }

    public override string Mnemonic => Precision switch
    {
        DerivativePrecision.Coarse => "ddx",
        DerivativePrecision.Fine => "ddx_fine",
        _ => "ddx",
    };
}
