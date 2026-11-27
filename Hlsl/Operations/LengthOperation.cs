namespace HlslDecompiler.Hlsl;

public class LengthOperation : Operation
{
    public LengthOperation(GroupNode node)
    {
        AddInput(node);
    }

    public GroupNode X => Inputs[0] as GroupNode;

    /// <summary>Recovered from an rsq's sqrt: a division by it not taken as normalize is an rsq too.</summary>
    public bool IsReciprocalRoot { get; init; }

    public override string Mnemonic => "length";
}
