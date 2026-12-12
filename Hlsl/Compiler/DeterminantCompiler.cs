using HlslDecompiler.DirectXShaderModel;
using System.Collections.Generic;
using System.Linq;

namespace HlslDecompiler.Hlsl;

/// <summary>
/// determinant(m) of a float matrix constant, which fxc expands over m's
/// registers: `r0.x * r1.y - r0.y * r1.x` for a 2x2, the triple product
/// `dot(r0, cross(r1, r2))` for a 3x3, and for a 4x4 a cofactor expansion along
/// one register whose minors are triple products of the other three. A register
/// is a column unless m is row major, but det(m) is det(transpose(m)), so which
/// it is does not matter. Only the orientation that is the determinant itself is
/// taken; the other is its negation, and is left as it is written.
/// </summary>
public class DeterminantCompiler
{
    private readonly RegisterState _registers;
    private readonly CrossProductGrouper _crosses;

    public DeterminantCompiler(RegisterState registers, CrossProductGrouper crosses)
    {
        _registers = registers;
        _crosses = crosses;
    }

    /// <summary>Lanes of one register of a matrix.</summary>
    private sealed record MatrixVector(string Matrix, ShaderTypeInfo TypeInfo, int Register, int[] Lanes);

    /// <summary>`determinant(m)`, or null if the node is not one.</summary>
    public string TryCompile(HlslTreeNode node)
    {
        (MatrixVector Vector, int Size)? determinant = node switch
        {
            DotProductOperation dot => TryGetTripleProduct(dot) ?? TryGetCofactorExpansion(dot),
            SubtractOperation subtract => TryGetProductDifference(subtract),
            _ => null,
        };
        if (determinant is not (MatrixVector vector, int size))
        {
            return null;
        }
        ShaderTypeInfo type = vector.TypeInfo;
        if (type.ParameterType != ParameterType.Float
            || type.Rows < size || type.Columns < size
            || RegisterState.MatrixRegisterCount(type) < size)
        {
            return null;
        }
        // The upper left block of a larger matrix, which is what its first
        // registers' first lanes hold whichever way it is stored.
        string matrix = type.Rows == size && type.Columns == size
            ? vector.Matrix
            : $"(float{size}x{size}){vector.Matrix}";
        return $"determinant({matrix})";
    }

    private (MatrixVector, int)? TryGetTripleProduct(DotProductOperation dot)
    {
        if (TryGetTripleProductRegisters(dot) is not (MatrixVector u, int[] registers)
            || !u.Lanes.SequenceEqual([0, 1, 2])
            || Parity(registers, [0, 1, 2]) != 1)
        {
            return null;
        }
        return (u, 3);
    }

    private (MatrixVector, int)? TryGetCofactorExpansion(DotProductOperation dot)
    {
        foreach ((GroupNode row, GroupNode cofactors) in new[] { (dot.X, dot.Y), (dot.Y, dot.X) })
        {
            if (row.Inputs.Count != 4 || cofactors.Inputs.Count != 4
                || TryGetVector(row.Inputs) is not MatrixVector expanded
                || expanded.Register > 3
                || !expanded.Lanes.SequenceEqual([0, 1, 2, 3]))
            {
                continue;
            }
            int[] others = [.. Enumerable.Range(0, 4).Where(r => r != expanded.Register)];
            // Laplace: lane k's cofactor is (-1)^(e+k) times the minor without
            // register e and lane k, a triple product of the others in order.
            if (Enumerable.Range(0, 4).All(lane =>
                cofactors.Inputs[lane] is DotProductOperation minor
                && TryGetTripleProductRegisters(minor) is (MatrixVector u, int[] registers)
                && u.Matrix == expanded.Matrix
                && u.Lanes.SequenceEqual(Enumerable.Range(0, 4).Where(l => l != lane))
                && Parity(registers, others) == ((expanded.Register + lane) % 2 == 0 ? 1 : -1)))
            {
                return (expanded, 4);
            }
        }
        return null;
    }

    private (MatrixVector, int)? TryGetProductDifference(SubtractOperation subtract)
    {
        if (subtract.Minuend is not MultiplyOperation diagonal
            || subtract.Subtrahend is not MultiplyOperation antidiagonal
            || TryGetElements(diagonal) is not var (a, b)
            || TryGetElements(antidiagonal) is not var (c, d)
            || new[] { b, c, d }.Any(e => e.Matrix != a.Matrix))
        {
            return null;
        }
        static bool IsPair(MatrixVector x, MatrixVector y, int lane0, int lane1) =>
            (x.Register, x.Lanes[0], y.Register, y.Lanes[0]) == (0, lane0, 1, lane1)
            || (y.Register, y.Lanes[0], x.Register, x.Lanes[0]) == (0, lane0, 1, lane1);
        return IsPair(a, b, 0, 1) && IsPair(c, d, 1, 0) ? (a, 2) : null;
    }

    private (MatrixVector, MatrixVector)? TryGetElements(MultiplyOperation multiply)
    {
        return TryGetVector([multiply.Factor1]) is MatrixVector a && TryGetVector([multiply.Factor2]) is MatrixVector b
            ? (a, b)
            : null;
    }

    /// <summary>
    /// u . (v x w) over the same lanes of three registers of one matrix: u, and the
    /// registers in that order.
    /// </summary>
    private (MatrixVector, int[])? TryGetTripleProductRegisters(DotProductOperation dot)
    {
        foreach ((GroupNode vector, GroupNode crossed) in new[] { (dot.X, dot.Y), (dot.Y, dot.X) })
        {
            if (vector.Inputs.Count == 3
                && _crosses.TryGetContext(crossed.Inputs) is (HlslTreeNode[] a, HlslTreeNode[] b)
                && TryGetVector(vector.Inputs) is MatrixVector u
                && TryGetVector(a) is MatrixVector v
                && TryGetVector(b) is MatrixVector w
                && v.Matrix == u.Matrix && w.Matrix == u.Matrix
                && v.Lanes.SequenceEqual(u.Lanes) && w.Lanes.SequenceEqual(u.Lanes))
            {
                return (u, [u.Register, v.Register, w.Register]);
            }
        }
        return null;
    }

    private MatrixVector TryGetVector(IList<HlslTreeNode> components)
    {
        MatrixVector vector = null;
        var lanes = new int[components.Count];
        for (int i = 0; i < components.Count; i++)
        {
            if (_registers.TryGetMatrixRegisterLane(components[i]) is not var (matrix, type, register, lane)
                || (vector != null && (vector.Matrix != matrix || vector.Register != register)))
            {
                return null;
            }
            vector ??= new MatrixVector(matrix, type, register, lanes);
            lanes[i] = lane;
        }
        return vector;
    }

    /// <summary>
    /// 1 if the registers are an even permutation of the expected ones, -1 if
    /// odd, 0 if not a permutation of them.
    /// </summary>
    private static int Parity(int[] registers, int[] expected)
    {
        int[] positions = [.. registers.Select(r => System.Array.IndexOf(expected, r))];
        if (positions.Any(p => p < 0) || positions.Distinct().Count() != positions.Length)
        {
            return 0;
        }
        int inversions = 0;
        for (int i = 0; i < positions.Length; i++)
        {
            for (int j = i + 1; j < positions.Length; j++)
            {
                if (positions[i] > positions[j])
                {
                    inversions++;
                }
            }
        }
        return inversions % 2 == 0 ? 1 : -1;
    }
}
