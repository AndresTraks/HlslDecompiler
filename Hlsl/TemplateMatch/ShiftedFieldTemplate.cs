namespace HlslDecompiler.Hlsl.TemplateMatch;

/// <summary>
/// Packs as the source wrote them: `lo | (hi << 16)`, where lo fits below the
/// shift, is an add of disjoint bits to fxc, which makes it one
/// `imad hi, 0x10000, lo`. Written back as the or of a shift.
/// Only where the low addend's bits are known, which also makes the add an
/// integer one, and for a shift of a byte or more.
/// </summary>
public class ShiftedFieldTemplate : NodeTemplate<AddOperation>
{
    public override bool Match(HlslTreeNode node)
    {
        return node is AddOperation add && Split(add) != null;
    }

    public override HlslTreeNode Reduce(AddOperation node)
    {
        (HlslTreeNode high, int shift, HlslTreeNode low) = Split(node).Value;
        return new BitwiseOrOperation(low, new ShiftLeftOperation(high, new ConstantNode(shift)));
    }

    private static (HlslTreeNode High, int Shift, HlslTreeNode Low)? Split(AddOperation add)
    {
        foreach ((HlslTreeNode product, HlslTreeNode low) in new[] { (add.Addend1, add.Addend2), (add.Addend2, add.Addend1) })
        {
            if (product is not MultiplyOperation multiply)
            {
                continue;
            }
            foreach ((HlslTreeNode high, HlslTreeNode factor) in new[] { (multiply.Factor1, multiply.Factor2), (multiply.Factor2, multiply.Factor1) })
            {
                if (factor is ConstantNode { IntegerValue: int scale } && scale > 1 && (scale & (scale - 1)) == 0
                    && high is not ConstantNode && low is not ConstantNode)
                {
                    // A field, not arithmetic: `2 * i + 1` stays as it is.
                    int shift = System.Numerics.BitOperations.Log2((uint)scale);
                    if (shift < 8)
                    {
                        continue;
                    }
                    int bits = NodeCompiler.PossibleBits(low);
                    if (bits != -1 && bits != 0 && ((uint)bits >> shift) == 0)
                    {
                        return (high, shift, low);
                    }
                }
            }
        }
        return null;
    }
}
