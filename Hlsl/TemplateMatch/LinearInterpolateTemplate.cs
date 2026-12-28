using System.Linq;
using HlslDecompiler.DirectXShaderModel;

namespace HlslDecompiler.Hlsl.TemplateMatch;

/// <summary>
/// Recovers lerp(a, b, s) from DXBC's `s * (b - a) + a` (SM3 has lrp).
/// </summary>
public class LinearInterpolateTemplate : NodeTemplate<AddOperation>
{
    public override bool Match(HlslTreeNode node)
    {
        return node is AddOperation add && TryGetContext(add) != null;
    }

    public override HlslTreeNode Reduce(AddOperation node)
    {
        var (amount, to, from) = TryGetContext(node).Value;
        return new LinearInterpolateOperation(amount, to, from);
    }

    private static (HlslTreeNode Amount, HlslTreeNode To, HlslTreeNode From)? TryGetContext(
        AddOperation add)
    {
        var context = TryGetContext(add.Addend1, add.Addend2) ?? TryGetContext(add.Addend2, add.Addend1);
        return context != null && IsOneLaneOfMad(add, context.Value.From) ? null : context;
    }

    /// <summary>
    /// A lane of a mad whose other lanes share its factor and add something else:
    /// `mad r2.xyzw, r2.xyzw, (1 - r0.w).xxxx, r0.xyzw` is `c * (1 - acc.w) + acc`,
    /// a lerp in w alone. Taken as one, it split the vector into
    /// `float4(c.xyz * (1 - acc.w) + acc.xyz, lerp(acc.w, 1, c.w))`.
    /// </summary>
    private static bool IsOneLaneOfMad(AddOperation add, HlslTreeNode from)
    {
        if (add.SourceInstruction == 0)
        {
            return false;
        }
        foreach (HlslTreeNode factor in add.Inputs.OfType<MultiplyOperation>().SelectMany(product => product.Inputs))
        {
            foreach (HlslTreeNode product in factor.Outputs.OfType<MultiplyOperation>())
            {
                foreach (AddOperation lane in product.Outputs.OfType<AddOperation>())
                {
                    if (!ReferenceEquals(lane, add) && HlslTreeNode.IsSameInstruction(lane, add)
                        && !lane.Inputs.Contains(from))
                    {
                        return true;
                    }
                }
            }
        }
        return false;
    }

    // `amount * (to - from)` beside the same `from` it took away.
    private static (HlslTreeNode Amount, HlslTreeNode To, HlslTreeNode From)? TryGetContext(
        HlslTreeNode scaled, HlslTreeNode from)
    {
        if (scaled is not MultiplyOperation multiply)
        {
            return null;
        }
        // A `to` of 0 was folded away: `amount * -from + from`.
        if (multiply.Factor2 is NegateOperation negated2 && IsSameValue(negated2.Value, from))
        {
            return (multiply.Factor1, new ConstantNode(0f), from);
        }
        if (multiply.Factor1 is NegateOperation negated1 && IsSameValue(negated1.Value, from))
        {
            return (multiply.Factor2, new ConstantNode(0f), from);
        }
        if (multiply.Factor2 is SubtractOperation difference2
            && IsSameValue(difference2.Subtrahend, from))
        {
            return (multiply.Factor1, difference2.Minuend, from);
        }
        if (multiply.Factor1 is SubtractOperation difference1
            && IsSameValue(difference1.Subtrahend, from))
        {
            return (multiply.Factor2, difference1.Minuend, from);
        }
        // A `from` that is a product, taken away by a mad of one factor negated:
        // `mad r2, r0, -r1, c9` beside `mul r0, r0, r1`.
        return ToBesideNegatedProduct(multiply.Factor2, from) is HlslTreeNode to2
            ? (multiply.Factor1, to2, from)
            : ToBesideNegatedProduct(multiply.Factor1, from) is HlslTreeNode to1
            ? (multiply.Factor2, to1, from)
            : null;
    }

    /// <summary>
    /// The same value, or two reads of one read-only register through the same
    /// index: each operand of `mad r0, r0, l(0.25), v[r1.x][1]` after `mad r0, r0,
    /// l(1/3), -v[r1.x][1]` builds its own `patch[id].normal`.
    /// </summary>
    private static bool IsSameValue(HlslTreeNode a, HlslTreeNode b)
    {
        return ReferenceEquals(a, b)
            || a is RelativeAddressNode readA && b is RelativeAddressNode readB
                && readA.RegisterComponentKey.Equals(readB.RegisterComponentKey)
                && readA.RegisterComponentKey.RegisterKey is D3D10RegisterKey
                {
                    OperandType: OperandType.Input or OperandType.InputControlPoint or OperandType.InputPatchConstant
                        or OperandType.OutputControlPoint or OperandType.ConstantBuffer or OperandType.ImmediateConstantBuffer
                }
                && readA.Inputs.Count == readB.Inputs.Count
                && readA.Inputs.Zip(readB.Inputs).All(pair => ReferenceEquals(pair.First, pair.Second))
                && readA.IndexAddend == readB.IndexAddend
                && readA.IndexCountsElements == readB.IndexCountsElements;
    }

    // `x * -y + to` where from is `x * y`: the `to`. A literal y is negated
    // already (`-2 * x + to` beside `2 * x`).
    private static HlslTreeNode ToBesideNegatedProduct(HlslTreeNode difference, HlslTreeNode from)
    {
        if (difference is not AddOperation sum || from is not MultiplyOperation product)
        {
            return null;
        }
        if (IsNegatedProduct(sum.Addend1, product))
        {
            return sum.Addend2;
        }
        return IsNegatedProduct(sum.Addend2, product) ? sum.Addend1 : null;
    }

    private static bool IsNegatedProduct(HlslTreeNode node, MultiplyOperation product)
    {
        if (node is not MultiplyOperation negatedProduct)
        {
            return false;
        }
        HlslTreeNode a = negatedProduct.Factor1, b = negatedProduct.Factor2;
        HlslTreeNode x = product.Factor1, y = product.Factor2;
        // A literal factor is negated by folding: `-2 * x` beside `2 * x`.
        static bool IsNegatedLiteral(HlslTreeNode negated, HlslTreeNode literal)
            => negated is ConstantNode n && literal is ConstantNode l && n.Value == -l.Value && l.Value != 0;
        return IsNegatedLiteral(a, x) && ReferenceEquals(b, y)
            || IsNegatedLiteral(b, y) && ReferenceEquals(a, x)
            || IsNegatedLiteral(a, y) && ReferenceEquals(b, x)
            || IsNegatedLiteral(b, x) && ReferenceEquals(a, y)
            || a is NegateOperation na && (ReferenceEquals(na.Value, x) && ReferenceEquals(b, y)
                || ReferenceEquals(na.Value, y) && ReferenceEquals(b, x))
            || b is NegateOperation nb && (ReferenceEquals(nb.Value, y) && ReferenceEquals(a, x)
                || ReferenceEquals(nb.Value, x) && ReferenceEquals(a, y));
    }
}
