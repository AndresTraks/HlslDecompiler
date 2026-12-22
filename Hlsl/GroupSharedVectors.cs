using HlslDecompiler.DirectXShaderModel;
using HlslDecompiler.Hlsl.FlowControl;
using System.Collections.Generic;
using System.Linq;

namespace HlslDecompiler.Hlsl;

/// <summary>
/// Groupshared memory reached at computed offsets that are all a vector's
/// lanes: `groupshared float4 tile[18][18]` read as `tile[y][x].xyz`, which fxc
/// stores at `x << 4` and loads at `(x << 4) + 4`. Without this, the memory is
/// declared by dword (`float tile[18][72]`) and each lane is a subscript of its
/// own: `tile[y][(x * 16) / 4 + 1]`. Each access's offset is rewritten, right
/// after parsing, to the index of its vector, and its lane kept on the access,
/// so neither naming nor templates can hide what the offset was.
/// </summary>
public static class GroupSharedVectors
{
    // Vector sizes tried, widest first, in bytes.
    private static readonly int[] Scales = [16, 12, 8];

    // An offset as `Scale * Index + Constant` bytes: Index null is a literal
    // offset, and Mask a bfi's field (`(x & 7) << 3`, its low bits the lane).
    private readonly record struct ScaledOffset(HlslTreeNode Index, int Mask, int Constant);

    public static void Decide(IList<IStatement> statements, RegisterState registers, ShaderModel shader)
    {
        if (registers.DwordAddressedThreadGroupSharedMemory.Count == 0)
        {
            return;
        }
        var loads = new List<LoadStructuredNode>();
        var stores = new List<StoreStructuredStatement>();
        var seen = HlslTreeNode.NewNodeSet();
        new StatementVisitor(statements).Visit(statement =>
        {
            if (statement is StoreStructuredStatement store)
            {
                stores.Add(store);
            }
            var pending = new Stack<HlslTreeNode>(statement.Outputs.Values
                .Concat(statement.HeldNodes)
                .Where(node => node != null));
            while (pending.Count != 0)
            {
                HlslTreeNode node = pending.Pop();
                if (!seen.Add(node))
                {
                    continue;
                }
                if (node is LoadStructuredNode load)
                {
                    loads.Add(load);
                }
                foreach (HlslTreeNode input in node.Inputs)
                {
                    pending.Push(input);
                }
            }
        });
        foreach (int register in registers.DwordAddressedThreadGroupSharedMemory.ToList())
        {
            if (registers.RawThreadGroupSharedMemory.Contains(register)
                || !registers.ThreadGroupSharedMemory.TryGetValue(register, out (int Stride, int Elements) shared)
                || IsReachedOtherwise(shader, register))
            {
                continue;
            }
            List<LoadStructuredNode> registerLoads = [.. loads.Where(load => IsRegister(load.Value, register))];
            List<StoreStructuredStatement> registerStores = [.. stores.Where(store => IsRegister(store.Destination, register))];
            foreach (int scale in Scales.Where(scale => shared.Stride % scale == 0 && shared.Stride > scale))
            {
                if (registerLoads.All(load => Fits(Split(load), scale, [ComponentOf(load)]))
                    && registerStores.All(store => Fits(Split(store), scale, store.Components)))
                {
                    Rewrite(registerLoads, registerStores, scale);
                    registers.VectorLaneThreadGroupSharedMemory[register] = scale;
                    break;
                }
            }
        }
    }

    // Reached by an instruction other than a structured load or store: an
    // atomic takes a dword, which a vector's lane is not.
    private static bool IsReachedOtherwise(ShaderModel shader, int register)
    {
        foreach (D3D10Instruction instruction in shader.Instructions.OfType<D3D10Instruction>())
        {
            if (instruction.Opcode is D3D10Opcode.LdStructured or D3D10Opcode.StoreStructured
                or D3D10Opcode.DclThreadGroupSharedMemoryStructured)
            {
                continue;
            }
            foreach (int operand in instruction.EncodedOperandOrder())
            {
                if (instruction.GetOperandType(operand) == OperandType.ThreadGroupSharedMemory
                    && instruction.GetParamRegisterKey(operand).Number == register)
                {
                    return true;
                }
            }
        }
        return false;
    }

    private static bool IsRegister(HlslTreeNode node, int register)
    {
        return node is RegisterInputNode
        {
            RegisterComponentKey.RegisterKey: D3D10RegisterKey { OperandType: OperandType.ThreadGroupSharedMemory } key,
        } && key.Number == register;
    }

    private static int ComponentOf(LoadStructuredNode load)
    {
        return ((IHasComponentIndex)load.Value).ComponentIndex;
    }

    // The offset as (computed part, literal bytes): a literal offset is the
    // instruction's own.
    private static (HlslTreeNode Offset, int Literal) Split(LoadStructuredNode load)
    {
        return load.ByteOffset is null or ConstantNode
            ? (null, load.ElementByteOffset)
            : (load.ByteOffset, load.ElementByteOffset);
    }

    private static (HlslTreeNode Offset, int Literal) Split(StoreStructuredStatement store)
    {
        return store.ByteOffset is null or ConstantNode
            ? (null, store.ElementByteOffset)
            : (store.ByteOffset, store.ElementByteOffset);
    }

    // Every lane inside one vector of the scale.
    private static bool Fits((HlslTreeNode Offset, int Literal) access, int scale, IEnumerable<int> components)
    {
        if (Scaled(access.Offset, scale) is not ScaledOffset scaled)
        {
            return false;
        }
        int lane = (scaled.Constant + access.Literal) % scale;
        return lane % 4 == 0 && components.All(component => lane / 4 + component < scale / 4);
    }

    private static ScaledOffset? Scaled(HlslTreeNode offset, int scale)
    {
        switch (offset)
        {
            case null:
                return new ScaledOffset(null, 0, 0);
            case ConstantNode { IntegerValue: int value } when value >= 0:
                return new ScaledOffset(null, 0, value);
            case ShiftLeftOperation { Amount: ConstantNode { IntegerValue: int amount } } shift
                when amount is > 0 and < 8 && 1 << amount == scale:
                return new ScaledOffset(shift.Value, 0, 0);
            case MultiplyOperation product when FactorOf(product.Inputs[0], product.Inputs[1], scale) is HlslTreeNode index:
                return new ScaledOffset(index, 0, 0);
            case MultiplyAddOperation { Addend: ConstantNode { IntegerValue: int addend } } multiplyAdd
                when addend >= 0 && FactorOf(multiplyAdd.Factor1, multiplyAdd.Factor2, scale) is HlslTreeNode index:
                return new ScaledOffset(index, 0, addend);
            case BitFieldInsertOperation
            {
                Width: ConstantNode { IntegerValue: int bits },
                Offset: ConstantNode { IntegerValue: int at },
                Value: ConstantNode { IntegerValue: int low },
            } insert when bits is > 0 and < 31 && at is > 0 and < 8 && 1 << at == scale && low >= 0 && low < scale:
                // The bits below the field are the lane: `| 8` is .z of a float4.
                return new ScaledOffset(insert.Insert, (1 << bits) - 1, low);
            case AddOperation add:
                {
                    (HlslTreeNode computed, HlslTreeNode literal) = add.Inputs[1] is ConstantNode
                        ? (add.Inputs[0], add.Inputs[1])
                        : (add.Inputs[1], add.Inputs[0]);
                    if (literal is not ConstantNode { IntegerValue: int value } || value < 0
                        || Scaled(computed, scale) is not ScaledOffset inner || inner.Index == null)
                    {
                        return null;
                    }
                    return inner with { Constant = inner.Constant + value };
                }
            default:
                return null;
        }
    }

    private static HlslTreeNode FactorOf(HlslTreeNode factor1, HlslTreeNode factor2, int scale)
    {
        return factor2 is ConstantNode { IntegerValue: int value2 } && value2 == scale ? factor1
            : factor1 is ConstantNode { IntegerValue: int value1 } && value1 == scale ? factor2
            : null;
    }

    private static void Rewrite(List<LoadStructuredNode> loads, List<StoreStructuredStatement> stores, int scale)
    {
        // One index per offset node, so the lanes of one load keep sharing it.
        var indices = new Dictionary<(HlslTreeNode, int), HlslTreeNode>();
        HlslTreeNode IndexOf(HlslTreeNode offset, ScaledOffset scaled, int literal)
        {
            int vectors = (scaled.Constant + literal) / scale;
            if (indices.TryGetValue((offset, vectors), out HlslTreeNode known))
            {
                return known;
            }
            HlslTreeNode index = scaled.Index;
            if (scaled.Mask != 0)
            {
                index = new BitwiseAndOperation(index, new ConstantNode(scaled.Mask));
            }
            if (index == null)
            {
                index = new ConstantNode(vectors);
            }
            else if (vectors != 0)
            {
                index = new AddOperation(index, new ConstantNode(vectors));
            }
            indices[(offset, vectors)] = index;
            return index;
        }
        foreach (LoadStructuredNode load in loads)
        {
            (HlslTreeNode offset, int literal) = Split(load);
            ScaledOffset scaled = Scaled(offset, scale).Value;
            HlslTreeNode index = IndexOf(offset, scaled, literal);
            HlslTreeNode old = load.Inputs[1];
            old.Outputs.Remove(load);
            load.Inputs[1] = index;
            index.Outputs.Add(load);
            load.VectorLane = (scaled.Constant + literal) % scale / 4 + ComponentOf(load);
        }
        foreach (StoreStructuredStatement store in stores)
        {
            (HlslTreeNode offset, int literal) = Split(store);
            ScaledOffset scaled = Scaled(offset, scale).Value;
            store.ByteOffset = IndexOf(offset, scaled, literal);
            store.VectorLane = (scaled.Constant + literal) % scale / 4;
        }
    }
}
