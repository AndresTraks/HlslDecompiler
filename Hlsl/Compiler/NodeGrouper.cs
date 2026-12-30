using HlslDecompiler.DirectXShaderModel;
using System.Collections.Generic;
using System.Linq;

namespace HlslDecompiler.Hlsl;

public class NodeGrouper
{
    private readonly RegisterState _registers;

    public NodeGrouper(RegisterState registers)
    {
        MatrixMultiplicationGrouper = new MatrixMultiplicationGrouper(registers);
        NormalizeGrouper = new NormalizeGrouper();
        CrossProductGrouper = new CrossProductGrouper();
        ReflectGrouper = new ReflectGrouper();
        _registers = registers;
    }

    public MatrixMultiplicationGrouper MatrixMultiplicationGrouper { get; }
    public NormalizeGrouper NormalizeGrouper { get; }
    public CrossProductGrouper CrossProductGrouper { get; }
    public ReflectGrouper ReflectGrouper { get; }

    public IList<IList<HlslTreeNode>> GroupComponents(List<HlslTreeNode> nodes)
    {
        switch (nodes.Count)
        {
            case 0:
            case 1:
                return [nodes];
        }

        List<IList<HlslTreeNode>> groups;

        var multiplicationGroup = MatrixMultiplicationGrouper.TryGetMultiplicationGroup(nodes);
        if (multiplicationGroup != null)
        {
            int dimension = multiplicationGroup.MatrixRowCount;
            groups = [nodes.Take(dimension).ToList()];
            if (dimension < nodes.Count)
            {
                List<HlslTreeNode> rest = nodes.Skip(dimension).ToList();
                groups.AddRange(GroupComponents(rest));
            }
            return groups;
        }

        if (ZeroAddedLanes(nodes) is List<HlslTreeNode> zeroAdded)
        {
            groups = [zeroAdded];
            if (zeroAdded.Count < nodes.Count)
            {
                groups.AddRange(GroupComponents(nodes.Skip(zeroAdded.Count).ToList()));
            }
            return groups;
        }

        var normalizeGroup = NormalizeGrouper.TryGetContext(nodes);
        if (normalizeGroup != null)
        {
            int dimension = normalizeGroup.Length;
            groups = [nodes.Take(dimension).ToList()];
            if (dimension < nodes.Count)
            {
                List<HlslTreeNode> rest = nodes.Skip(dimension).ToList();
                groups.AddRange(GroupComponents(rest));
            }
            return groups;
        }

        if (nodes.Count >= 3 && CrossProductGrouper.TryGetContext(nodes.Take(3).ToList()) != null)
        {
            groups = [nodes.Take(3).ToList()];
            if (nodes.Count > 3)
            {
                groups.AddRange(GroupComponents(nodes.Skip(3).ToList()));
            }
            return groups;
        }

        groups = [];

        int groupStart = 0;
        int nodeIndex;
        for (nodeIndex = 1; nodeIndex < nodes.Count; nodeIndex++)
        {
            HlslTreeNode node1 = nodes[groupStart];
            HlslTreeNode node2 = nodes[nodeIndex];
            // Shape is checked against the first node; dependencies against every
            // member, since one statement's lanes all read the old values.
            if (CanGroupComponents(node1, node2) == false
                    && !ReadWithLaterMember(nodes, groupStart, nodeIndex)
                || ReadsWithinGroup(nodes, groupStart, nodeIndex))
            {
                groups.Add(nodes.GetRange(groupStart, nodeIndex - groupStart));
                groupStart = nodeIndex;
            }
        }
        groups.Add(nodes.GetRange(groupStart, nodeIndex - groupStart));
        return groups;
    }

    /// <summary>
    /// A product's lanes added to a vector whose other lanes are zero, `mul(p,
    /// view).xyz + float3(offset.xy, 0)`: fxc's add of the zero lane folds away,
    /// leaving that lane a bare dot product, and the product came back split,
    /// `mul(p, (float4x2)view)` added to the offset beside `mul(p, view).z`. The
    /// bare lanes are read as their dot product plus zero, so the adds group and
    /// the product is one. The added zeros are left out of the graph: only the
    /// text has them. Null unless the leading lanes are such a run.
    /// </summary>
    public List<HlslTreeNode> ZeroAddedLanes(List<HlslTreeNode> nodes)
    {
        static int DotIndex(HlslTreeNode node) => node is AddOperation add
            && add.Inputs.Count(input => input is DotProductOperation) == 1
            ? add.Inputs.ToList().FindIndex(input => input is DotProductOperation)
            : -1;
        int length = 0;
        while (length < nodes.Count
            && (DotIndex(nodes[length]) >= 0 || nodes[length] is DotProductOperation))
        {
            length++;
        }
        List<HlslTreeNode> run = nodes.GetRange(0, length);
        HlslTreeNode firstAdd = run.FirstOrDefault(node => node is AddOperation);
        if (length < 2 || firstAdd == null || run.All(node => node is AddOperation))
        {
            return null;
        }
        int dotIndex = DotIndex(firstAdd);
        if (run.Any(node => node is AddOperation && DotIndex(node) != dotIndex))
        {
            return null;
        }
        List<HlslTreeNode> dots = [.. run.Select(node => node is AddOperation add ? add.Inputs[dotIndex] : node)];
        if (MatrixMultiplicationGrouper.TryGetMultiplicationGroup(dots) is not { } product
            || product.MatrixRowCount != dots.Count)
        {
            return null;
        }
        return [.. run.Select(node =>
        {
            if (node is AddOperation)
            {
                return node;
            }
            var zero = new ConstantNode(0.0f);
            var added = dotIndex == 0 ? new AddOperation(node, zero) : new AddOperation(zero, node);
            node.Outputs.Remove(added);
            zero.Outputs.Remove(added);
            return added;
        })];
    }

    // Whether a register's lane is read in one vector with a member after the
    // first, and groups with it: lanes read in overlapping pairs, `dot(c, t1.yz)`
    // and `dot(c, t1.xy)`, are one variable, though x and z are never read
    // together. Not lanes one instruction reads as two operands, a sample's uv
    // and the depth it compares.
    private bool ReadWithLaterMember(List<HlslTreeNode> nodes, int groupStart, int nodeIndex)
    {
        static TempVariableNode Variable(HlslTreeNode node) => node switch
        {
            TempAssignmentNode assignment => assignment.TempVariable,
            TempVariableNode variable => variable,
            _ => null,
        };
        if (Variable(nodes[nodeIndex]) is not TempVariableNode added)
        {
            return false;
        }
        for (int i = groupStart + 1; i < nodeIndex; i++)
        {
            if (nodes[i].GetType() == nodes[nodeIndex].GetType()
                && Variable(nodes[i]) is TempVariableNode member
                && member.Outputs.Any(reader => reader is GroupNode vector
                    && vector.Inputs.Any(input => ReferenceEquals(input, added)))
                && CanGroupComponents(nodes[i], nodes[nodeIndex]))
            {
                return true;
            }
        }
        return false;
    }

    // Whether the assignment at nodeIndex and any group member (the first included)
    // need each other's new value, which one statement cannot give. Reading another
    // lane's old value is fine: `t1.xywz = float4(t1.xyz, t4)`.
    private static bool ReadsWithinGroup(List<HlslTreeNode> nodes, int groupStart, int nodeIndex)
    {
        if (nodes[nodeIndex] is not TempAssignmentNode added)
        {
            return false;
        }
        for (int i = groupStart; i < nodeIndex; i++)
        {
            if (nodes[i] is TempAssignmentNode member
                && (added.DependsOnNewValueOf.Contains(member) || member.DependsOnNewValueOf.Contains(added)))
            {
                return true;
            }
        }
        return false;
    }

    // Whether one instruction reads both variables, or a reader is not an
    // instruction's (a copy, a phi) and might. Lanes one instruction wrote, or
    // written more than once, are read together as far as this can tell.
    private static bool ReadTogether(TempVariableNode variable1, TempVariableNode variable2)
    {
        if (variable1.WritingInstructions.Count != 1 || variable2.WritingInstructions.Count != 1
            || variable1.WritingInstructions.Contains(0) || variable2.WritingInstructions.Contains(0)
            || variable1.WritingInstructions.SetEquals(variable2.WritingInstructions)
            || variable1.Outputs.Count == 0 || variable2.Outputs.Count == 0
            || ReadingInstructions(variable1) is not HashSet<int> instructions
            || ReadingInstructions(variable2) is not HashSet<int> others)
        {
            return true;
        }
        return instructions.Overlaps(others);
    }

    // The instructions reading a variable, through the operations a template built
    // (an imad's multiply, read by its add); null where a reader is not an
    // operation's, which might read anything.
    private static HashSet<int> ReadingInstructions(TempVariableNode variable)
    {
        var instructions = new HashSet<int>();
        var seen = HlslTreeNode.NewNodeSet();
        var pending = new Stack<HlslTreeNode>(variable.Outputs);
        while (pending.Count != 0)
        {
            HlslTreeNode reader = pending.Pop();
            if (!seen.Add(reader))
            {
                continue;
            }
            if (reader.SourceInstruction != 0)
            {
                instructions.Add(reader.SourceInstruction);
                continue;
            }
            // An operation a template replaced is read by nothing now: the dot of two
            // lanes the dot of three was built from.
            if (reader is Operation && reader.Outputs.Count == 0)
            {
                continue;
            }
            // A group is the vector a template gathered lanes into (`dot(t1.xyz, l)`),
            // read where its reader is.
            if (reader is not (Operation or GroupNode) || reader.Outputs.Count == 0 || seen.Count > 64)
            {
                return null;
            }
            foreach (HlslTreeNode next in reader.Outputs)
            {
                pending.Push(next);
            }
        }
        return instructions;
    }

    // Whether children differ at most by component index, so `a.x + b.x` and
    // `a.y + b.y` combine into `a.xy + b.xy`.
    private static bool SameConstant(HlslTreeNode node1, HlslTreeNode node2)
    {
        return node1 is ConstantNode constant1 && node2 is ConstantNode constant2
            && constant1.Value.Equals(constant2.Value);
    }

    public bool CanGroupComponents(HlslTreeNode node1, HlslTreeNode node2, bool allowMatrixColumn = false)
    {
        // The same node is a broadcast; answered before checks that reject by kind.
        if (ReferenceEquals(node1, node2))
        {
            return true;
        }

        // A component whose constant 0 addend or 1 factor was folded away is still
        // a component of the same instruction.
        if (GroupsWithFoldedAddend(node1, node2) || GroupsWithFoldedAddend(node2, node1)
            || GroupsWithFoldedFactor(node1, node2) || GroupsWithFoldedFactor(node2, node1))
        {
            return true;
        }

        if (!Operation.IsSameKind(node1, node2))
        {
            return false;
        }

        // An attribute evaluation must take the input register itself (fxc crashes
        // on an expression), so two group only when they are one instruction.
        if (node1 is EvaluateAttributeOperation
            && !HlslTreeNode.IsSameInstruction(node1, node2))
        {
            return false;
        }

        if (node1 is ConstantNode)
        {
            return true;
        }

        if (node1 is RegisterInputNode input1 &&
            node2 is RegisterInputNode input2)
        {
            // An array's elements picked at run time: by one index.
            if ((input1 is IndexedResourceNode || input2 is IndexedResourceNode)
                && !(input1 is IndexedResourceNode indexed1 && input2 is IndexedResourceNode indexed2
                    && (ReferenceEquals(indexed1.Index, indexed2.Index)
                        || AreNodesEquivalent(indexed1.Index, indexed2.Index))))
            {
                return false;
            }
            if (input1.RegisterComponentKey.RegisterKey.TypeEquals(input2.RegisterComponentKey.RegisterKey))
            {
                // The whole key: cb0[4] and cb0[5] share a register number.
                if (input1.RegisterComponentKey.RegisterKey.Equals(
                    input2.RegisterComponentKey.RegisterKey))
                {
                    // fxc packs several variables into one register.
                    return IsSameVariable(input1, input2);
                }

                if (allowMatrixColumn)
                {
                    return SharesMatrixColumnOrRow(input1, input2);
                }
            }
            return false;
        }

        if (node1 is RelativeAddressNode relative1 && node2 is RelativeAddressNode relative2)
        {
            // The same index node: c0[a0.x] and c0[a0.y] are two array elements.
            return (relative1.RegisterComponentKey.RegisterKey.Equals(
                        relative2.RegisterComponentKey.RegisterKey)
                    || allowMatrixColumn && SharesIndexedMatrixRow(relative1, relative2))
                && IsSameIndex(relative1.Index, relative2.Index)
                && ReferenceEquals(relative1.FieldIndex, relative2.FieldIndex);
        }

        // Lanes of one element of one local array: x0[i] and x1[i] are two values.
        if (node1 is IndexableTempLoadNode array1 && node2 is IndexableTempLoadNode array2)
        {
            return array1.Register == array2.Register && AreNodesEquivalent(array1.Index, array2.Index);
        }

        // A length reduces its vector to one value: two lengths are two values,
        // however alike their vectors (`length(t2.xy)` and `length(t2.zw)` are not
        // the lanes of `length(t2.xyzw)`).
        if (node1 is LengthOperation)
        {
            return AreNodesEquivalent(node1, node2);
        }

        if (node1 is DotProductOperation dot1)
        {
            // Only two rows of one matrix against one vector. Whether they make a
            // whole matrix is decided by the multiplication grouper later.
            if (node2 is DotProductOperation dot2)
            {
                // Two dots are lanes of one vector only where the instruction wrote
                // them as different values: not a broadcast of the same dot, and not
                // a literal row of a matrix, which the multiplication grouper takes.
                return MatrixMultiplicationGrouper.AreRowsOfOneMatrix(dot1, dot2)
                    || (HlslTreeNode.IsSameInstruction(dot1, dot2)
                        && !AreNodesEquivalent(dot1, dot2)
                        && !IsLiteralVector(dot1.X) && !IsLiteralVector(dot1.Y)
                        && !IsLiteralVector(dot2.X) && !IsLiteralVector(dot2.Y));
            }
            return false;
        }

        if (node1 is TempAssignmentNode assignment1 && node2 is TempAssignmentNode assignment2)
        {
            // One reading what the other writes needs two statements, unless one
            // instruction wrote both (it read every operand before writing).
            if ((assignment1.TempVariable.IsInputOf(assignment2.Value) || assignment2.TempVariable.IsInputOf(assignment1.Value))
                && !HlslTreeNode.IsSameInstruction(assignment1.Value, assignment2.Value))
            {
                return false;
            }
            // Lanes no instruction reads together were values of their own, packed
            // in one register: `float3(uv, depth)` for a uv tested and a depth biased.
            // Not rows of one product, a vector however fxc moves its lanes (a
            // geometry shader's `mov o0.x, r1.x` each).
            bool rowsOfOneProduct = assignment1.Value is DotProductOperation row1
                && assignment2.Value is DotProductOperation row2
                && MatrixMultiplicationGrouper.AreRowsOfOneMatrix(row1, row2);
            if (!HlslTreeNode.IsSameInstruction(assignment1.Value, assignment2.Value)
                && !rowsOfOneProduct
                && !ReadTogether(assignment1.TempVariable, assignment2.TempVariable))
            {
                return false;
            }
            // Unnumbered variables compare equal, so differing types must be checked.
            if (assignment1.TempVariable.IsInteger != assignment2.TempVariable.IsInteger
                || assignment1.TempVariable.IsBits != assignment2.TempVariable.IsBits
                || assignment1.TempVariable.IsBool != assignment2.TempVariable.IsBool)
            {
                return false;
            }
            // Numbered apart already, they are merged into one where grouped. So are
            // two lanes of one instruction, one read before the other was named.
            if ((rowsOfOneProduct || AreOwnLanesOfOneInstruction(assignment1, assignment2))
                && assignment1.TempVariable.IsDouble == assignment2.TempVariable.IsDouble)
            {
                return true;
            }
            return CanGroupComponents(assignment1.TempVariable, assignment2.TempVariable);
        }

        if (node1 is TempVariableNode tempVariable1 && node2 is TempVariableNode tempVariable2)
        {
            // Unnumbered variables compare equal too, so a declaration made from
            // this group must not join an integer to a float (int and uint may share).
            return tempVariable1.DeclarationIndex == tempVariable2.DeclarationIndex
                && (tempVariable1.DeclarationIndex != null
                    || (ReadTogether(tempVariable1, tempVariable2)
                        && tempVariable1.IsInteger == tempVariable2.IsInteger
                        && tempVariable1.IsDouble == tempVariable2.IsDouble
                        && tempVariable1.IsBool == tempVariable2.IsBool));
        }

        if (node1 is ComparisonNode comparison1 && node2 is ComparisonNode comparison2)
        {
            return CanGroupComponents(comparison1.Left, comparison2.Left)
                && CanGroupComponents(comparison1.Right, comparison2.Right)
                && comparison1.Comparison == comparison2.Comparison;
        }

        // Components of one sample have equivalent operands, not merely groupable
        // ones: uv and uv * 2 group, but are two samples.
        if (node1 is TextureLoadOutputNode textureload1 && node2 is TextureLoadOutputNode textureload2)
        {
            return textureload1.Controls == textureload2.Controls
                && SameSampleOffsets(textureload1.SampleOffsets, textureload2.SampleOffsets)
                && ReadsSameTexel(textureload1, textureload2,
                    textureload1.Texture, textureload2.Texture);
        }

        if (node1 is ResourceLoadNode resourceLoad1 && node2 is ResourceLoadNode resourceLoad2)
        {
            return SameSampleOffsets(resourceLoad1.SampleOffsets, resourceLoad2.SampleOffsets)
                && ReadsSameTexel(resourceLoad1, resourceLoad2,
                    resourceLoad1.Resource, resourceLoad2.Resource);
        }

        // Constants always group as components, so scalar operands that are not
        // components (sample index, subscript, offset, address) need equality here.
        if (node1 is SamplePositionNode position1 && node2 is SamplePositionNode position2
            && !AreNodesEquivalent(position1.SampleIndex, position2.SampleIndex))
        {
            return false;
        }

        if (node1 is VectorComponentNode select1 && node2 is VectorComponentNode select2
            && !ReferenceEquals(select1.Index, select2.Index))
        {
            return false;
        }

        if (node1 is LoadStructuredNode load1 && node2 is LoadStructuredNode load2)
        {
            if (load1.IsDoubleElement != load2.IsDoubleElement
                || load1.ElementByteOffset != load2.ElementByteOffset && !InOneMemberLine(load1, load2))
            {
                return false;
            }
            // One load's components share the address node, except a literal index:
            // each component reads its own copy of `l(0)`. Lanes of one raw
            // groupshared read are dwords at literal addresses of their own.
            bool sharedDwords = load1.IsGroupShared && load1.IsRaw && load2.IsGroupShared && load2.IsRaw
                && HlslTreeNode.IsSameInstruction(load1, load2)
                && load1.Address is ConstantNode { IntegerValue: not null }
                && load2.Address is ConstantNode { IntegerValue: not null };
            if (!sharedDwords && !ReferenceEquals(load1.Address, load2.Address)
                && !(load1.Address is ConstantNode address1 && load2.Address is ConstantNode address2
                    && address1.Value.Equals(address2.Value)
                    && address1.IntegerValue == address2.IntegerValue))
            {
                return false;
            }
        }

        // Components of one call share operands by reference; the generic rule
        // would merge `mul(p.xy, M)` with `mul(p.yx, M)`.
        if (node1 is NormalizeOutputNode or ReflectOutputNode or MatrixMultiplyOutputNode)
        {
            return node1.Inputs.Count == node2.Inputs.Count
                && node1.Inputs
                    .Zip(node2.Inputs)
                    .All(operands => ReferenceEquals(operands.First, operands.Second));
        }

        // Components of one interface call: same interface, instance, method, instruction.
        if (node1 is InterfaceCallNode call1 && node2 is InterfaceCallNode call2)
        {
            return HlslTreeNode.IsSameInstruction(node1, node2)
                && call1.InterfaceNumber == call2.InterfaceNumber
                && call1.InstanceIndex == call2.InstanceIndex
                && call1.FunctionIndex == call2.FunctionIndex;
        }

        // Lanes of one conversion are one cast, whatever they convert: fxc keeps
        // `(float2)uint2(a & 1, a >> 1)` one utof, and the arithmetic after it one op.
        // So are conversions two instructions made for lanes of one reader: a
        // 10:10:10:2 unpack's `and` lane converted apart from its `ubfe` lanes,
        // all four scaled by one mul (`float4(...) * (float4)uint4(v & 1023, ...)`).
        if (node1 is ConvertOperation convert1 && node2 is ConvertOperation convert2
            && (HlslTreeNode.IsSameInstruction(node1, node2)
                // An integer converted to float: a precision cast's lanes cast again.
                || convert1.TargetType == "float" && convert1.SourceUnsigned != null
                    && ReadByOneInstruction(node1, node2))
            && convert1.TargetType == convert2.TargetType
            && convert1.SourceUnsigned == convert2.SourceUnsigned)
        {
            return true;
        }

        // Lanes of one movc on one condition are one select, whatever the arms are.
        if (node1 is MoveConditionalOperation movc1 && node2 is MoveConditionalOperation movc2
            && HlslTreeNode.IsSameInstruction(node1, node2)
            && (ReferenceEquals(movc1.Condition, movc2.Condition)
                || AreNodesEquivalent(movc1.Condition, movc2.Condition)))
        {
            return true;
        }

        // The same for a shader model 2 and 3 cmp on one value that falls back to
        // one constant: `c.a > 0.5 ? c : 0` is one cmp whose arms are a lerp in
        // .rgb and the alpha itself in .a. Arms both computed stay a select per
        // lane, which reads shorter than a long vector inside a select.
        if (node1 is CompareOperation cmp1 && node2 is CompareOperation cmp2
            && HlslTreeNode.IsSameInstruction(node1, node2)
            && (ReferenceEquals(cmp1.Value, cmp2.Value) || AreNodesEquivalent(cmp1.Value, cmp2.Value))
            && (SameConstant(cmp1.GreaterEqualValue, cmp2.GreaterEqualValue)
                || SameConstant(cmp1.LessValue, cmp2.LessValue)))
        {
            return true;
        }

        // Dots scaled by components of one vector: `float3(dot(a, n), ...) * c.xyz`.
        if (node1 is MultiplyOperation product1 && node2 is MultiplyOperation product2)
        {
            for (int dotSide = 0; dotSide < 2; dotSide++)
            {
                if (product1.Inputs[dotSide] is DotProductOperation
                    && product2.Inputs[dotSide] is DotProductOperation
                    && !ReferenceEquals(product1.Inputs[dotSide], product2.Inputs[dotSide])
                    && product1.Inputs[1 - dotSide] is not DotProductOperation
                    && CanGroupComponents(product1.Inputs[1 - dotSide], product2.Inputs[1 - dotSide]))
                {
                    return true;
                }
            }
        }

        // A grid's row and column counters are two values, not lanes of one.
        if (node1 is LoopCounterNode counter1 && node2 is LoopCounterNode counter2)
        {
            return ReferenceEquals(counter1.Loop, counter2.Loop);
        }

        if (node1 is IHasComponentIndex ||
            node1 is GroupNode ||
            node1 is Operation)
        {
            if (node1.Inputs.Count == node2.Inputs.Count)
            {
                // Lanes of one integer instruction where a lane reads a variable
                // beside the other's value (`int2(i % 18, row)`, the row named for a
                // store) are still one op: fxc moved the variable into the lane.
                bool oneInstruction = HlslTreeNode.IsSameInstruction(node1, node2) && node1 is Operation;
                bool oneIntegerInstruction = oneInstruction && ValueTypes.ComputesInIntegers(node1) == true;
                for (int i = 0; i < node1.Inputs.Count; i++)
                {
                    HlslTreeNode operand1 = node1.Inputs[i];
                    HlslTreeNode operand2 = node2.Inputs[i];
                    if (!CanGroupComponents(operand1, operand2)
                        && !(oneIntegerInstruction && operand1 is not ConstantNode && operand2 is not ConstantNode
                            && (operand1 is TempVariableNode || operand2 is TempVariableNode))
                        // Float lanes too where both are variables: a sprite corner's
                        // `mul r4.xy, size, r3.zw` over two named rotations is
                        // `float2(t7.y, t11) * t1`, one mul, not a lane each.
                        && !(oneInstruction && operand1 is TempVariableNode && operand2 is TempVariableNode)
                        // A mad split into its multiply and add: lanes of `mad o0.xyz,
                        // r1.xyzx, 0.5, 0.5` whose r1 is a variable's x and y beside a
                        // sqrt are `0.5 * float3(t3, t2, sqrt(...)) + 0.5`, one mad.
                        // Shader model 4 on: fxc writes ps_1_x vector ops a lane at a
                        // time anyway, and there grouping only inlined names.
                        && !(oneInstruction && _registers?.IsShaderModel3OrEarlier == false
                            && IsTemplateHalf(operand1) && IsTemplateHalf(operand2)
                            && AreLanesOfOneInstruction(operand1, operand2)))
                    {
                        return false;
                    }
                }
                return true;
            }
        }

        return false;
    }

    // Operands of two lanes of one instruction: a variable beside a value, which
    // fxc moved into the lane, or the halves a template split the instruction
    // into (a mad's multiply, made with no instruction of its own) built of such.
    // Different lanes of one arithmetic instruction, each assigned its own
    // variable once.
    internal static bool AreOwnLanesOfOneInstruction(TempAssignmentNode assignment1, TempAssignmentNode assignment2)
    {
        return !assignment1.IsReassignment && !assignment2.IsReassignment
            && assignment1.Value is Operation and not DotProductOperation
            && assignment1.Value.SourceInstruction != 0
            && HlslTreeNode.IsSameInstruction(assignment1.Value, assignment2.Value)
            && assignment1.Value.SourceComponent != assignment2.Value.SourceComponent
            && !ReferenceEquals(assignment1.TempVariable, assignment2.TempVariable)
            && assignment1.TempVariable.WritingInstructions.Count == 1
            && assignment2.TempVariable.WritingInstructions.Count == 1;
    }

    private static bool IsTemplateHalf(HlslTreeNode node)
    {
        return node is Operation && node.SourceInstruction == 0;
    }

    private bool AreLanesOfOneInstruction(HlslTreeNode operand1, HlslTreeNode operand2)
    {
        if (operand1 is ConstantNode || operand2 is ConstantNode)
        {
            return false;
        }
        if (operand1 is TempVariableNode || operand2 is TempVariableNode)
        {
            return true;
        }
        return IsTemplateHalf(operand1) && IsTemplateHalf(operand2)
            && Operation.IsSameKind(operand1, operand2)
            && operand1.Inputs.Count == operand2.Inputs.Count
            && operand1.Inputs.Zip(operand2.Inputs).All(inputs => CanGroupComponents(inputs.First, inputs.Second)
                || AreLanesOfOneInstruction(inputs.First, inputs.Second));
    }

    // Whether two nodes are read by different lanes of one instruction, through
    // readers a template made (no instruction of their own) of one kind.
    private static bool ReadByOneInstruction(HlslTreeNode node1, HlslTreeNode node2, int depth = 0)
    {
        return depth < 4 && node1.Outputs.Any(reader1 => reader1 is Operation
            && node2.Outputs.Any(reader2 => !ReferenceEquals(reader1, reader2)
                && (reader1.SourceInstruction != 0
                    ? HlslTreeNode.IsSameInstruction(reader1, reader2)
                    : reader2.SourceInstruction == 0 && reader1.GetType() == reader2.GetType()
                        && ReadByOneInstruction(reader1, reader2, depth + 1))));
    }

    // A fixed index is a constant per component (`v[0][r0.x + 1]`'s vertex 0).
    private static bool IsSameIndex(HlslTreeNode index1, HlslTreeNode index2)
    {
        // Or the same value built twice: a select chain fxc made for each lane of
        // `colors[i].zyxw` is recovered with its own `(int)i` per lane.
        return ReferenceEquals(index1, index2)
            || index1 is ConvertOperation && AreNodesEquivalent(index1, index2)
            || index1 is ConstantNode { IntegerValue: int value1 }
                && index2 is ConstantNode { IntegerValue: int value2 }
                && value1 == value2;
    }

    /// <summary>
    /// Whether an add of a constant is the sibling of a bare node that the same add
    /// would have covered, had its constant not been zero. A negative constant made
    /// the add a subtract (`x - 1`), which is the same add; but not an integer one
    /// beside a plain read, as `int3(t.x, t.y - 1, 0)` recompiled cheaper than
    /// `int3(t.xy - int2(0, 1), 0)`.
    /// </summary>
    private bool GroupsWithFoldedAddend(HlslTreeNode node1, HlslTreeNode node2)
    {
        if (node1 is not (AddOperation or SubtractOperation) || node2 is AddOperation or SubtractOperation)
        {
            return false;
        }
        HlslTreeNode added = node1 switch
        {
            AddOperation { Addend2: ConstantNode } add => add.Addend1,
            AddOperation { Addend1: ConstantNode } add => add.Addend2,
            SubtractOperation { Subtrahend: ConstantNode } subtract => subtract.Minuend,
            _ => null
        };
        if (added == null)
        {
            // A value added to one lane of a register read, fxc's `add r0.yzw,
            // r0.xxyz, v1.yyzx` with zeros in r0.yz, where the writer named it
            // with the read's other lanes as one vector: `v1 + float3(0, h, 0)`.
            return node1 is AddOperation { IsLaneOfARead: true } sum && node2 is RegisterInputNode
                && (CanGroupComponents(sum.Addend2, node2) || CanGroupComponents(sum.Addend1, node2));
        }
        // Only a plain read (`add r, c, v`); for an expression the zero costs an
        // instruction, unless the instruction that wrote both lanes added it
        // (`mad r.xyz, a, b, c` with a zero in c) to the same kind of value: a
        // product beside a sum is a folded factor as well, and the two folds
        // together make a constructor.
        bool sameInstruction = HlslTreeNode.IsSameInstruction(node1, node2) && Operation.IsSameKind(added, node2);
        bool plainRead = node2 is TempVariableNode or RegisterInputNode
            && node1 is not SubtractOperation { Subtrahend: ConstantNode { IntegerValue: not null } };
        if (!plainRead && !sameInstruction)
        {
            return false;
        }
        return CanGroupComponents(added, node2);
    }

    /// <summary>
    /// Whether two sample output components read the one texel. The texture is
    /// compared by register only: its component is the channel read, which differs.
    /// </summary>
    private static bool ReadsSameTexel(
        HlslTreeNode load1, HlslTreeNode load2,
        HlslTreeNode resource1, HlslTreeNode resource2)
    {
        if (load1.Inputs.Count != load2.Inputs.Count)
        {
            return false;
        }
        for (int i = 0; i < load1.Inputs.Count; i++)
        {
            HlslTreeNode operand1 = load1.Inputs[i];
            HlslTreeNode operand2 = load2.Inputs[i];
            if (ReferenceEquals(operand1, resource1) || ReferenceEquals(operand2, resource2))
            {
                if (operand1 is not RegisterInputNode texture1
                    || operand2 is not RegisterInputNode texture2
                    || !texture1.RegisterComponentKey.RegisterKey.Equals(
                        texture2.RegisterComponentKey.RegisterKey)
                    || !SameResourceIndex(texture1, texture2))
                {
                    return false;
                }
                continue;
            }
            // Reference check first: AreNodesEquivalent is not reflexive (e.g. a phi).
            if (!ReferenceEquals(operand1, operand2)
                && !AreNodesEquivalent(operand1, operand2))
            {
                return false;
            }
        }
        return true;
    }

    // Both one resource, or one array's elements picked by one index.
    internal static bool SameResourceIndex(RegisterInputNode resource1, RegisterInputNode resource2)
    {
        return resource1 is IndexedResourceNode indexed1
            ? resource2 is IndexedResourceNode indexed2
                && (ReferenceEquals(indexed1.Index, indexed2.Index)
                    || AreNodesEquivalent(indexed1.Index, indexed2.Index))
            : resource2 is not IndexedResourceNode;
    }

    private static bool SameSampleOffsets(int[] offsets1, int[] offsets2)
    {
        if (offsets1 == null || offsets2 == null)
        {
            return offsets1 == null && offsets2 == null;
        }
        return offsets1.SequenceEqual(offsets2);
    }

    /// <summary>
    /// The same for a multiply whose constant factor of 1 was folded away.
    /// </summary>
    private bool GroupsWithFoldedFactor(HlslTreeNode node1, HlslTreeNode node2)
    {
        // Not a constant (a component of nothing) or a sum: a product beside a sum
        // would merge into one wrong expression.
        if (node1 is not MultiplyOperation multiply
            || node2 is MultiplyOperation or ConstantNode or AddOperation or SubtractOperation
                or MultiplyAddOperation)
        {
            return false;
        }
        if (multiply.Factor2 is ConstantNode)
        {
            return CanGroupComponents(multiply.Factor1, node2);
        }
        return multiply.Factor1 is ConstantNode && CanGroupComponents(multiply.Factor2, node2);
    }

    /// <summary>
    /// Whether dots among the components may be rows of a matrix multiply, which
    /// the multiplication grouper must see first.
    /// </summary>
    public bool MayBeMatrixRows(params HlslTreeNode[] components)
    {
        return components.Any(component => component is DotProductOperation)
            && !AreFreeDots(components);
    }

    /// <summary>
    /// Dots of one vector against rows no matrix holds: each row is shader
    /// inputs or computed, as a tangent frame is. A matrix's rows are constants,
    /// buffer loads or indexed reads, however they are addressed.
    /// </summary>
    public bool AreFreeDots(params HlslTreeNode[] components)
    {
        // A dp3_pp is a dot under a half cast.
        HlslTreeNode[] values = [.. components.Select(component =>
            component is ConvertOperation { TargetType: "half", Value: DotProductOperation dot } ? dot : component)];
        if (!values.All(value => value is DotProductOperation))
        {
            return false;
        }
        DotProductOperation[] dots = [.. values.Cast<DotProductOperation>()];
        foreach (GroupNode shared in new[] { dots[0].X, dots[0].Y })
        {
            List<GroupNode> rows = [];
            foreach (DotProductOperation dot in dots)
            {
                if (AreNodesEquivalent(dot.X, shared))
                {
                    rows.Add(dot.Y);
                }
                else if (AreNodesEquivalent(dot.Y, shared))
                {
                    rows.Add(dot.X);
                }
            }
            if (rows.Count == dots.Length
                && rows.SelectMany(row => row.Inputs).All(input => input is Operation and not LoadStructuredNode
                    || input is RegisterInputNode register && _registers.FindConstant(register) == null))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// One lane of two registers of one element of a column-major matrix array:
    /// `cb0[r0.x + 0].x` and `cb0[r0.x + 1].x` are `dq[i][0][0]` and `dq[i][0][1]`,
    /// two elements of a row a dot product may read whole.
    /// </summary>
    private bool SharesIndexedMatrixRow(RelativeAddressNode relative1, RelativeAddressNode relative2)
    {
        if (relative1.RegisterComponentKey.ComponentIndex != relative2.RegisterComponentKey.ComponentIndex
            || relative1.RegisterComponentKey.RegisterKey is not D3D10RegisterKey key1
            || relative2.RegisterComponentKey.RegisterKey is not D3D10RegisterKey key2
            || !key1.TypeEquals(key2)
            || _registers.FindConstant(key1) is not ConstantDeclaration constant
            || !ReferenceEquals(constant, _registers.FindConstant(key2))
            || constant.TypeInfo.Rows < 2 || constant.TypeInfo.MemberInfo != null
            || constant.TypeInfo.ParameterClass == ParameterClass.MatrixRows)
        {
            return false;
        }
        int perElement = System.Math.Max(constant.RegistersPerElement, 1);
        return _registers.GetConstantBufferElementOffset(key1, constant) / perElement
            == _registers.GetConstantBufferElementOffset(key2, constant) / perElement;
    }

    /// <summary>
    /// Dwords of one member (one register of a matrix) that fxc read with loads of
    /// their own, where a load ran on from the member before: `tint.x` with the
    /// matrix's last column, `tint.yzw` after it. Loads of one member each are
    /// reads of their own, as written.
    /// </summary>
    private bool InOneMemberLine(LoadStructuredNode load1, LoadStructuredNode load2)
    {
        if (!SpansMembers(load1) && !SpansMembers(load2))
        {
            return false;
        }
        if (load1.IsRaw || load2.IsRaw || load1.IsGroupShared || load2.IsGroupShared
            || load1.Value is not RegisterInputNode resource1 || load2.Value is not RegisterInputNode resource2)
        {
            return false;
        }
        RegisterKey key = resource1.RegisterComponentKey.RegisterKey;
        return key.Equals(resource2.RegisterComponentKey.RegisterKey)
            && _registers.FindStructuredMemberLine(key,
                    load1.ElementByteOffset + 4 * resource1.RegisterComponentKey.ComponentIndex) is { } line1
            && _registers.FindStructuredMemberLine(key,
                    load2.ElementByteOffset + 4 * resource2.RegisterComponentKey.ComponentIndex) is { } line2
            && line1 == line2;
    }

    // A load whose lanes fall in more than one member line.
    private bool SpansMembers(LoadStructuredNode load)
    {
        if (load.Value is not RegisterInputNode resource || load.SourceInstruction == 0)
        {
            return false;
        }
        RegisterKey key = resource.RegisterComponentKey.RegisterKey;
        (string, int)? Line(LoadStructuredNode lane) => lane.Value is RegisterInputNode laneResource
            ? _registers.FindStructuredMemberLine(key,
                lane.ElementByteOffset + 4 * laneResource.RegisterComponentKey.ComponentIndex)
            : null;
        (string, int)? own = Line(load);
        return own != null && load.Address.Outputs
            .OfType<LoadStructuredNode>()
            .Where(lane => HlslTreeNode.IsSameInstruction(lane, load))
            .Any(lane => Line(lane) is { } line && line != own);
    }

    public bool SharesStructuredMatrixLine(HlslTreeNode node1, HlslTreeNode node2)
        => MatrixMultiplicationGrouper.SharesStructuredMatrixLine(node1, node2);

    public bool SharesMatrixColumnOrRow(RegisterInputNode input1, RegisterInputNode input2)
    {
        return SharesMatrixColumn(input1, input2)
            || SharesMatrixRow(input1, input2);
    }

    public bool SharesMatrixColumn(RegisterInputNode input1, RegisterInputNode input2)
    {
        if (input1.RegisterComponentKey.ComponentIndex !=
            input2.RegisterComponentKey.ComponentIndex)
        {
            return false;
        }

        // Register type first: t1 must not match a matrix in c0-c1 by number.
        if (!input1.RegisterComponentKey.RegisterKey.TypeEquals(input2.RegisterComponentKey.RegisterKey))
        {
            return false;
        }

        ConstantDeclaration constant = _registers.FindConstant(input1);
        if (constant == null)
        {
            return false;
        }
        if (!IsMatrixConstantRegister(constant))
        {
            // A struct's matrix member: both must be in the same member and element.
            return _registers.TryGetStructMatrixAt(
                    input1.RegisterComponentKey, constant, out StructMemberAccess member1, out int element1)
                && constant == _registers.FindConstant(input2)
                && _registers.TryGetStructMatrixAt(
                    input2.RegisterComponentKey, constant, out StructMemberAccess member2, out int element2)
                && member1.Name == member2.Name
                && element1 == element2;
        }
        if (constant is D3D9ConstantDeclaration d3d9Constant)
        {
            int constIndex2 = input2.RegisterComponentKey.Number;
            return d3d9Constant.ContainsIndex(constIndex2);
        }
        return constant == _registers.FindConstant(input2);
    }

    public bool SharesMatrixRow(RegisterInputNode input1, RegisterInputNode input2)
    {
        if (input1.RegisterComponentKey.RegisterKey !=
            input2.RegisterComponentKey.RegisterKey)
        {
            return false;
        }

        var constantRegister = _registers.FindConstant(input1);
        return constantRegister != null
            && IsMatrixConstantRegister(constantRegister);
    }

    // Whether two components of one register belong to one declared variable, for
    // constant buffer and input registers where fxc packs several.
    private bool IsSameVariable(RegisterInputNode input1, RegisterInputNode input2)
    {
        if (input1.RegisterComponentKey.RegisterKey is not D3D10RegisterKey key)
        {
            return true;
        }
        if (key.OperandType == OperandType.ConstantBuffer)
        {
            ConstantDeclaration first = _registers.FindConstant(key, input1.RegisterComponentKey.ComponentIndex);
            ConstantDeclaration second = _registers.FindConstant(key, input2.RegisterComponentKey.ComponentIndex);
            if (first == null || second == null)
            {
                return true;
            }
            // In a struct, one member: d.c and e share a register.
            return ReferenceEquals(first, second)
                && (first.TypeInfo.MemberInfo == null
                    || _registers.GetRegisterName(input1.RegisterComponentKey)
                        == _registers.GetRegisterName(input2.RegisterComponentKey));
        }
        if (key.OperandType == OperandType.Input)
        {
            return _registers.IsSameInputVariable(key,
                input1.RegisterComponentKey.ComponentIndex,
                input2.RegisterComponentKey.ComponentIndex);
        }
        return true;
    }

    private static bool IsMatrixConstantRegister(ConstantDeclaration constantRegister)
    {
        return constantRegister.TypeInfo.ParameterClass == ParameterClass.MatrixColumns
            || constantRegister.TypeInfo.ParameterClass == ParameterClass.MatrixRows;
    }

    /// <summary>
    /// Whether a group is a literal vector, `float4(2, 3, 5, 7)`: a matrix row, which
    /// the multiplication grouper takes, not a value whose lanes are a vector.
    /// </summary>
    private static bool IsLiteralVector(GroupNode group)
    {
        return group.Inputs.Count != 0 && group.Inputs.All(input => input is ConstantNode);
    }

    /// <summary>
    /// Whether these are lanes of one vector-valued instruction: distinct values
    /// the same nonzero source instruction wrote. A broadcast (one node repeated)
    /// is not a vector, and neither are values of different instructions.
    /// </summary>
    public static bool SameVectorInstruction(params HlslTreeNode[] nodes)
    {
        int instruction = nodes[0].SourceInstruction;
        if (instruction == 0)
        {
            return false;
        }
        var seen = new HashSet<HlslTreeNode>(ReferenceEqualityComparer.Instance);
        foreach (HlslTreeNode node in nodes)
        {
            if (node.SourceInstruction != instruction || !seen.Add(node))
            {
                return false;
            }
        }
        return true;
    }

    public static bool AreNodesEquivalent(HlslTreeNode node1, HlslTreeNode node2)
    {
        if (!Operation.IsSameKind(node1, node2))
        {
            return false;
        }

        if (node1 is ConstantNode constant1 &&
            node2 is ConstantNode constant2)
        {
            return constant1.Value == constant2.Value;
        }

        if (node1 is RegisterInputNode input1 &&
            node2 is RegisterInputNode input2)
        {
            return input1.RegisterComponentKey.Equals(input2.RegisterComponentKey);
        }

        if (node1 is Operation operation1 &&
            node2 is Operation operation2)
        {
            if (operation1 is AddOperation add1 &&
                operation2 is AddOperation add2)
            {
                return (AreNodesEquivalent(add1.Addend1, add2.Addend1) && AreNodesEquivalent(add1.Addend2, add2.Addend2))
                    || (AreNodesEquivalent(add1.Addend1, add2.Addend2) && AreNodesEquivalent(add1.Addend2, add2.Addend1));
            }
            else if (operation1 is MultiplyOperation multiply1 &&
                     operation2 is MultiplyOperation multiply2)
            {
                return (AreNodesEquivalent(multiply1.Factor1, multiply2.Factor1) && AreNodesEquivalent(multiply1.Factor2, multiply2.Factor2))
                    || (AreNodesEquivalent(multiply1.Factor1, multiply2.Factor2) && AreNodesEquivalent(multiply1.Factor2, multiply2.Factor1));
            }
        }

        // The sample count is one value in every component, despite its index.
        if (node1 is RenderTargetSampleCountNode && node2 is RenderTargetSampleCountNode)
        {
            return true;
        }

        // Components of one multi-output node share inputs but differ:
        // normalize(n).x is not normalize(n).z.
        if (node1 is IHasComponentIndex indexed1 && node2 is IHasComponentIndex indexed2
            && indexed1.ComponentIndex != indexed2.ComponentIndex)
        {
            return false;
        }

        // Base register too: cb0[idx + 0] and cb0[idx + 1] share their index.
        if (node1 is RelativeAddressNode relative1 && node2 is RelativeAddressNode relative2)
        {
            return relative1.RegisterComponentKey.Equals(relative2.RegisterComponentKey)
                && AreNodesEquivalent(relative1.Index, relative2.Index)
                && (relative1.FieldIndex == null || relative2.FieldIndex == null
                    ? relative1.FieldIndex == relative2.FieldIndex
                    : AreNodesEquivalent(relative1.FieldIndex, relative2.FieldIndex));
        }

        if (node1 is IndexableTempLoadNode array1 && node2 is IndexableTempLoadNode array2)
        {
            return array1.Register == array2.Register && array1.ComponentIndex == array2.ComponentIndex
                && AreNodesEquivalent(array1.Index, array2.Index);
        }

        if (node1 is MatrixBlendNode blend1 && node2 is MatrixBlendNode blend2)
        {
            return ReferenceEquals(blend1, blend2) || MatrixBlendNode.AreSameBlend(blend1.Terms, blend2.Terms);
        }

        // The same lane of two registers is two values.
        if (node1 is MatrixRowNode row1 && node2 is MatrixRowNode row2 && row1.Register != row2.Register)
        {
            return false;
        }

        // Nor has a counter: a grid's row and column counters are two values.
        if (node1 is LoopCounterNode counter1 && node2 is LoopCounterNode counter2)
        {
            return ReferenceEquals(counter1.Loop, counter2.Loop);
        }

        // A variable has no inputs, so the generic rule would call any two equal.
        if (node1 is TempVariableNode variable1 && node2 is TempVariableNode variable2)
        {
            return ReferenceEquals(variable1, variable2)
                || (variable1.DeclarationIndex != null
                    && variable1.DeclarationIndex == variable2.DeclarationIndex);
        }

        if (node1 is ComparisonNode comparison1 && node2 is ComparisonNode comparison2)
        {
            return comparison1.Comparison == comparison2.Comparison
                && comparison1.IsInteger == comparison2.IsInteger
                && comparison1.IsUnsigned == comparison2.IsUnsigned
                && comparison1.IsBitsTest == comparison2.IsBitsTest
                && AreNodesEquivalent(comparison1.Left, comparison2.Left)
                && AreNodesEquivalent(comparison1.Right, comparison2.Right);
        }

        if (node1 is InterfaceCallNode call1 && node2 is InterfaceCallNode call2)
        {
            return call1.InterfaceNumber == call2.InterfaceNumber
                && call1.InstanceIndex == call2.InstanceIndex
                && call1.FunctionIndex == call2.FunctionIndex
                && call1.HasIndex == call2.HasIndex
                && (!call1.HasIndex || AreNodesEquivalent(call1.Index, call2.Index))
                && AreNodesEquivalent([.. call1.Arguments], [.. call2.Arguments]);
        }

        if ((node1 is IHasComponentIndex) ||
            (node1 is GroupNode) ||
            (node1 is Operation))
        {
            if (node1.Inputs.Count == node2.Inputs.Count)
            {
                for (int i = 0; i < node1.Inputs.Count; i++)
                {
                    if (!AreNodesEquivalent(node1.Inputs[i], node2.Inputs[i]))
                    {
                        return false;
                    }
                }
                return true;
            }
        }

        return false;
    }

    public static bool AreNodesEquivalent(ICollection<HlslTreeNode> nodes1, ICollection<HlslTreeNode> nodes2)
    {
        if (nodes1.Count != nodes2.Count)
        {
            return false;
        }
        for (int i = 0; i < nodes1.Count; i++)
        {
            if (!AreNodesEquivalent(nodes1.ElementAt(i), nodes2.ElementAt(i)))
            {
                return false;
            }
        }
        return true;
    }
}
