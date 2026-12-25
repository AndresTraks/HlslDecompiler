using System.Collections.Generic;
using System.Linq;

namespace HlslDecompiler.Hlsl;

/// <summary>
/// One component (one row's dot product) of a matrix multiplication; the idiom is
/// one of these per row, sharing vector and matrix. A node rather than writer-side
/// recognition so naming cannot split the dot products apart (see IdiomRecovery).
/// </summary>
public class MatrixMultiplyOutputNode : HlslTreeNode, IHasComponentIndex
{
    private readonly MatrixMultiplicationContext _matrix;
    private readonly int _vectorLength;
    private readonly int _elementIndexAt = -1;
    private readonly int _structuredElementAt = -1;
    private readonly int _blendAt = -1;

    public MatrixMultiplyOutputNode(MatrixMultiplicationContext matrix, int componentIndex)
    {
        _matrix = matrix;
        _vectorLength = matrix.Vector.Length;
        foreach (HlslTreeNode component in matrix.Vector)
        {
            AddInput(component);
        }
        // Expression operands are edges too, so folds and names reach them.
        if (matrix.ElementIndexNode != null)
        {
            _elementIndexAt = Inputs.Count;
            AddInput(matrix.ElementIndexNode);
        }
        if (matrix.StructuredElement != null)
        {
            _structuredElementAt = Inputs.Count;
            AddInput(matrix.StructuredElement);
        }
        if (matrix.BlendNode != null)
        {
            _blendAt = Inputs.Count;
            AddInput(matrix.BlendNode);
        }
        ComponentIndex = componentIndex;
    }

    public int ComponentIndex { get; }

    public int RowCount => _matrix.MatrixRowCount;

    /// <summary>
    /// The lanes of one multiply: built from one recovered context, each another row.
    /// </summary>
    public MatrixMultiplyOutputNode[] Lanes()
    {
        MatrixMultiplyOutputNode[] lanes = [.. Inputs[0].Outputs.OfType<MatrixMultiplyOutputNode>()
            .Where(lane => ReferenceEquals(lane._matrix, _matrix))
            .Distinct()
            .OrderBy(lane => lane.ComponentIndex)];
        return lanes.Select(lane => lane.ComponentIndex).SequenceEqual(Enumerable.Range(0, RowCount))
            ? lanes
            : null;
    }

    /// <summary>
    /// Rebuilt from the current inputs: the original context would still hold nodes
    /// that names have since replaced (cf. IStatement.HeldSlots).
    /// </summary>
    public MatrixMultiplicationContext Matrix => new(
        [.. Inputs.Take(_vectorLength)],
        _matrix.MatrixDeclaration,
        _matrix.IsMatrixByVector,
        _matrix.MatrixRowCount,
        _matrix.MatrixColumnCount)
    {
        StructuredBufferName = _matrix.StructuredBufferName,
        StructuredElement = _structuredElementAt < 0 ? null : Inputs[_structuredElementAt],
        StructuredMemberPath = _matrix.StructuredMemberPath,
        ElementIndex = _matrix.ElementIndex,
        ElementIndexNode = _elementIndexAt < 0 ? null : Inputs[_elementIndexAt],
        ElementIndexCountsElements = _matrix.ElementIndexCountsElements,
        MemberPath = _matrix.MemberPath,
        MatrixTypeInfo = _matrix.MatrixTypeInfo,
        BlendNode = _blendAt < 0 ? null : Inputs[_blendAt],
        MatrixRead = _matrix.MatrixRead,
    };

    /// <summary>
    /// One matrix read the same way, whatever the vector: the multiply an
    /// unrolled loop repeats per iteration. The vector and the expression operands
    /// are inputs, compared as such; the context is rebuilt per recovery and only
    /// its own fields say which matrix it is.
    /// </summary>
    public bool HasSameMatrix(MatrixMultiplyOutputNode other)
    {
        MatrixMultiplicationContext a = _matrix;
        MatrixMultiplicationContext b = other._matrix;
        return ReferenceEquals(a, b)
            || _vectorLength == other._vectorLength
                && _elementIndexAt == other._elementIndexAt
                && _structuredElementAt == other._structuredElementAt
                && _blendAt == other._blendAt
                && a.MatrixDeclaration == b.MatrixDeclaration
                && a.IsMatrixByVector == b.IsMatrixByVector
                && a.MatrixRowCount == b.MatrixRowCount
                && a.MatrixColumnCount == b.MatrixColumnCount
                && a.StructuredBufferName == b.StructuredBufferName
                && a.StructuredMemberPath == b.StructuredMemberPath
                && a.ElementIndex == b.ElementIndex
                && a.ElementIndexCountsElements == b.ElementIndexCountsElements
                && a.MemberPath == b.MemberPath
                && a.FirstRowRegister == b.FirstRowRegister
                && Equals(a.MatrixTypeInfo, b.MatrixTypeInfo)
                && ReferenceEquals(a.MatrixRead, b.MatrixRead);
    }

    public override string ToString()
    {
        string name = _matrix.MatrixDeclaration?.Name ?? _matrix.StructuredBufferName;
        return $"mul({name}).{"xyzw"[ComponentIndex]}";
    }
}
