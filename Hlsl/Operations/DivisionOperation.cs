namespace HlslDecompiler.Hlsl;

public class DivisionOperation : Operation
{
    public DivisionOperation(HlslTreeNode dividend, HlslTreeNode divisor)
    {
        AddInput(dividend);
        AddInput(divisor);
    }

    public HlslTreeNode Dividend => Inputs[0];
    public HlslTreeNode Divisor => Inputs[1];

    /// <summary>A signed integer / recovered from fxc's expansion; see ModuloOperation.</summary>
    public bool IsSigned { get; init; }

    /// <summary>
    /// Parsed from a divide instruction, whose 1 / b fxc writes only for a source
    /// reciprocal: a / b compiles to one divide.
    /// </summary>
    public bool IsDivideInstruction { get; init; }

    protected override bool IsUnsignedVariant => !IsSigned;

    public override string Mnemonic => "div";
}
