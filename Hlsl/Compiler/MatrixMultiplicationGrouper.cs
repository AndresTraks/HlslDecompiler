using HlslDecompiler.DirectXShaderModel;
using System.Collections.Generic;
using System.Linq;

namespace HlslDecompiler.Hlsl;

public class MatrixMultiplicationGrouper
{
    private readonly RegisterState _registers;

    public MatrixMultiplicationGrouper(RegisterState registers)
    {
        _registers = registers;
    }

    // floatN(dot(m_row1, v), ..., dot(m_rowN, v)), optionally with dots of v.xyz
    // plus a fourth column (v.w == 1).
    // mul(float2xM, floatN) is compiled as mul((float2xN)float2xM, floatN).
    public MatrixMultiplicationContext TryGetMultiplicationGroup(IList<HlslTreeNode> components)
    {
        MatrixMultiplicationContext context = TryGetGroup(components);
        if (context?.MatrixDeclaration is not D3D10ConstantDeclaration { ArrayName: not null } element)
        {
            return context;
        }
        // A buffer array's element picked at run time, `instances[i].world`: its
        // reads are of the first element's registers, and are one matrix only
        // when one index picks them all.
        var reads = new List<RegisterInputNode>();
        var seen = HlslTreeNode.NewNodeSet();
        var pending = new Stack<HlslTreeNode>(components);
        while (pending.Count != 0)
        {
            HlslTreeNode node = pending.Pop();
            if (!seen.Add(node))
            {
                continue;
            }
            if (node is RegisterInputNode read)
            {
                if (ReferenceEquals(_registers.FindConstant(read), element))
                {
                    reads.Add(read);
                }
                continue;
            }
            foreach (HlslTreeNode input in node.Inputs)
            {
                pending.Push(input);
            }
        }
        if (reads.Count == 0 || reads.Any(read => !NodeGrouper.SameResourceIndex(read, reads[0])))
        {
            return null;
        }
        context.MatrixRead = reads[0];
        return context;
    }

    private MatrixMultiplicationContext TryGetGroup(IList<HlslTreeNode> components)
    {
        if (components.All(c => c is AddOperation))
        {
            HlslTreeNode[] submatrixNodes = components.Select(g => g.Inputs[0]).ToArray();
            MatrixMultiplicationContext submatrixGroup = TryGetMultiplicationGroup(submatrixNodes);
            // A struct member matrix has no extra column: the next register is the
            // next member.
            if (submatrixGroup != null && submatrixGroup.MemberPath == null
                && submatrixGroup.MatrixDeclaration != null)
            {
                RegisterInputNode[] wColumnNodes = components
                    .Select(g => g.Inputs[1])
                    .OfType<RegisterInputNode>()
                    .ToArray();
                int wRowIndex = submatrixGroup.MatrixDeclaration.RegisterIndex + submatrixGroup.Vector.Length;
                if (wColumnNodes.Length == components.Count && wColumnNodes.All(wColumnNode =>
                {
                    ConstantDeclaration matrixDeclaration = _registers.FindConstant(wColumnNode);
                    if (!submatrixGroup.MatrixDeclaration.Equals(matrixDeclaration))
                    {
                        return false;
                    }
                    if (wColumnNode.RegisterComponentKey.RegisterKey is D3D10RegisterKey d3d10RegisterKey && d3d10RegisterKey.OperandType == OperandType.ConstantBuffer)
                    {
                        return d3d10RegisterKey.ConstantBufferOffset == wRowIndex;
                    }
                    return wColumnNode.RegisterComponentKey.Number == wRowIndex || wColumnNode.RegisterComponentKey.ComponentIndex == wRowIndex;
                }))
                {
                    var extendedVector = submatrixGroup.Vector.ToList();
                    extendedVector.Add(new ConstantNode(1));
                    return new MatrixMultiplicationContext(
                        extendedVector.ToArray(),
                        submatrixGroup.MatrixDeclaration,
                        submatrixGroup.IsMatrixByVector,
                        submatrixGroup.MatrixRowCount,
                        extendedVector.Count);
                }
                else
                {
                    //throw new NotImplementedException();
                }
            }

            submatrixNodes = components.Select(g => g.Inputs[1]).ToArray();
            submatrixGroup = TryGetMultiplicationGroup(submatrixNodes);
            if (submatrixGroup != null && submatrixGroup.MemberPath == null
                && submatrixGroup.MatrixDeclaration != null)
            {
                RegisterInputNode[] wColumnNodes = components
                    .Select(g => g.Inputs[0])
                    .OfType<RegisterInputNode>()
                    .ToArray();
                int wRowIndex = submatrixGroup.MatrixDeclaration.RegisterIndex + submatrixGroup.Vector.Length;
                if (wColumnNodes.Length == components.Count && wColumnNodes.All(wColumnNode =>
                {
                    ConstantDeclaration matrixDeclaration = _registers.FindConstant(wColumnNode);
                    if (!submatrixGroup.MatrixDeclaration.Equals(matrixDeclaration))
                    {
                        return false;
                    }
                    if (wColumnNode.RegisterComponentKey.RegisterKey is D3D10RegisterKey d3d10RegisterKey && d3d10RegisterKey.OperandType == OperandType.ConstantBuffer)
                    {
                        return d3d10RegisterKey.ConstantBufferOffset == wRowIndex;
                    }
                    return wColumnNode.RegisterComponentKey.Number == wRowIndex || wColumnNode.RegisterComponentKey.ComponentIndex == wRowIndex;
                }))
                {
                    var extendedVector = submatrixGroup.Vector.ToList();
                    extendedVector.Add(new ConstantNode(1));
                    return new MatrixMultiplicationContext(
                        extendedVector.ToArray(),
                        submatrixGroup.MatrixDeclaration,
                        submatrixGroup.IsMatrixByVector,
                        submatrixGroup.MatrixRowCount,
                        extendedVector.Count);
                }
                else
                {
                    //throw new NotImplementedException();
                }
            }
        }

        if (components[0] is not DotProductOperation firstDot)
        {
            return null;
        }

        // Structured buffer rows are loads, never register reads, so this cannot
        // collide with the register matching below.
        MatrixMultiplicationContext structured = TryGetStructuredMultiplicationGroup(components);
        if (structured != null)
        {
            return structured;
        }
        MatrixMultiplicationContext textureBuffer = TryGetTextureBufferMultiplicationGroup(components)
            ?? TryGetStructuredLaneMultiplicationGroup(components);
        if (textureBuffer != null)
        {
            return textureBuffer;
        }

        IList<HlslTreeNode> firstMatrixRow = TryGetMatrixRow(firstDot, firstDot, 0);
        if (firstMatrixRow == null)
        {
            return TryGetBlendedMultiplicationGroup(components);
        }

        IList<HlslTreeNode> vector = firstDot.X.Inputs == firstMatrixRow
                ? firstDot.Y.Inputs
                : firstDot.X.Inputs;

        var matrixRows = new List<HlslTreeNode[]>
        {
            firstMatrixRow.ToArray()
        };
        for (int i = 1; i < components.Count; i++)
        {
            if (components[i] is not DotProductOperation nextDot)
            {
                break;
            }

            IList<HlslTreeNode> matrixRow = TryGetMatrixRow(nextDot, firstDot, i);
            if (matrixRow == null)
            {
                break;
            }

            IList<HlslTreeNode> nextVector = nextDot.X.Inputs == matrixRow
                ? nextDot.Y.Inputs
                : nextDot.X.Inputs;
            if (!NodeGrouper.AreNodesEquivalent(vector, nextVector))
            {
                break;
            }

            matrixRows.Add(matrixRow.ToArray());
        }

        if (matrixRows.Count < 2)
        {
            return null;
        }

        bool matrixByVector = firstMatrixRow
            .Cast<IHasComponentIndex>()
            .All(row => row.ComponentIndex == 0);

        ConstantDeclaration matrix = TryGetMatrixDeclaration(matrixRows, matrixByVector);
        if (matrix == null)
        {
            return null;
        }

        vector = SwizzleVector(vector, firstMatrixRow, matrixByVector);

        RowMatrix rowMatrix = GetRowMatrix(firstMatrixRow[0]);
        return new MatrixMultiplicationContext(vector.ToArray(), matrix, matrixByVector, matrixRows.Count, firstMatrixRow.Count)
        {
            ElementIndex = GetElementIndex(matrix, firstMatrixRow[0]),
            ElementIndexNode = RowIndex(firstMatrixRow[0]),
            ElementIndexCountsElements = firstMatrixRow[0] is RelativeAddressNode { IndexCountsElements: true },
            MemberPath = rowMatrix.MemberPath,
            MatrixTypeInfo = rowMatrix.MatrixType,
            FirstRowRegister = GetRegisterOffset(matrix, firstMatrixRow[0]),
        };
    }

    /// <summary>
    /// A vector times a blend of matrices, `mul(v, A * w1 + B * w2)`: dots of the
    /// vector with one blend (see IdiomRecovery), each along a register (components
    /// from x), the registers consecutive; or each across the registers, one
    /// component of each, the components consecutive - the other orientation, as
    /// `mul(M, v)` or a row major `mul(v, M)` reads it.
    /// </summary>
    private static MatrixMultiplicationContext TryGetBlendedMultiplicationGroup(IList<HlslTreeNode> components)
    {
        if (components.Count < 2 || components.Any(c => c is not DotProductOperation))
        {
            return null;
        }
        BlendLine first = null;
        for (int i = 0; i < components.Count; i++)
        {
            if (BlendLineOf((DotProductOperation)components[i]) is not BlendLine line
                || line.Index != i
                || first != null && (line.Row.Count != first.Row.Count
                    || line.AlongRegister != first.AlongRegister
                    || !ReferenceEquals(line.Blend, first.Blend)
                    || !NodeGrouper.AreNodesEquivalent(line.Vector, first.Vector)))
            {
                return null;
            }
            first ??= line;
        }
        ShaderTypeInfo type = ((MatrixRowNode)first.Row[0]).MatrixType;
        bool matrixByVector = !first.AlongRegister;
        // As MatrixMultiplicationCompiler reads the counts.
        bool byVector = type.ParameterClass == ParameterClass.MatrixRows ? !matrixByVector : matrixByVector;
        int rows = byVector ? components.Count : first.Row.Count;
        int columns = byVector ? first.Row.Count : components.Count;
        if (rows > type.Rows || columns > type.Columns)
        {
            return null;
        }
        return new MatrixMultiplicationContext([.. first.Vector], null, matrixByVector,
            components.Count, first.Row.Count)
        {
            MatrixTypeInfo = type,
            BlendNode = first.Blend,
        };
    }

    // A dot of the vector with a line of a blend: along register Index, or across
    // the registers at component Index.
    private sealed record BlendLine(IList<HlslTreeNode> Row, IList<HlslTreeNode> Vector,
        HlslTreeNode Blend, bool AlongRegister, int Index);

    private static BlendLine BlendLineOf(DotProductOperation dot)
    {
        foreach ((IList<HlslTreeNode> row, IList<HlslTreeNode> vector) in
            new[] { (dot.X.Inputs, dot.Y.Inputs), (dot.Y.Inputs, dot.X.Inputs) })
        {
            if (row.Count == 0 || row[0] is not MatrixRowNode head
                || row.Any(node => node is not MatrixRowNode lane || !ReferenceEquals(lane.Blend, head.Blend)))
            {
                continue;
            }
            List<MatrixRowNode> lanes = [.. row.Cast<MatrixRowNode>()];
            if (lanes.Select((lane, i) => lane.Register == head.Register && lane.ComponentIndex == i).All(fits => fits))
            {
                return new BlendLine(row, vector, head.Blend, true, head.Register);
            }
            if (lanes.Select((lane, i) => lane.ComponentIndex == head.ComponentIndex && lane.Register == i).All(fits => fits))
            {
                return new BlendLine(row, vector, head.Blend, false, head.ComponentIndex);
            }
        }
        return null;
    }

    /// <summary>
    /// A dot operand whose lanes are a weighted sum of matrix reads, as fxc blends
    /// skinning bones: `A[r].c * w1 + w2 * B[r].c` per lane. Null unless every term
    /// reads one whole matrix (or array element), with one weight across the lanes,
    /// and every term's lane reads the same register and component.
    /// </summary>
    public BlendedLanes TryGetBlendedLanes(DotProductOperation dot)
    {
        foreach (IList<HlslTreeNode> row in new[] { dot.X.Inputs, dot.Y.Inputs })
        {
            List<List<(HlslTreeNode Read, HlslTreeNode Weight)>> lanes = [.. row.Select(BlendTerms)];
            if (lanes.Any(lane => lane == null || lane.Count != lanes[0].Count) || lanes[0].Count < 2)
            {
                continue;
            }
            List<(MatrixMultiplicationContext Matrix, HlslTreeNode Weight)> terms = [];
            int[] registers = null;
            for (int m = 0; m < lanes[0].Count; m++)
            {
                HlslTreeNode[] reads = [.. lanes.Select(lane => lane[m].Read)];
                HlslTreeNode weight = lanes[0][m].Weight;
                RowMatrix matrix = GetRowMatrix(reads[0]);
                if (lanes.Any(lane => !NodeGrouper.AreNodesEquivalent(lane[m].Weight, weight))
                    || reads.Any(read => GetRowMatrix(read).Declaration != matrix.Declaration
                        || GetElementIndex(matrix.Declaration, read) != GetElementIndex(matrix.Declaration, reads[0])
                        || !AreSameIndex(RowIndex(read), RowIndex(reads[0]))))
                {
                    terms = null;
                    break;
                }
                int registersPerElement = System.Math.Max(matrix.Declaration.RegistersPerElement, 1);
                int[] termRegisters = [.. reads.Select(read =>
                    GetRegisterOffset(matrix.Declaration, read) % registersPerElement)];
                // Lane j reads the register and component every other term's does.
                if (registers != null && !termRegisters.SequenceEqual(registers)
                    || reads.Select((read, j) => RowKey(read).ComponentIndex
                        != RowKey(lanes[j][0].Read).ComponentIndex).Any(differs => differs))
                {
                    terms = null;
                    break;
                }
                registers = termRegisters;
                ShaderTypeInfo type = matrix.MatrixType;
                if (terms.Count > 0 && (type.Rows != terms[0].Matrix.MatrixTypeInfo.Rows
                    || type.Columns != terms[0].Matrix.MatrixTypeInfo.Columns
                    || type.ParameterClass != terms[0].Matrix.MatrixTypeInfo.ParameterClass))
                {
                    terms = null;
                    break;
                }
                terms.Add((new MatrixMultiplicationContext([], matrix.Declaration, false,
                    type.Rows, type.Columns)
                {
                    ElementIndex = GetElementIndex(matrix.Declaration, reads[0]),
                    ElementIndexNode = RowIndex(reads[0]),
                    ElementIndexCountsElements = reads[0] is RelativeAddressNode { IndexCountsElements: true },
                    MatrixTypeInfo = type,
                }, weight));
            }
            if (terms == null)
            {
                continue;
            }
            // fxc nests the mads in an order of its own; weights that are lanes of
            // one input read better, and come back the same, in lane order.
            if (terms.All(term => term.Weight is RegisterInputNode weight
                && weight.RegisterComponentKey.RegisterKey.Equals(
                    ((RegisterInputNode)terms[0].Weight).RegisterComponentKey.RegisterKey)))
            {
                terms = [.. terms.OrderBy(term => ((RegisterInputNode)term.Weight).RegisterComponentKey.ComponentIndex)];
            }
            // Else by the bone each reads, where the indices are lanes of one input:
            // `bones[idx.w] * (1 - w.x - w.y - w.z)` last, as the source had it.
            else if (terms.Select(term => IndexLane(term.Matrix.ElementIndexNode)).ToList() is var indices
                && indices.All(index => index != null
                    && index.RegisterComponentKey.RegisterKey.Equals(indices[0].RegisterComponentKey.RegisterKey))
                && indices.Select(index => index.RegisterComponentKey.ComponentIndex).Distinct().Count() == indices.Count)
            {
                terms = [.. terms.Select((term, i) => (term, i))
                    .OrderBy(t => indices[t.i].RegisterComponentKey.ComponentIndex).Select(t => t.term)];
            }
            int[] components = [.. lanes.Select(lane => RowKey(lane[0].Read).ComponentIndex)];
            if (registers.Zip(components).Distinct().Count() != components.Length)
            {
                continue;
            }
            return new BlendedLanes(row, terms, registers, components);
        }
        return null;
    }

    // The one input lane an element index is made from (`idx.y`, scaled to a
    // register as `idx.y << 2` or `4 * idx.y`); null for anything else.
    private static RegisterInputNode IndexLane(HlslTreeNode index, int depth = 0)
    {
        if (index is RegisterInputNode { RegisterComponentKey.RegisterKey.IsConstant: false } lane)
        {
            return lane;
        }
        if (depth > 2 || index is not Operation)
        {
            return null;
        }
        List<RegisterInputNode> lanes = [.. index.Inputs
            .Where(input => input is not ConstantNode)
            .Select(input => IndexLane(input, depth + 1))];
        return lanes is [RegisterInputNode only] ? only : null;
    }

    // Matrix reads times weights, summed: `A * w1 + w2 * B`, as mul, mad and add.
    private List<(HlslTreeNode Read, HlslTreeNode Weight)> BlendTerms(HlslTreeNode lane)
    {
        switch (lane)
        {
            case MultiplyOperation multiply:
                return BlendTerm(multiply.Factor1, multiply.Factor2) is { } term ? [term] : null;
            case MultiplyAddOperation multiplyAdd:
                if (BlendTerm(multiplyAdd.Factor1, multiplyAdd.Factor2) is not { } product
                    || BlendTerms(multiplyAdd.Addend) is not { } rest)
                {
                    return null;
                }
                return [product, .. rest];
            case AddOperation add:
                if (BlendTerms(add.Addend1) is not { } left || BlendTerms(add.Addend2) is not { } right)
                {
                    return null;
                }
                return [.. left, .. right];
            default:
                return null;
        }
    }

    private (HlslTreeNode Read, HlslTreeNode Weight)? BlendTerm(HlslTreeNode a, HlslTreeNode b)
    {
        if (IsMatrixRead(a) && !IsMatrixRead(b))
        {
            return (a, b);
        }
        if (IsMatrixRead(b) && !IsMatrixRead(a))
        {
            return (b, a);
        }
        return null;
    }

    // A register of a declared matrix (or array of them), not of a struct's.
    private bool IsMatrixRead(HlslTreeNode node)
    {
        return IsRow(node) && GetRowMatrix(node) is RowMatrix { MemberPath: null, Declaration.TypeInfo.Rows: > 1 };
    }

    private static bool AreSameIndex(HlslTreeNode a, HlslTreeNode b)
    {
        return a == null ? b == null : b != null && NodeGrouper.AreNodesEquivalent(a, b);
    }

    /// <summary>
    /// A matrix in a structured buffer: one ld_structured per row, consecutive
    /// within one element, each dotted with the vector.
    /// </summary>
    private MatrixMultiplicationContext TryGetStructuredMultiplicationGroup(
        IList<HlslTreeNode> components)
    {
        var rows = new List<IList<HlslTreeNode>>();
        IList<HlslTreeNode> vector = null;
        foreach (HlslTreeNode component in components)
        {
            if (component is not DotProductOperation dot)
            {
                break;
            }
            IList<HlslTreeNode> row = TryGetStructuredRow(dot);
            if (row == null)
            {
                break;
            }
            IList<HlslTreeNode> other = ReferenceEquals(dot.X.Inputs, row)
                ? dot.Y.Inputs
                : dot.X.Inputs;
            if (vector == null)
            {
                vector = other;
            }
            else if (!NodeGrouper.AreNodesEquivalent(vector, other))
            {
                break;
            }
            rows.Add(row);
        }
        if (rows.Count < 2)
        {
            return null;
        }

        var first = (LoadStructuredNode)rows[0][0];
        RegisterKey resourceKey = ((RegisterInputNode)first.Value).RegisterComponentKey.RegisterKey;
        if (_registers.FindStructuredMatrixAt(resourceKey, first.ElementByteOffset)
            is not (string memberPath, ShaderTypeInfo matrixType))
        {
            return null;
        }

        // Same element and buffer, rows in order and tightly packed.
        int bytesPerRow = 4 * (matrixType.ParameterClass == ParameterClass.MatrixRows
            ? matrixType.Columns
            : matrixType.Rows);
        for (int i = 1; i < rows.Count; i++)
        {
            var row = (LoadStructuredNode)rows[i][0];
            if (!ReferenceEquals(row.Address, first.Address)
                || row.ElementByteOffset != first.ElementByteOffset + i * bytesPerRow
                || !((RegisterInputNode)row.Value).RegisterComponentKey.RegisterKey.Equals(resourceKey))
            {
                return null;
            }
        }
        // Three rows of a float4x4 are not the whole matrix.
        if (matrixType.Rows != rows.Count)
        {
            return null;
        }

        // The component index is on the load's resource operand.
        bool matrixByVector = rows[0].All(
            c => ((IHasComponentIndex)((LoadStructuredNode)c).Value).ComponentIndex == 0);
        return new MatrixMultiplicationContext(
            [.. vector], null, matrixByVector, rows.Count, rows[0].Count)
        {
            StructuredBufferName = _registers.GetRegisterName(resourceKey),
            StructuredElement = first.Address,
            StructuredMemberPath = memberPath,
            MatrixTypeInfo = matrixType,
        };
    }

    /// <summary>
    /// Dots with the registers of a tbuffer matrix array's element, `ld` at b * 4 + k
    /// for register k: `mul(v, bones[b])`, as a cbuffer's relative read groups,
    /// not a dot per register (`transpose(bones[b])[k]`).
    /// </summary>
    private MatrixMultiplicationContext TryGetTextureBufferMultiplicationGroup(
        IList<HlslTreeNode> components)
    {
        if (components.Count < 2 || components.Any(c => c is not DotProductOperation))
        {
            return null;
        }
        D3D10ConstantDeclaration array = null;
        HlslTreeNode element = null;
        IList<HlslTreeNode> vector = null;
        int width = 0;
        for (int i = 0; i < components.Count; i++)
        {
            var dot = (DotProductOperation)components[i];
            IList<HlslTreeNode> row = null;
            foreach (IList<HlslTreeNode> candidate in new[] { dot.X.Inputs, dot.Y.Inputs })
            {
                if (candidate.Count != 0 && candidate[0] is ResourceLoadNode head
                    && candidate.Select((c, lane) => c is ResourceLoadNode load
                        && load.Resource.RegisterComponentKey.RegisterKey.Equals(head.Resource.RegisterComponentKey.RegisterKey)
                        && load.ComponentIndex == lane
                        && NodeGrouper.AreNodesEquivalent([load.Address.First()], [head.Address.First()])).All(x => x))
                {
                    row = candidate;
                    break;
                }
            }
            if (row == null)
            {
                return null;
            }
            var first = (ResourceLoadNode)row[0];
            D3D10ConstantDeclaration rowArray = TextureBufferMatrixArray(first);
            if (rowArray == null
                || ElementAndRegister(first.Address.First(), rowArray.RegistersPerElement)
                    is not (HlslTreeNode rowElement, int register)
                || register != i)
            {
                return null;
            }
            IList<HlslTreeNode> other = ReferenceEquals(dot.X.Inputs, row) ? dot.Y.Inputs : dot.X.Inputs;
            if (i == 0)
            {
                (array, element, vector, width) = (rowArray, rowElement, other, row.Count);
            }
            else if (!ReferenceEquals(rowArray, array) || row.Count != width
                || !NodeGrouper.AreNodesEquivalent([rowElement], [element])
                || !NodeGrouper.AreNodesEquivalent(vector, other))
            {
                return null;
            }
        }
        ShaderTypeInfo matrixType = array.TypeInfo;
        if (components.Count > RegisterState.MatrixRegisterCount(matrixType)
            || width > (matrixType.ParameterClass == ParameterClass.MatrixRows ? matrixType.Columns : matrixType.Rows))
        {
            return null;
        }
        return new MatrixMultiplicationContext([.. vector], null, false, components.Count, width)
        {
            StructuredBufferName = array.Name,
            StructuredElement = element,
            StructuredMemberPath = "",
            MatrixTypeInfo = matrixType,
        };
    }

    /// <summary>
    /// Dots with lines of one structured element's matrix: across the registers,
    /// component k of each, read a dword at a time from loads fxc split by
    /// register, or along register k: `mul(inst[i].m, p)`, not dots of
    /// `transpose(inst[i].m)[k]` lanes.
    /// </summary>
    private MatrixMultiplicationContext TryGetStructuredLaneMultiplicationGroup(IList<HlslTreeNode> components)
    {
        if (components.Count < 2 || components.Any(c => c is not DotProductOperation))
        {
            return null;
        }
        StructuredLine first = null;
        for (int i = 0; i < components.Count; i++)
        {
            if (StructuredLineOf((DotProductOperation)components[i]) is not StructuredLine line
                || line.Index != i
                || first != null && !first.SameMatrix(line))
            {
                return null;
            }
            first ??= line;
        }
        // The whole line: a component of every register, or a register, whole or
        // its first lanes: `mul(n, (float3x3)inst[i].world)` reads each's .xyz.
        ShaderTypeInfo type = first.Type;
        int registers = type.ParameterClass == ParameterClass.MatrixRows ? type.Rows : type.Columns;
        int perRegister = type.ParameterClass == ParameterClass.MatrixRows ? type.Columns : type.Rows;
        if ((first.Across ? first.Row.Count != registers : first.Row.Count > perRegister)
            || components.Count > (first.Across ? perRegister : registers))
        {
            return null;
        }
        return new MatrixMultiplicationContext([.. first.Vector], null, first.Across, components.Count, first.Row.Count)
        {
            StructuredBufferName = _registers.GetRegisterName(first.Resource),
            StructuredElement = first.Head.Address,
            StructuredMemberPath = first.Path,
            MatrixTypeInfo = type,
        };
    }

    // A dot of a vector with a line of a structured element's matrix: component
    // Index across the registers, or register Index along one.
    private sealed record StructuredLine(IList<HlslTreeNode> Row, IList<HlslTreeNode> Vector,
        LoadStructuredNode Head, RegisterKey Resource, string Path, ShaderTypeInfo Type, bool Across, int Index)
    {
        public bool SameMatrix(StructuredLine other) => Across == other.Across && Row.Count == other.Row.Count && Path == other.Path && Resource.Equals(other.Resource)
            && (ReferenceEquals(Head.Address, other.Head.Address)
                || NodeGrouper.AreNodesEquivalent(Head.Address, other.Head.Address))
            && NodeGrouper.AreNodesEquivalent(Vector, other.Vector);
    }

    public bool IsStructuredLine(DotProductOperation dot) => StructuredLineOf(dot) != null;

    private StructuredLine StructuredLineOf(DotProductOperation dot)
    {
        foreach ((IList<HlslTreeNode> row, IList<HlslTreeNode> vector) in
            new[] { (dot.X.Inputs, dot.Y.Inputs), (dot.Y.Inputs, dot.X.Inputs) })
        {
            if (row.Count < 2)
            {
                continue;
            }
            var lanes = row.Select(StructuredMatrixLane).ToArray();
            if (lanes.Any(lane => lane == null)
                || row.Any(c => !ReferenceEquals(c, row[0]) && !SharesStructuredMatrixLine(row[0], c)))
            {
                continue;
            }
            var head = lanes[0].Value;
            bool across = lanes.Select((lane, k) => lane.Value.Register == k && lane.Value.Component == head.Component).All(x => x);
            bool along = lanes.Select((lane, k) => lane.Value.Component == k && lane.Value.Register == head.Register).All(x => x);
            // Along a register only where no other instruction reads the lanes: a
            // load another reader shares (a cross product, a normal's dot) is named
            // for both, and taken into a mul alone fxc loads it again. Readers the
            // templates left behind (instruction 0) are not reads.
            // Nor are other dots along the same element's matrix: a second multiply of
            // it (the normal's beside the position's), which names the matrix for both.
            bool ReadElsewhere(HlslTreeNode reader) =>
                reader.SourceInstruction != 0 && reader.SourceInstruction != dot.SourceInstruction
                && !IsDotAlongMatrixOf(reader, row[0]);
            if (!across && !(along && row.All(lane => lane.Outputs.All(reader => !ReadElsewhere(reader)
                && (reader is not GroupNode || reader.Outputs.All(user => !ReadElsewhere(user)))))))
            {
                continue;
            }
            var load = (LoadStructuredNode)row[0];
            return new StructuredLine(row, vector, load, ((RegisterInputNode)load.Value).RegisterComponentKey.RegisterKey,
                head.Path, head.Type, across, across ? head.Component : head.Register);
        }
        return null;
    }

    // A dot over a whole register of the matrix the load reads a lane of.
    private bool IsDotAlongMatrixOf(HlslTreeNode reader, HlslTreeNode lane)
    {
        return reader is DotProductOperation other
            && StructuredMatrixLane(lane) is var (path, _, _, _)
            && new[] { other.X.Inputs, other.Y.Inputs }.Any(row => row.Count >= 2
                && row.All(c => StructuredMatrixLane(c) is var (otherPath, _, register, component)
                    && otherPath == path
                    && register == StructuredMatrixLane(row[0]).Value.Register
                    && component == row.IndexOf(c)
                    && (ReferenceEquals(c, lane) || SharesStructuredMatrixLine(lane, c)
                        || ((LoadStructuredNode)c).Value is RegisterInputNode a
                            && ((LoadStructuredNode)lane).Value is RegisterInputNode b
                            && a.RegisterComponentKey.RegisterKey.Equals(b.RegisterComponentKey.RegisterKey)
                            && NodeGrouper.AreNodesEquivalent(((LoadStructuredNode)c).Address, ((LoadStructuredNode)lane).Address))));
    }

    /// <summary>
    /// The matrix lane a structured load reads: its member, register and component.
    /// </summary>
    public (string Path, ShaderTypeInfo Type, int Register, int Component)? StructuredMatrixLane(HlslTreeNode node)
    {
        if (node is not LoadStructuredNode { IsRaw: false, IsGroupShared: false } load
            || load.Value is not RegisterInputNode resource)
        {
            return null;
        }
        return _registers.FindStructuredMatrixLane(resource.RegisterComponentKey.RegisterKey,
            load.ElementByteOffset + 4 * resource.RegisterComponentKey.ComponentIndex);
    }

    /// <summary>
    /// Two lanes of one structured element's matrix in one register or at one
    /// component across registers: `inst[i].m` read a dword at a time.
    /// </summary>
    public bool SharesStructuredMatrixLine(HlslTreeNode node1, HlslTreeNode node2)
    {
        if (StructuredMatrixLane(node1) is not var (path1, _, register1, component1)
            || StructuredMatrixLane(node2) is not var (path2, _, register2, component2))
        {
            return false;
        }
        var load1 = (LoadStructuredNode)node1;
        var load2 = (LoadStructuredNode)node2;
        return path1 == path2 && (register1 == register2 || component1 == component2)
            && ((RegisterInputNode)load1.Value).RegisterComponentKey.RegisterKey
                .Equals(((RegisterInputNode)load2.Value).RegisterComponentKey.RegisterKey)
            && (ReferenceEquals(load1.Address, load2.Address) || NodeGrouper.AreNodesEquivalent(load1.Address, load2.Address));
    }

    // The tbuffer's matrix array a load reads, at the buffer's start.
    private D3D10ConstantDeclaration TextureBufferMatrixArray(ResourceLoadNode load)
    {
        ResourceDefinition buffer = _registers.ResourceDefinitions
            .FirstOrDefault(d => d.ShaderInputType == D3DShaderInputType.TBuffer
                && d.BindPoint == load.Resource.RegisterComponentKey.RegisterKey.Number);
        if (buffer == null)
        {
            return null;
        }
        D3D10ConstantDeclaration array = _registers.ConstantDeclarations
            .OfType<D3D10ConstantDeclaration>()
            .Where(d => d.IsTextureBuffer && d.BufferName == buffer.Name)
            .FirstOrDefault(d => d.TypeInfo.NumElements > 1);
        return array is { VariableOffset: 0 } && array.TypeInfo.Rows > 1 ? array : null;
    }

    // An element's register k at b * n + k: `ishl b, 2` for k = 0, fxc's
    // `bfi(30, 2, b, k)` for the others, or b * n + k spelled out.
    private static (HlslTreeNode Element, int Register)? ElementAndRegister(HlslTreeNode address, int registersPerElement)
    {
        int register = 0;
        if (address is BitFieldInsertOperation
            {
                Width: ConstantNode { IntegerValue: int width },
                Offset: ConstantNode { IntegerValue: int shift },
                Value: ConstantNode { IntegerValue: int low },
            } insert
            && shift is > 0 and < 31 && width + shift >= 32
            && 1 << shift == registersPerElement)
        {
            return low >= 0 && low < registersPerElement ? (insert.Insert, low) : null;
        }
        if (address is AddOperation { Addend2: ConstantNode { IntegerValue: int offset } } add)
        {
            (address, register) = (add.Addend1, offset);
        }
        else if (address is AddOperation { Addend1: ConstantNode { IntegerValue: int firstOffset } } addFirst)
        {
            (address, register) = (addFirst.Addend2, firstOffset);
        }
        if (register < 0 || register >= registersPerElement)
        {
            return null;
        }
        return address switch
        {
            ShiftLeftOperation { Amount: ConstantNode { IntegerValue: int amount } } shiftLeft
                when amount is > 0 and < 31 && 1 << amount == registersPerElement => (shiftLeft.Value, register),
            MultiplyOperation { Factor2: ConstantNode { IntegerValue: int factor } } multiply
                when factor == registersPerElement => (multiply.Factor1, register),
            MultiplyOperation { Factor1: ConstantNode { IntegerValue: int factor } } multiply
                when factor == registersPerElement => (multiply.Factor2, register),
            _ => null,
        };
    }

    /// <summary>
    /// The dot operand whose components all load one element at one byte offset.
    /// </summary>
    private static IList<HlslTreeNode> TryGetStructuredRow(DotProductOperation dot)
    {
        foreach (IList<HlslTreeNode> candidate in new[] { dot.X.Inputs, dot.Y.Inputs })
        {
            if (candidate.Count == 0
                || candidate[0] is not LoadStructuredNode { IsRaw: false } head
                || head.Value is not RegisterInputNode)
            {
                continue;
            }
            if (candidate.All(c => c is LoadStructuredNode { IsRaw: false } load
                && load.Value is RegisterInputNode
                && ReferenceEquals(load.Address, head.Address)
                && load.ElementByteOffset == head.ElementByteOffset))
            {
                return candidate;
            }
        }
        return null;
    }

    private static IList<HlslTreeNode> SwizzleVector(IList<HlslTreeNode> vector, IList<HlslTreeNode> firstMatrixRow, bool matrixByVector)
    {
        if (matrixByVector)
        {
            // Each lane reads a register of its own, in the order the terms were
            // summed: a compiler can start from the last row. Lane i multiplies
            // the vector's lane at its register's offset.
            int[] offsets = [.. firstMatrixRow.Select(row => RowKey(row).RegisterKey is D3D10RegisterKey { ConstantBufferOffset: int offset }
                ? offset
                : RowKey(row).RegisterKey.Number)];
            int[] registers = [.. offsets.Select(offset => offset - offsets.Min())];
            if (registers.Any(r => r >= vector.Count) || registers.Distinct().Count() != registers.Length)
            {
                return vector;
            }
            var vectorInRegisterOrder = vector.ToArray();
            for (int i = 0; i < registers.Length; i++)
            {
                vectorInRegisterOrder[registers[i]] = vector[i];
            }
            return vectorInRegisterOrder;
        }

        bool needsSwizzle = false;
        for (int i = 0; i < firstMatrixRow.Count; i++)
        {
            var component = ((IHasComponentIndex)firstMatrixRow[i]).ComponentIndex;
            if (i != component)
            {
                needsSwizzle = true;
                break;
            }
        }

        if (!needsSwizzle)
        {
            return vector;
        }

        // Row lane i reads column c, so it multiplies the vector's lane c: lane i
        // of the vector as read goes to c (the inverse of the row's swizzle,
        // which a swap like .yx hides and a rotation like .wzxy does not).
        int[] columns = [.. firstMatrixRow.Select(row => ((IHasComponentIndex)row).ComponentIndex)];
        if (columns.Any(c => c >= vector.Count) || columns.Distinct().Count() != columns.Length)
        {
            return vector;
        }
        var vectorSwizzled = vector.ToArray();
        for (int i = 0; i < columns.Length; i++)
        {
            vectorSwizzled[columns[i]] = vector[i];
        }
        return vectorSwizzled;
    }

    // The first row's register within the variable.
    private int GetRegisterOffset(ConstantDeclaration matrix, HlslTreeNode firstRow)
    {
        RegisterKey key = RowKey(firstRow).RegisterKey;
        return key is D3D10RegisterKey d3d10Key
            ? _registers.GetConstantBufferElementOffset(d3d10Key, matrix)
            : ((D3D9RegisterKey)key).Number - matrix.RegisterIndex;
    }

    // The array element the rows belong to, or null if not an array.
    private int? GetElementIndex(ConstantDeclaration matrix, HlslTreeNode firstRow)
    {
        if (matrix.TypeInfo.NumElements <= 1)
        {
            return null;
        }
        RegisterKey key = RowKey(firstRow).RegisterKey;
        int registerOffset = key is D3D10RegisterKey d3d10Key
            ? _registers.GetConstantBufferElementOffset(d3d10Key, matrix)
            : ((D3D9RegisterKey)key).Number - matrix.RegisterIndex;
        return registerOffset / matrix.RegistersPerElement;
    }

    /// <summary>
    /// The whole matrix or a cast of it (`mul((float3x3)world, normal)`). A cast
    /// takes the upper left, so a smaller one must start at register and component 0.
    /// </summary>
    private ConstantDeclaration TryGetMatrixDeclaration(IList<HlslTreeNode[]> dotProductNodes, bool matrixByVector)
    {
        var first = dotProductNodes[0];
        if (!IsRow(first[0]))
        {
            return null;
        }
        RowMatrix matrix = GetRowMatrix(first[0]);
        if (matrix == null)
        {
            return null;
        }

        // In mul(M, v) each dot is a row; in mul(v, M) a column. Row major flips
        // which, as in the compiler; it matters for non-square matrices.
        bool byVector = matrix.MatrixType.ParameterClass == ParameterClass.MatrixRows
            ? !matrixByVector
            : matrixByVector;
        int rows = byVector ? dotProductNodes.Count : first.Length;
        int columns = byVector ? first.Length : dotProductNodes.Count;
        if (rows > matrix.MatrixType.Rows || columns > matrix.MatrixType.Columns)
        {
            return null;
        }
        if (rows == matrix.MatrixType.Rows && columns == matrix.MatrixType.Columns)
        {
            return matrix.Declaration;
        }
        return IsLeadingRow(matrix, first) ? matrix.Declaration : null;
    }

    // Consecutive registers from the matrix's first, or the first register's
    // components in any order (a permutation is a vector swizzle, see SwizzleVector).
    private bool IsLeadingRow(RowMatrix matrix, HlslTreeNode[] row)
    {
        RegisterComponentKey firstKey = RowKey(row[0]);
        int registerOffset = firstKey.RegisterKey is D3D10RegisterKey d3d10Key
            ? _registers.GetConstantBufferElementOffset(d3d10Key, matrix.Declaration)
            : ((D3D9RegisterKey)firstKey.RegisterKey).Number - matrix.Declaration.RegisterIndex;
        if (registerOffset % matrix.Declaration.RegistersPerElement != matrix.StartRegister)
        {
            return false;
        }
        if (row.Any(node => !IsRow(node) || !ReferenceEquals(RowIndex(node), RowIndex(row[0]))))
        {
            return false;
        }
        RegisterComponentKey[] keys = [.. row.Select(RowKey)];
        bool registersOn = keys.Select((key, i) => key.ComponentIndex == 0 && IsRegistersOn(firstKey, key, i)).All(on => on);
        bool componentsOfFirst = keys.All(key => IsRegistersOn(firstKey, key, 0))
            && keys.Select(key => key.ComponentIndex).OrderBy(c => c).SequenceEqual(Enumerable.Range(0, row.Length));
        return registersOn || componentsOfFirst;
    }

    private static bool IsRegistersOn(RegisterComponentKey first, RegisterComponentKey key, int count)
    {
        if (!first.RegisterKey.TypeEquals(key.RegisterKey))
        {
            return false;
        }
        if (first.RegisterKey is D3D10RegisterKey firstD3D10 && key.RegisterKey is D3D10RegisterKey d3d10)
        {
            return firstD3D10.Number == d3d10.Number
                && firstD3D10.ConstantBufferOffset + count == d3d10.ConstantBufferOffset;
        }
        return first.RegisterKey.Number + count == key.RegisterKey.Number;
    }

    /// <summary>
    /// Rows of the same matrix (and array element) against the same vector, in any
    /// order; the whole group is checked at compile time.
    /// </summary>
    public bool AreRowsOfOneMatrix(DotProductOperation a, DotProductOperation b)
    {
        if (StructuredLineOf(a) is StructuredLine lineA1 && StructuredLineOf(b) is StructuredLine lineB1)
        {
            return lineA1.SameMatrix(lineB1);
        }
        IList<HlslTreeNode> rowA = TryGetMatrixRow(a, a, 0);
        IList<HlslTreeNode> rowB = TryGetMatrixRow(b, b, 0);
        if (rowA == null || rowB == null)
        {
            return rowA == null && rowB == null
                && BlendLineOf(a) is BlendLine lineA
                && BlendLineOf(b) is BlendLine lineB
                && ReferenceEquals(lineA.Blend, lineB.Blend)
                && lineA.AlongRegister == lineB.AlongRegister
                && NodeGrouper.AreNodesEquivalent(lineA.Vector, lineB.Vector);
        }
        RowMatrix matrixA = GetRowMatrix(rowA[0]);
        RowMatrix matrixB = GetRowMatrix(rowB[0]);
        if (matrixA == null || matrixB == null
            || matrixA.Declaration != matrixB.Declaration
            || matrixA.MemberPath != matrixB.MemberPath
            || GetElementIndex(matrixA.Declaration, rowA[0]) != GetElementIndex(matrixA.Declaration, rowB[0])
            || !ReferenceEquals(RowIndex(rowA[0]), RowIndex(rowB[0])))
        {
            return false;
        }
        IList<HlslTreeNode> vectorA = a.X.Inputs == rowA ? a.Y.Inputs : a.X.Inputs;
        IList<HlslTreeNode> vectorB = b.X.Inputs == rowB ? b.Y.Inputs : b.X.Inputs;
        return NodeGrouper.AreNodesEquivalent(vectorA, vectorB);
    }

    /// <summary>
    /// The row's register, for ordering merged rows as they sit in the matrix.
    /// </summary>
    public int? MatrixRowRegister(DotProductOperation dot)
    {
        if (BlendLineOf(dot) is BlendLine line)
        {
            return line.Index;
        }
        if (StructuredLineOf(dot) is StructuredLine structuredLine)
        {
            return structuredLine.Index;
        }
        IList<HlslTreeNode> row = TryGetMatrixRow(dot, dot, 0);
        if (row == null)
        {
            return null;
        }
        // A constant buffer register is its offset; its number is the buffer.
        RegisterComponentKey key = RowKey(row[0]);
        return key.RegisterKey is D3D10RegisterKey { ConstantBufferOffset: int offset }
            ? offset
            : key.RegisterKey.Number;
    }

    // `c1` or `c1[a0.x]`.
    private static bool IsRow(HlslTreeNode node)
    {
        return node is RegisterInputNode or RelativeAddressNode;
    }

    private static RegisterComponentKey RowKey(HlslTreeNode node)
    {
        return node is RelativeAddressNode relative
            ? relative.RegisterComponentKey
            : ((RegisterInputNode)node).RegisterComponentKey;
    }

    private static HlslTreeNode RowIndex(HlslTreeNode node)
    {
        return node is RelativeAddressNode relative ? relative.Index : null;
    }

    /// <summary>
    /// A matrix constant (or array element), or a struct's matrix member such as
    /// `g_x.world`; null otherwise.
    /// </summary>
    private RowMatrix GetRowMatrix(HlslTreeNode rowNode)
    {
        RegisterComponentKey key = RowKey(rowNode);
        ConstantDeclaration constant = _registers.FindConstant(key.RegisterKey);
        if (constant == null)
        {
            return null;
        }
        if (constant.TypeInfo.Rows > 1)
        {
            return new RowMatrix(constant, constant.TypeInfo, null, 0);
        }
        if (_registers.TryGetStructMatrixAt(key, constant, out StructMemberAccess member, out _))
        {
            return new RowMatrix(constant, member.TypeInfo, member.Name, member.StartOffset / 4);
        }
        return null;
    }

    // StartRegister is the register within the element where the matrix starts.
    private sealed record RowMatrix(ConstantDeclaration Declaration, ShaderTypeInfo MatrixType, string MemberPath, int StartRegister);

    private IList<HlslTreeNode> TryGetMatrixRow(DotProductOperation dot, DotProductOperation firstDot, int row)
    {
        foreach ((IList<HlslTreeNode> candidate, IList<HlslTreeNode> firstCandidate) in
            // Crossed too: dot commutes, and fxc wrote `dp4 r0.x, cb0[3], v1` beside
            // `dp4 r1.x, v1, cb0[0]` (loop_reused_register's w row).
            new[] { (dot.X.Inputs, firstDot.X.Inputs), (dot.Y.Inputs, firstDot.Y.Inputs),
                (dot.X.Inputs, firstDot.Y.Inputs), (dot.Y.Inputs, firstDot.X.Inputs) })
        {
            if (!IsRow(candidate[0]))
            {
                continue;
            }
            RegisterComponentKey key = RowKey(candidate[0]);
            if (GetRowMatrix(candidate[0]) == null)
            {
                continue;
            }
            if (row == 0)
            {
                return candidate;
            }
            if (!IsRow(firstCandidate[0]) || !ReferenceEquals(RowIndex(candidate[0]), RowIndex(firstCandidate[0])))
            {
                continue;
            }
            RegisterComponentKey firstKey = RowKey(firstCandidate[0]);
            if (!firstKey.RegisterKey.TypeEquals(key.RegisterKey))
            {
                continue;
            }
            bool nextRegister = firstKey.RegisterKey.Number + row == key.RegisterKey.Number
                && firstKey.ComponentIndex == key.ComponentIndex;
            bool nextComponent = firstKey.RegisterKey.Number == key.RegisterKey.Number
                && firstKey.ComponentIndex + row == key.ComponentIndex;
            bool nextBufferRegister = firstKey.RegisterKey is D3D10RegisterKey firstD3D10
                && key.RegisterKey is D3D10RegisterKey d3d10
                && firstD3D10.Number == d3d10.Number
                && firstKey.ComponentIndex == key.ComponentIndex
                && firstD3D10.ConstantBufferOffset + row == d3d10.ConstantBufferOffset;
            if (nextRegister || nextComponent || nextBufferRegister)
            {
                return candidate;
            }
        }
        return null;
    }
}

public class MatrixMultiplicationContext
{
    public MatrixMultiplicationContext(
        HlslTreeNode[] vector,
        ConstantDeclaration matrix,
        bool matrixByVector,
        int matrixRowCount,
        int matrixColumnCount)
    {
        Vector = vector;
        MatrixDeclaration = matrix;
        IsMatrixByVector = matrixByVector;
        MatrixRowCount = matrixRowCount;
        MatrixColumnCount = matrixColumnCount;
    }

    public HlslTreeNode[] Vector { get; }

    // A read of the matrix, which names a buffer array's element picked at run
    // time by its index; null otherwise.
    public RegisterInputNode MatrixRead { get; set; }

    // Null for a structured buffer matrix, named by the Structured* properties.
    public ConstantDeclaration MatrixDeclaration { get; }

    public string StructuredBufferName { get; init; }
    public HlslTreeNode StructuredElement { get; init; }
    public string StructuredMemberPath { get; init; }

    public int? ElementIndex { get; init; }
    public HlslTreeNode ElementIndexNode { get; init; }
    // The register stride was already stripped at the read.
    public bool ElementIndexCountsElements { get; init; }
    // ".world" for a struct's matrix member.
    public string MemberPath { get; init; }
    // The first row's register within the variable, which picks the member of a
    // struct whose array the run-time index subscripts.
    public int FirstRowRegister { get; init; }
    public ShaderTypeInfo MatrixTypeInfo { get; init; }
    // A blend of matrices, `A * w1 + B * w2`, in place of the one matrix: a
    // MatrixBlendNode, or the variable naming made of it. MatrixDeclaration is null.
    public HlslTreeNode BlendNode { get; init; }
    public bool IsMatrixByVector { get; }
    public int MatrixRowCount { get; }
    public int MatrixColumnCount { get; }
}

/// <summary>
/// A dot operand that is a blend of matrices: the lanes, the terms (each matrix with
/// its weight), and the register and component each lane reads.
/// </summary>
public sealed record BlendedLanes(IList<HlslTreeNode> Lanes,
    IReadOnlyList<(MatrixMultiplicationContext Matrix, HlslTreeNode Weight)> Terms,
    int[] Registers, int[] Components);
