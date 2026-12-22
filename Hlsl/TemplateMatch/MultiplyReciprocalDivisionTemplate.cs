using System.Linq;

namespace HlslDecompiler.Hlsl.TemplateMatch;

// a * (1 / b) or a * rcp(b) is a / b (SM3 has no divide). An rcp only when every
// reader multiplies by it; one also read as a value would stay beside the divide.
// A mad's factor is multiplied too: its lanes become multiplies one at a time, and
// asked of the first lanes, the others are mads still (`float4(x * t22, ...,
// z / t21)` for one blend).
public class MultiplyReciprocalDivisionTemplate : NodeTemplate<MultiplyOperation>
{
    public override bool Match(HlslTreeNode node)
    {
        return node is MultiplyOperation multiply
            && (IsReciprocal(multiply.Factor1) || IsReciprocal(multiply.Factor2));
    }

    private static bool IsReciprocal(HlslTreeNode node)
    {
        return node switch
        {
            // A divide instruction's 1 / b was written so: fxc compiles a / b to one
            // divide, and a * (1 / b) rounds differently.
            DivisionOperation division => ConstantMatcher.IsOne(division.Dividend)
                && !division.IsDivideInstruction,
            // An `rsq_pp` of a half dot, a normalize's `v * (1 / length(v))`: the
            // precision is a hint, which the divide's half operands keep. Not any
            // half root: `rsqrt(x) * k.y` stays a lane of `float4(...) * k`.
            ConvertOperation { TargetType: "half", Value: DivisionOperation { Divisor: LengthOperation } halfDivision } =>
                IsReciprocal(halfDivision),
            ReciprocalOperation => node.Outputs.All(reader => reader is MultiplyOperation
                || reader is MultiplyAddOperation mad && !ReferenceEquals(mad.Addend, node)),
            _ => false,
        };
    }

    private static HlslTreeNode Divisor(HlslTreeNode reciprocal)
    {
        return reciprocal switch
        {
            DivisionOperation division => division.Divisor,
            ConvertOperation convert => Divisor(convert.Value),
            _ => ((ReciprocalOperation)reciprocal).Value,
        };
    }

    public override HlslTreeNode Reduce(MultiplyOperation node)
    {
        return IsReciprocal(node.Factor1)
            ? new DivisionOperation(node.Factor2, Divisor(node.Factor1))
            : new DivisionOperation(node.Factor1, Divisor(node.Factor2));
    }
}
