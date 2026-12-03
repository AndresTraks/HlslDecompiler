namespace HlslDecompiler.Hlsl;

/// <summary>
/// CheckAccessFullyMapped(status): a mask, true where the access a tiled-resource
/// status came from touched only mapped tiles.
/// </summary>
public class CheckAccessFullyMappedOperation : ConsumerOperation
{
    public CheckAccessFullyMappedOperation(HlslTreeNode status)
    {
        AddInput(status);
    }

    public override string Mnemonic => "CheckAccessFullyMapped";
}
