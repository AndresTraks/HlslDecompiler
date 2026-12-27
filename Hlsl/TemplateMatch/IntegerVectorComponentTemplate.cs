using HlslDecompiler.DirectXShaderModel;
using HlslDecompiler.Hlsl.FlowControl;
using System;
using System.Collections.Generic;
using System.Linq;

namespace HlslDecompiler.Hlsl.TemplateMatch;

/// <summary>
/// An integer vector read at a computed index (`v[i]`), which fxc writes as an
/// or of per-component masks derived from i. The masks vary, so instead of
/// matching shape the or is evaluated for every index with stand-in component
/// values; it is the subscript if each index yields its own component.
/// </summary>
public class IntegerVectorComponentTemplate : NodeTemplate<BitwiseOrOperation>
{
    // Two sets, so a mask agreeing with one by chance is not taken for a selection.
    private static readonly int[][] StandIns =
    [
        [0x13579BDF, 0x2468ACE0, 0x0F1E2D3C, 0x7A6B5C4D],
        [unchecked((int)0xFEDCBA98), 0x01234567, 0x55AA33CC, unchecked((int)0x8001F00F)],
    ];

    // Only the outermost or: a partial or (`(y & m1) | (x & m0)`) would match as
    // a subscript of a shorter vector, which differs out of range.
    public override bool Match(HlslTreeNode node)
    {
        return node is BitwiseOrOperation
            && !node.Outputs.Any(output => output is BitwiseOrOperation)
            && Find(node) != null;
    }

    public override HlslTreeNode Reduce(BitwiseOrOperation node)
    {
        (HlslTreeNode[] vector, HlslTreeNode index) = Find(node).Value;
        return new VectorComponentNode(new GroupNode(vector), index);
    }

    private static (HlslTreeNode[], HlslTreeNode)? Find(HlslTreeNode or)
    {
        var reads = new List<HlslTreeNode>();
        var others = new List<HlslTreeNode>();
        if (!CollectLeaves(or, reads, others, HlslTreeNode.NewNodeSet()) || reads.Count == 0)
        {
            return null;
        }
        if (reads.Any(read => !IsSameRegister(read, reads[0])))
        {
            return null;
        }
        int width = reads.Max(Lane) + 1;
        var vector = new HlslTreeNode[width];
        foreach (HlslTreeNode read in reads)
        {
            vector[Lane(read)] = read;
        }
        if (width < 2 || vector.Any(read => read == null))
        {
            return null;
        }
        HlslTreeNode index = others.FirstOrDefault();
        if (index == null || others.Any(other => !IsSameValue(other, index)))
        {
            return null;
        }
        foreach (int[] standIns in StandIns)
        {
            for (int component = 0; component < width; component++)
            {
                int? value = Evaluate(or, node => IsLaneRead(node) && IsSameRegister(node, reads[0])
                    ? standIns[Lane(node)]
                    : IsSameValue(node, index) ? component : null);
                if (value != standIns[component])
                {
                    return null;
                }
            }
        }
        return (vector, index);
    }

    // A lane of an input or constant register, or of a constant buffer element
    // read at a computed index (`visible[id >> 7]`, `cb0[r0.y + 0]`).
    private static bool IsLaneRead(HlslTreeNode node)
    {
        return node switch
        {
            RegisterInputNode read => read.RegisterComponentKey.RegisterKey is D3D10RegisterKey
                { OperandType: OperandType.Input or OperandType.ConstantBuffer },
            RelativeAddressNode { FieldIndex: null } read => read.RegisterComponentKey.RegisterKey is D3D10RegisterKey
                { OperandType: OperandType.ConstantBuffer },
            _ => false,
        };
    }

    private static int Lane(HlslTreeNode read)
    {
        return ((IHasComponentIndex)read).ComponentIndex;
    }

    // Lanes of one register, or of one element of an indexed one.
    private static bool IsSameRegister(HlslTreeNode a, HlslTreeNode b)
    {
        return (a, b) switch
        {
            (RegisterInputNode x, RegisterInputNode y)
                => x.RegisterComponentKey.RegisterKey.Equals(y.RegisterComponentKey.RegisterKey),
            (RelativeAddressNode x, RelativeAddressNode y)
                => x.RegisterComponentKey.RegisterKey.Equals(y.RegisterComponentKey.RegisterKey)
                    && ReferenceEquals(x.Index, y.Index),
            _ => false,
        };
    }

    // Leaves: input/constant buffer reads, and others (the index): a value, or a
    // computation of one fxc builds the masks from (`ubfe` of a texel). False
    // where something cannot be evaluated.
    private static bool CollectLeaves(HlslTreeNode node, List<HlslTreeNode> reads,
        List<HlslTreeNode> others, HashSet<HlslTreeNode> seen)
    {
        if (!seen.Add(node))
        {
            return true;
        }
        switch (node)
        {
            case ConstantNode constant:
                return IntegerOf(constant) != null;
            case var read when IsLaneRead(read):
                reads.Add(read);
                return true;
            case TempVariableNode or PhiNode or RegisterInputNode
                or BitFieldExtractOperation or ShiftRightOperation:
                others.Add(node);
                return true;
            case BitwiseAndOperation or BitwiseOrOperation or BitwiseXorOperation
                or AddOperation or SubtractOperation or NegateOperation
                or MoveConditionalOperation or ComparisonNode
                or ConvertOperation { TargetType: "int" or "uint" }:
                return node.Inputs.All(input => CollectLeaves(input, reads, others, seen));
            default:
                return false;
        }
    }

    private static bool IsSameValue(HlslTreeNode a, HlslTreeNode b)
    {
        return ReferenceEquals(a, b)
            || (a is TempVariableNode x && b is TempVariableNode y
                && x.DeclarationIndex != null && x.DeclarationIndex == y.DeclarationIndex
                && x.ComponentIndex == y.ComponentIndex)
            || (a is RegisterInputNode r && b is RegisterInputNode s
                && r.RegisterComponentKey.Equals(s.RegisterComponentKey));
    }

    private static int? IntegerOf(ConstantNode constant)
    {
        if (constant.IntegerValue is int integer)
        {
            return integer;
        }
        return constant.Value == (int)constant.Value ? (int)constant.Value : null;
    }

    // Integer semantics: a comparison is a mask, movc tests for any bit set.
    private static int? Evaluate(HlslTreeNode node, Func<HlslTreeNode, int?> leaf)
    {
        if (leaf(node) is int value)
        {
            return value;
        }
        int? Input(int i) => Evaluate(node.Inputs[i], leaf);
        unchecked
        {
            switch (node)
            {
                case ConstantNode constant:
                    return IntegerOf(constant);
                case BitwiseAndOperation:
                    return Input(0) & Input(1);
                case BitwiseOrOperation:
                    return Input(0) | Input(1);
                case BitwiseXorOperation:
                    return Input(0) ^ Input(1);
                case AddOperation:
                    return Input(0) + Input(1);
                case SubtractOperation:
                    return Input(0) - Input(1);
                case NegateOperation:
                    return -Input(0);
                case ConvertOperation:
                    return Input(0);
                case MoveConditionalOperation:
                    return Input(0) switch
                    {
                        null => null,
                        0 => Input(2),
                        _ => Input(1),
                    };
                case ComparisonNode comparison:
                    {
                        if (Input(0) is not int left || Input(1) is not int right)
                        {
                            return null;
                        }
                        bool? holds = comparison.IsUnsigned
                            ? Compare((uint)left, (uint)right, comparison.Comparison)
                            : Compare(left, right, comparison.Comparison);
                        return holds == null ? null : holds.Value ? -1 : 0;
                    }
                default:
                    return null;
            }
        }
    }

    private static bool? Compare<T>(T left, T right, IfComparison comparison)
        where T : IComparable<T>
    {
        int order = left.CompareTo(right);
        return comparison switch
        {
            IfComparison.GT => order > 0,
            IfComparison.EQ => order == 0,
            IfComparison.GE => order >= 0,
            IfComparison.LT => order < 0,
            IfComparison.NE => order != 0,
            IfComparison.LE => order <= 0,
            _ => null,
        };
    }
}
